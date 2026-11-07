using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Dominio.Excepciones;
using Dominio.Modelos;
using Dominio.Servicios;
using Mensajeria;
using Microsoft.IdentityModel.Tokens;

namespace Servidor;

public static class ApiWeb
{
    public const string ClaveJwt = "JwtClave";
    public const string ClavePagosUrl = "PagosUrl";

    private static readonly HttpClient httpClient = new HttpClient();


    public static void MapApiWeb(this WebApplication app)
    {
        RouteGroupBuilder api = app.MapGroup("/api");

        api.MapPost("/login", async (Usuario credenciales, LogicaUsuario logicaUsuario, SymmetricSecurityKey clave) =>
        {
            try
            {
                Usuario usuario = await logicaUsuario.ElUsuarioEsValido(credenciales);
                JwtSecurityToken token = new JwtSecurityToken(
                    claims: [new Claim(ClaimTypes.Name, usuario.Nombre)],
                    expires: DateTime.UtcNow.AddHours(1),
                    signingCredentials: new SigningCredentials(clave, SecurityAlgorithms.HmacSha256));
                return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token) });
            }
            catch (CredencialesInvalidasException)
            {
                return Results.Unauthorized();
            }
        });

        api.MapGet("/modelos", async (LogicaModelo logicaModelo) =>
        {
            List<object> catalogo = new();
            foreach (Modelo modelo in await logicaModelo.BuscarModelos(null, null, null, null))
            {
                DetalleModelo detalle = await logicaModelo.ConsultarModelo(modelo.Nombre);
                catalogo.Add(new { Modelo = modelo.Nombre, modelo.Precio, detalle.UnidadesDisponibles });
            }

            return Results.Ok(catalogo);
        });

        RouteGroupBuilder privada = api.MapGroup("").RequireAuthorization();

        privada.MapGet("/reservas", async (ClaimsPrincipal usuario, LogicaReserva logicaReserva) =>
            Results.Ok((await logicaReserva.ConsultarReservasDeUsuario(UsuarioDe(usuario))).Select(r =>
                new
                {
                    r.Id,
                    Modelo = r.ModeloReservado.Nombre,
                    Precio = r.PrecioReservado,
                    Estado = r.Estado.ToString()
                })));

        privada.MapPost("/reservas/{id:int}/pagos", async (int id, ClaimsPrincipal usuario, LogicaReserva logicaReserva,
            IConfiguration configuracion) =>
        {
            if (!(await logicaReserva.ConsultarReservasDeUsuario(UsuarioDe(usuario))).Exists(r => r.Id == id))
                return Results.NotFound();

            return await ReenviarAsync(await httpClient.PostAsJsonAsync(
                $"{configuracion.LeerObligatoria(ClavePagosUrl)}/api/pagos", new { IdReserva = id }));
        });

        privada.MapGet("/pagos", async (ClaimsPrincipal usuario, IConfiguration configuracion) =>
            await ReenviarAsync(await httpClient.GetAsync(
                $"{configuracion.LeerObligatoria(ClavePagosUrl)}/api/pagos?usuario={Uri.EscapeDataString(usuario.Identity!.Name!)}")));
    }

    private static async Task<IResult> ReenviarAsync(HttpResponseMessage respuesta)
    {
        return Results.Content(await respuesta.Content.ReadAsStringAsync(), "application/json",
            statusCode: (int)respuesta.StatusCode);
    }

    private static Usuario UsuarioDe(ClaimsPrincipal usuario)
    {
        return new Usuario { Nombre = usuario.Identity!.Name! };
    }
}