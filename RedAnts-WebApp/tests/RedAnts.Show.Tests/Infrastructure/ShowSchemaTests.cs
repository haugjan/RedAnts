using RedAnts.Show.Infrastructure;
using Xunit;

namespace RedAnts.Show.Tests.Infrastructure;

public class ShowSchemaTests
{
    [Fact]
    public void Creates_every_table_idempotently()
    {
        Assert.Equal("show", ShowSchema.SchemaName);
        foreach (var table in new[] { "SchemaInfo", "Profiles", "Settings", "Halls", "Games", "AgentReports" })
            Assert.Contains($"IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = '{table}'", ShowSchema.Ddl);
    }

    [Fact]
    public void Settings_rows_carry_a_version_that_is_added_to_existing_tables()
    {
        Assert.Contains("[Version] int NOT NULL CONSTRAINT [DF_show_Settings_Version] DEFAULT 0,", ShowSchema.Ddl);
        Assert.Contains("ALTER TABLE [show].[Settings] ADD [Version]", ShowSchema.Ddl);
    }
}
