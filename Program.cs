using System.Text;
using System.Threading.RateLimiting;
using CasoPractico2_VargasAnaCarolina.Data;
using CasoPractico2_VargasAnaCarolina.Endpoints;
using CasoPractico2_VargasAnaCarolina.Models;
using CasoPractico2_VargasAnaCarolina.Security;
using CasoPractico2_VargasAnaCarolina.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

#if DEBUG
if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")) &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")))
    Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
#endif
var builder = WebApplication.CreateBuilder(args);
if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]))
    builder.WebHost.UseUrls("http://localhost:5142");
var key = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(key) || Encoding.UTF8.GetByteCount(key) < 32)
    throw new InvalidOperationException("Configure Jwt:Key con al menos 32 bytes. Use secretos de usuario o variables de entorno fuera de Development.");
if (string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Issuer"]) || string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Audience"]))
    throw new InvalidOperationException("Configure Jwt:Issuer y Jwt:Audience.");
if (builder.Configuration.GetValue<int>("Jwt:Minutes", 30)is < 1 or > 60)
    throw new InvalidOperationException("Jwt:Minutes debe estar entre 1 y 60.");
builder.Services.AddDbContext<EventosContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Eventos")));
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"],
        ValidateLifetime = true,
        RequireExpirationTime = true,
        RequireSignedTokens = true,
        ClockSkew = TimeSpan.Zero,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
    };
    o.Events = new JwtBearerEvents
    {
        OnChallenge = async context =>
        {
            context.HandleResponse();
            context.Response.Headers.WWWAuthenticate = "Bearer";
            await Results.Problem(statusCode: 401, title: "Sesión requerida", detail: "Inicie sesión o vuelva a ingresar: el token no es válido o ha vencido.").ExecuteAsync(context.HttpContext);
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(o =>
{
    o.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions { PermitLimit = 8, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
    o.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await Results.Problem(statusCode: 429, title: "Demasiados intentos", detail: "Espere un minuto antes de volver a iniciar sesión.").ExecuteAsync(context.HttpContext);
    };
});
var app = builder.Build();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    if (context.Request.Path.StartsWithSegments("/api"))
        context.Response.Headers.CacheControl = "no-store";
    try
    {
        await next();
    }
    catch (BadHttpRequestException ex)
    {
        if (!context.Response.HasStarted)
            await Results.Problem(statusCode: ex.StatusCode, title: "Solicitud inválida", detail: ex.StatusCode == 415 ? "Envíe el cuerpo con Content-Type: application/json." : "Revise el formato JSON y los tipos de datos enviados.").ExecuteAsync(context);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Error no previsto {Referencia}", context.TraceIdentifier);
        if (!context.Response.HasStarted)
            await Results.Problem(statusCode: 500, title: "No se pudo completar la operación", detail: "Intente nuevamente o contacte a la persona administradora.").ExecuteAsync(context);
    }
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapGet("/api/configuracion", () => new { fechaActual = Calendario.Hoy, zonaHoraria = Calendario.Zona }).AllowAnonymous();
app.MapAutenticacion();
app.MapEventos();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EventosContext>();
    await db.Database.EnsureCreatedAsync();
    var username = builder.Configuration["Demo:User"];
    var password = builder.Configuration["Demo:Password"];
    if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
    {
        if (password.Length < 12)
            throw new InvalidOperationException("Demo:Password debe tener al menos 12 caracteres.");

        var nombreNormalizado = username.Trim().ToUpperInvariant();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();
        var demoUser = await db.Usuarios.SingleOrDefaultAsync(x => x.NombreUsuario == nombreNormalizado);
        if (demoUser == null)
        {
            demoUser = new Usuario { NombreUsuario = nombreNormalizado };
            demoUser.PasswordHash = hasher.HashPassword(demoUser, password);
            db.Usuarios.Add(demoUser);
        }
        else if (hasher.VerifyHashedPassword(demoUser, demoUser.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            demoUser.PasswordHash = hasher.HashPassword(demoUser, password);
        }

        await db.SaveChangesAsync();
    }

    var eventosSinBusqueda = await db.Eventos.Where(x => x.NombreBusqueda == "").ToListAsync();
    foreach (var evento in eventosSinBusqueda)
        evento.NombreBusqueda = Busqueda.Normalizar(evento.Nombre);
    if (eventosSinBusqueda.Count > 0)
        await db.SaveChangesAsync();
}

app.Run();
public partial class Program
{
}
