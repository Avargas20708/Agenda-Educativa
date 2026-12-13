using System.Globalization;
using System.Security.Claims;
using CasoPractico2_VargasAnaCarolina.Contracts;
using CasoPractico2_VargasAnaCarolina.Data;
using CasoPractico2_VargasAnaCarolina.Models;
using CasoPractico2_VargasAnaCarolina.Services;
using CasoPractico2_VargasAnaCarolina.Validation;
using Microsoft.EntityFrameworkCore;

namespace CasoPractico2_VargasAnaCarolina.Endpoints;
public static class EventosEndpoints
{
    private static EventoSalida Salida(Evento e) => new(e.Id, e.Nombre, e.Descripcion, e.Fecha, e.Lugar, e.UsuarioCreadorId);
    private static void Aplicar(Evento e, EventoEntrada input)
    {
        e.Nombre = input.Nombre.Trim();
        e.NombreBusqueda = Busqueda.Normalizar(e.Nombre);
        e.Descripcion = (input.Descripcion ?? "").Trim();
        e.Lugar = (input.Lugar ?? "").Trim();
        e.Fecha = DateOnly.ParseExact(input.Fecha!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static void MapEventos(this WebApplication app)
    {
        var group = app.MapGroup("/api/eventos").RequireAuthorization();
        group.MapGet("", async (HttpRequest request, EventosContext db, CancellationToken ct) =>
        {
            var q = request.Query;
            var errors = new Dictionary<string, string[]>();
            int page = 1, size = 5;
            if (q.ContainsKey("page") && (!int.TryParse(q["page"], out page) || page < 1 || page > 1000000))
                errors["page"] = ["La página debe ser un entero entre 1 y 1000000."];
            if (q.ContainsKey("pageSize") && (!int.TryParse(q["pageSize"], out size) || size < 1 || size > 50))
                errors["pageSize"] = ["El tamaño de página debe ser un entero entre 1 y 50."];
            string name = q["nombre"].ToString().Trim();
            if (name.Length > 120)
                errors["nombre"] = ["La búsqueda admite hasta 120 caracteres."];
            DateOnly? date = null;
            if (q.ContainsKey("fecha") && !string.IsNullOrWhiteSpace(q["fecha"]))
            {
                if (DateOnly.TryParseExact(q["fecha"], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                    date = parsed;
                else
                    errors["fecha"] = ["El filtro de fecha debe ser válido (AAAA-MM-DD)."];
            }

            if (errors.Count > 0)
                return Results.ValidationProblem(errors, title: "Revise los filtros.");
            var query = db.Eventos.AsNoTracking();
            if (name.Length > 0)
            {
                var term = Busqueda.Normalizar(name);
                query = query.Where(x => x.NombreBusqueda.Contains(term));
            }

            if (date.HasValue)
                query = query.Where(x => x.Fecha == date.Value);
            var count = await query.CountAsync(ct);
            var pages = (int)Math.Ceiling(count / (double)size);
            page = Math.Min(page, Math.Max(1, pages));
            var items = await query.OrderBy(x => x.Fecha).ThenBy(x => x.Id).Skip((page - 1) * size).Take(size).Select(e => new EventoSalida(e.Id, e.Nombre, e.Descripcion, e.Fecha, e.Lugar, e.UsuarioCreadorId)).ToListAsync(ct);
            return Results.Ok(new PaginaEventos(items, count, page, size, pages));
        });
        group.MapGet("/{id:int:min(1)}", async (int id, EventosContext db, CancellationToken ct) =>
        {
            var e = await db.Eventos.AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, ct);
            return e == null ? NoEncontrado() : Results.Ok(Salida(e));
        });
        group.MapPost("", async (EventoEntrada input, EventosContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var errors = Validacion.Revisar(input);
            if (errors.Count > 0)
                return Results.ValidationProblem(errors, title: "Revise los datos del evento.");
            if (!int.TryParse(user.FindFirstValue("sub"), out var userId) || !await db.Usuarios.AnyAsync(x => x.Id == userId, ct))
                return Results.Problem(statusCode: 401, title: "Sesión no válida", detail: "Inicie sesión nuevamente.");
            var e = new Evento
            {
                UsuarioCreadorId = userId
            };
            Aplicar(e, input);
            db.Eventos.Add(e);
            await db.SaveChangesAsync(ct);
            return Results.Created("/api/eventos/" + e.Id, Salida(e));
        });
        group.MapPut("/{id:int:min(1)}", async (int id, EventoEntrada input, EventosContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var errors = Validacion.Revisar(input);
            if (errors.Count > 0)
                return Results.ValidationProblem(errors, title: "Revise los datos del evento.");
            var e = await db.Eventos.FindAsync(new object[] { id }, ct);
            if (e == null)
                return NoEncontrado();
            if (!int.TryParse(user.FindFirstValue("sub"), out var userId) || e.UsuarioCreadorId != userId)
                return Results.Problem(statusCode: 403, title: "Acción no autorizada", detail: "Solo la persona creadora puede modificar este evento.");
            Aplicar(e, input);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
        group.MapDelete("/{id:int:min(1)}", async (int id, EventosContext db, ClaimsPrincipal user, CancellationToken ct) =>
        {
            var e = await db.Eventos.FindAsync(new object[] { id }, ct);
            if (e == null)
                return NoEncontrado();
            if (!int.TryParse(user.FindFirstValue("sub"), out var userId) || e.UsuarioCreadorId != userId)
                return Results.Problem(statusCode: 403, title: "Acción no autorizada", detail: "Solo la persona creadora puede eliminar este evento.");
            db.Eventos.Remove(e);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }

    private static IResult NoEncontrado() => Results.Problem(statusCode: 404, title: "Evento no encontrado", detail: "El evento ya no existe. Actualice la lista.");
}
