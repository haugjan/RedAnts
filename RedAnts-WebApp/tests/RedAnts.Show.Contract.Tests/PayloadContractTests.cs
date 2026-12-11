using System.Collections;
using System.Reflection;
using System.Text.Json;
using RedAnts.Show.Domain;
using AgentPayloadOfAgent = RedAnts.Show.Agent.Cloud.AgentPayload;
using AgentPayloadOfCloud = RedAnts.Show.Features.Agents.AgentPayload;

namespace RedAnts.Show.Contract.Tests;

public class PayloadContractTests
{
    private static readonly JsonSerializerOptions HubJson = new(JsonSerializerDefaults.Web);

    private static readonly Dictionary<string, string> Exceptions = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "contract-exceptions.txt"))
        .Select(l => l.Trim())
        .Where(l => l.Length > 0 && !l.StartsWith('#'))
        .Select(l => l.Split(' ', 2, StringSplitOptions.TrimEntries))
        .ToDictionary(parts => parts[0], parts => parts.Length > 1 ? parts[1] : "");

    [Fact]
    public void The_agent_reads_every_field_the_cloud_sends_and_the_cloud_sends_every_field_the_agent_reads()
    {
        var differences = new List<Difference>();
        Compare(typeof(AgentPayloadOfCloud), typeof(AgentPayloadOfAgent), "AgentPayload", differences, []);
        var offenders = differences.Where(d => !Exceptions.ContainsKey(d.Key)).Select(d => d.Describe()).Order().ToList();
        Assert.True(offenders.Count == 0,
            "The hub payload is one contract written twice (RedAnts.Show.Features.Agents and RedAnts.Show.Agent.Cloud). "
            + "A field on one side only is either dead or never arrives; a deliberate difference goes to contract-exceptions.txt with its reason:\n"
            + string.Join("\n", offenders));
    }

    [Fact]
    public void Contract_exceptions_only_list_differences_that_still_exist()
    {
        var differences = new List<Difference>();
        Compare(typeof(AgentPayloadOfCloud), typeof(AgentPayloadOfAgent), "AgentPayload", differences, []);
        var keys = differences.Select(d => d.Key).ToHashSet();
        var stale = Exceptions.Keys.Where(k => !keys.Contains(k)).Order().ToList();
        Assert.True(stale.Count == 0, "Remove differences that no longer exist from contract-exceptions.txt:\n" + string.Join("\n", stale));
    }

    [Fact]
    public void A_payload_survives_the_hub_serializer_on_its_way_to_the_agent()
    {
        var cloud = new AgentPayloadOfCloud(Hall.Create("win4", "WIN4 Stratos"), Game.Manual("4711", "Red Ants – Jets"), DateTimeOffset.UtcNow);

        var json = JsonSerializer.Serialize(cloud, HubJson);
        var agent = JsonSerializer.Deserialize<AgentPayloadOfAgent>(json, RedAnts.Show.Agent.Cloud.PayloadJson.Options);

        Assert.NotNull(agent);
        Assert.Equal("win4", agent.Hall.Id);
        Assert.Equal("WIN4 Stratos", agent.Hall.Name);
        Assert.NotNull(agent.Game);
        Assert.Equal("4711", agent.Game.Id);
        Assert.Equal(RedAnts.Show.Agent.Cloud.GameSource.Manual, agent.Game.Source);
    }

    [Fact]
    public void Enums_of_the_contract_carry_the_same_values_on_both_sides()
    {
        var differences = new List<Difference>();
        Compare(typeof(AgentPayloadOfCloud), typeof(AgentPayloadOfAgent), "AgentPayload", differences, []);
        var enums = differences.Where(d => d.Kind == "enum").Select(d => d.Describe()).Order().ToList();
        Assert.True(enums.Count == 0,
            "The hub serialises enums as numbers, so both sides must declare the same names in the same order:\n" + string.Join("\n", enums));
    }

    private static void Compare(Type cloud, Type agent, string path, List<Difference> differences, HashSet<(Type, Type)> seen)
    {
        if (!seen.Add((cloud, agent))) return;
        cloud = Unwrap(cloud);
        agent = Unwrap(agent);
        if (cloud.IsEnum || agent.IsEnum)
        {
            CompareEnums(cloud, agent, path, differences);
            return;
        }
        if (IsLeaf(cloud) || IsLeaf(agent))
        {
            if (IsLeaf(cloud) != IsLeaf(agent) || (cloud != agent && !(IsNumber(cloud) && IsNumber(agent))))
                differences.Add(new Difference(path, "type", $"cloud {Name(cloud)}, agent {Name(agent)}"));
            return;
        }
        var cloudFields = ContractFields(cloud);
        var agentFields = ContractFields(agent);
        foreach (var (name, cloudType) in cloudFields)
        {
            if (!agentFields.TryGetValue(name, out var agentType))
            {
                differences.Add(new Difference($"{path}.{name}", "cloud-only", $"the cloud sends {name} ({Name(cloudType)}), the agent has no such field"));
                continue;
            }
            Compare(cloudType, agentType, $"{path}.{name}", differences, seen);
        }
        foreach (var (name, agentType) in agentFields)
            if (!cloudFields.ContainsKey(name))
                differences.Add(new Difference($"{path}.{name}", "agent-only", $"the agent reads {name} ({Name(agentType)}), the cloud never sends it"));
    }

    private static void CompareEnums(Type cloud, Type agent, string path, List<Difference> differences)
    {
        if (!cloud.IsEnum || !agent.IsEnum)
        {
            differences.Add(new Difference(path, "enum", $"cloud {Name(cloud)}, agent {Name(agent)}"));
            return;
        }
        var cloudValues = Enum.GetValues(cloud).Cast<object>().Select(v => (Name: v.ToString()!, Value: Convert.ToInt64(v))).OrderBy(v => v.Value).ToList();
        var agentValues = Enum.GetValues(agent).Cast<object>().Select(v => (Name: v.ToString()!, Value: Convert.ToInt64(v))).OrderBy(v => v.Value).ToList();
        if (!cloudValues.SequenceEqual(agentValues))
            differences.Add(new Difference(path, "enum",
                $"cloud {Name(cloud)} [{string.Join(", ", cloudValues.Select(v => $"{v.Name}={v.Value}"))}], agent {Name(agent)} [{string.Join(", ", agentValues.Select(v => $"{v.Name}={v.Value}"))}]"));
    }

    private static Dictionary<string, Type> ContractFields(Type type)
    {
        var constructorParameters = type.GetConstructors()
            .OrderByDescending(c => c.GetParameters().Length)
            .FirstOrDefault()?.GetParameters().Select(p => p.Name!).ToHashSet(StringComparer.OrdinalIgnoreCase) ?? [];
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetIndexParameters().Length == 0)
            .Where(p => p.CanWrite || constructorParameters.Contains(p.Name))
            .ToDictionary(p => p.Name, p => p.PropertyType, StringComparer.OrdinalIgnoreCase);
    }

    private static Type Unwrap(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying) return Unwrap(underlying);
        if (type == typeof(string)) return type;
        if (type.IsArray) return Unwrap(type.GetElementType()!);
        if (type.IsGenericType)
        {
            var definition = type.GetGenericTypeDefinition();
            var arguments = type.GetGenericArguments();
            if (definition == typeof(IReadOnlyDictionary<,>) || definition == typeof(IDictionary<,>) || definition == typeof(Dictionary<,>))
                return Unwrap(arguments[1]);
            if (typeof(IEnumerable).IsAssignableFrom(type) && arguments.Length == 1)
                return Unwrap(arguments[0]);
        }
        return type;
    }

    private static bool IsLeaf(Type type) =>
        type.IsPrimitive || type == typeof(string) || type == typeof(decimal) || type == typeof(DateTimeOffset) || type == typeof(DateTime)
        || type == typeof(TimeSpan) || type == typeof(Guid) || type == typeof(object) || type == typeof(JsonElement);

    private static bool IsNumber(Type type) => type.IsPrimitive && type != typeof(bool) && type != typeof(char) || type == typeof(decimal);

    private static string Name(Type type) => type.IsGenericType ? $"{type.Name.Split('`')[0]}<{string.Join(", ", type.GetGenericArguments().Select(Name))}>" : type.Name;

    private sealed record Difference(string Key, string Kind, string Text)
    {
        public string Describe() => $"{Key}: {Text}";
    }
}
