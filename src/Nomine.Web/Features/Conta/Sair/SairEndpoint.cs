namespace Nomine.Web.Features.Conta.Sair;

public static class SairEndpoint
{
    public static IEndpointRouteBuilder MapSairEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/conta/sair", async (ISairService sairService) =>
        {
            await sairService.ExecutarAsync();
            return Results.LocalRedirect("/conta/entrar");
        });

        return endpoints;
    }
}
