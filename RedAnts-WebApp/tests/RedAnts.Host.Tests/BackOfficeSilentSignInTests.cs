using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using RedAnts.Infrastructure.Shared;
using Xunit;

namespace RedAnts.Host.Tests;

public class BackOfficeSilentSignInTests
{
    private const string Authorize = "/umbraco/management/api/v1/security/back-office/authorize";

    private static HttpRequest Request(string method, string path, string query)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query);
        return context.Request;
    }

    [Fact]
    public void The_authorize_request_of_the_backoffice_client_is_the_one_to_rewrite()
    {
        Assert.True(BackOfficeSilentSignIn.AsksForTheProvider(
            Request("GET", Authorize, "?client_id=umbraco-back-office&identity_provider=Umbraco.MicrosoftEntra")));
    }

    [Theory]
    [InlineData("GET", Authorize, "?client_id=umbraco-back-office")]
    [InlineData("POST", Authorize, "?identity_provider=Umbraco.MicrosoftEntra")]
    [InlineData("GET", "/umbraco/management/api/v1/security/back-office/token", "?identity_provider=Umbraco.MicrosoftEntra")]
    [InlineData("GET", "/umbraco", "?identity_provider=Umbraco.MicrosoftEntra")]
    public void Everything_else_is_left_alone(string method, string path, string query)
    {
        Assert.False(BackOfficeSilentSignIn.AsksForTheProvider(Request(method, path, query)));
    }

    [Fact]
    public void The_rewrite_drops_the_provider_and_keeps_the_rest_of_the_flow()
    {
        var request = Request("GET", Authorize,
            "?client_id=umbraco-back-office&redirect_uri=https%3A%2F%2Fadmin.redants.ch%2Fumbraco%2Foauth_complete"
            + "&identity_provider=Umbraco.MicrosoftEntra&scope=offline_access&response_type=code"
            + "&code_challenge=HAHWV4DhedNz-SrQvid3j9yYMEWmjeAlkygSWJoSS5s&code_challenge_method=S256");

        var rewritten = BackOfficeSilentSignIn.WithoutProvider(request.Query);
        var query = QueryHelpers.ParseQuery(rewritten.Value ?? "");

        Assert.DoesNotContain("identity_provider", query.Keys);
        Assert.Equal("umbraco-back-office", query["client_id"]);
        Assert.Equal("https://admin.redants.ch/umbraco/oauth_complete", query["redirect_uri"]);
        Assert.Equal("offline_access", query["scope"]);
        Assert.Equal("code", query["response_type"]);
        Assert.Equal("HAHWV4DhedNz-SrQvid3j9yYMEWmjeAlkygSWJoSS5s", query["code_challenge"]);
        Assert.Equal("S256", query["code_challenge_method"]);
    }

    [Fact]
    public void A_query_without_the_provider_survives_the_rewrite_unchanged()
    {
        var request = Request("GET", Authorize, "?client_id=umbraco-back-office&state=a+b%20c");

        var query = QueryHelpers.ParseQuery(BackOfficeSilentSignIn.WithoutProvider(request.Query).Value ?? "");

        Assert.Equal("umbraco-back-office", query["client_id"]);
        Assert.Equal("a b c", query["state"]);
    }
}
