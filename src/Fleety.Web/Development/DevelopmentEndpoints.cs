using Fleety.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace Fleety.Web.Development;

public static class DevelopmentEndpoints
{
    public static IEndpointRouteBuilder MapDevelopmentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/dev");

        group.MapPost("/bootstrap", async (
            IHostEnvironment environment,
            IServiceProvider services,
            CancellationToken cancellationToken) =>
        {
            if (!environment.IsDevelopment())
            {
                return Results.NotFound();
            }

            var bootstrap = services.GetRequiredService<IDevelopmentBootstrapService>();
            var result = await bootstrap.BootstrapAsync(cancellationToken);

            return Results.Ok(result);
        }).DisableAntiforgery();

        group.MapGet("/sign-in", IResult (IHostEnvironment environment) =>
        {
            if (!environment.IsDevelopment())
            {
                return Results.NotFound();
            }

            return TypedResults.Content(
                """
                <!doctype html>
                <html lang="en">
                <head><meta charset="utf-8"><title>Fleety Development Sign In</title></head>
                <body>
                  <main>
                    <h1>Fleety Development Sign In</h1>
                    <form method="post" action="/dev/sign-in">
                      <label>Email <input name="email" type="email" value="admin@fleety.local"></label>
                      <label>Password <input name="password" type="password"></label>
                      <button type="submit">Sign in</button>
                    </form>
                  </main>
                </body>
                </html>
                """,
                "text/html");
        });

        group.MapPost("/sign-in", async (
            IHostEnvironment environment,
            HttpContext httpContext,
            UserManager<FleetyUser> userManager,
            IUserClaimsPrincipalFactory<FleetyUser> claimsFactory,
            CancellationToken cancellationToken) =>
        {
            if (!environment.IsDevelopment())
            {
                return Results.NotFound();
            }

            var credentials = await ReadCredentialsAsync(httpContext.Request, cancellationToken);
            var user = await userManager.FindByEmailAsync(credentials.Email);

            if (user is null
                || !user.IsActive
                || !await userManager.CheckPasswordAsync(user, credentials.Password))
            {
                return Results.BadRequest(new { error = "Invalid email or password." });
            }

            var principal = await claimsFactory.CreateAsync(user);
            await httpContext.SignInAsync(IdentityConstants.ApplicationScheme, principal);

            return Results.Redirect("/vehicle-groups");
        }).DisableAntiforgery();

        group.MapPost("/sign-out", async (
            IHostEnvironment environment,
            HttpContext httpContext) =>
        {
            if (!environment.IsDevelopment())
            {
                return Results.NotFound();
            }

            await httpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            return Results.Redirect("/");
        }).DisableAntiforgery();

        return endpoints;
    }

    private static async Task<DevelopmentSignInRequest> ReadCredentialsAsync(
        HttpRequest request,
        CancellationToken cancellationToken)
    {
        if (request.HasFormContentType)
        {
            var form = await request.ReadFormAsync(cancellationToken);
            return new DevelopmentSignInRequest(
                form["email"].ToString(),
                form["password"].ToString());
        }

        return await request.ReadFromJsonAsync<DevelopmentSignInRequest>(
            cancellationToken: cancellationToken)
            ?? new DevelopmentSignInRequest(string.Empty, string.Empty);
    }

    public sealed record DevelopmentSignInRequest(string Email, string Password);
}
