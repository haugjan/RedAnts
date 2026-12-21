using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Umbraco.Cms.Api.Common.Security;
using Umbraco.Cms.Core;

namespace RedAnts.Infrastructure.Shared;

public static class BackOfficeSilentSignIn
{
    private const string Provider = "identity_provider";

    public static IApplicationBuilder UseBackOfficeSilentSignIn(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            if (AsksForTheProvider(context.Request)
                && (await context.AuthenticateAsync(Constants.Security.BackOfficeAuthenticationType)).Succeeded)
            {
                context.Request.QueryString = WithoutProvider(context.Request.Query);
            }

            await next();
        });

    public static bool AsksForTheProvider(HttpRequest request) =>
        HttpMethods.IsGet(request.Method)
        && request.Path.Equals(Paths.BackOfficeApi.AuthorizationEndpoint, StringComparison.OrdinalIgnoreCase)
        && request.Query.ContainsKey(Provider);

    public static QueryString WithoutProvider(IQueryCollection query) =>
        QueryString.Create(query
            .Where(pair => !string.Equals(pair.Key, Provider, StringComparison.OrdinalIgnoreCase))
            .SelectMany(pair => pair.Value.Select(value => new KeyValuePair<string, string?>(pair.Key, value))));
}
