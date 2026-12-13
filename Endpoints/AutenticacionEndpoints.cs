using CasoPractico2_VargasAnaCarolina.Contracts;
using CasoPractico2_VargasAnaCarolina.Data;
using CasoPractico2_VargasAnaCarolina.Security;
using CasoPractico2_VargasAnaCarolina.Models;
using CasoPractico2_VargasAnaCarolina.Validation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CasoPractico2_VargasAnaCarolina.Endpoints;
public static class AutenticacionEndpoints
{
    public static void MapAutenticacion(this WebApplication app)
    {
        app.MapPost("/api/auth/login", async (LoginEntrada input, EventosContext db, IPasswordHasher<Usuario> hasher, TokenService tokens, CancellationToken ct) =>
        {
            var errors = Validacion.Revisar(input);
            if (errors.Count > 0)
                return Results.ValidationProblem(errors, title: "Revise los datos de acceso.");
            var nombre = input.Usuario.Trim().ToUpperInvariant();
            var user = await db.Usuarios.SingleOrDefaultAsync(x => x.NombreUsuario == nombre, ct);
            if (user == null)
                return Results.Problem(statusCode: 401, title: "No se pudo iniciar sesión", detail: "El usuario o la contraseña no son correctos.");

            var verificacion = hasher.VerifyHashedPassword(user, user.PasswordHash, input.Password);
            if (verificacion == PasswordVerificationResult.Failed)
                return Results.Problem(statusCode: 401, title: "No se pudo iniciar sesión", detail: "El usuario o la contraseña no son correctos.");

            if (verificacion == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = hasher.HashPassword(user, input.Password);
                await db.SaveChangesAsync(ct);
            }

            return Results.Ok(tokens.Crear(user));
        }).AllowAnonymous().RequireRateLimiting("login");
    }
}
