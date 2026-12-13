using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using CasoPractico2_VargasAnaCarolina.Models;

namespace CasoPractico2_VargasAnaCarolina.Security;
public class TokenService(IConfiguration config)
{
    public object Crear(Usuario usuario)
    {
        var now = DateTime.UtcNow;
        var expiry = now.AddMinutes(config.GetValue<int>("Jwt:Minutes", 30));
        var token = new JwtSecurityToken(issuer: config["Jwt:Issuer"], audience: config["Jwt:Audience"], claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()), new Claim(JwtRegisteredClaimNames.UniqueName, usuario.NombreUsuario), new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), new Claim(JwtRegisteredClaimNames.Iat, new DateTimeOffset(now).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64) }, notBefore: now, expires: expiry, signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!)), SecurityAlgorithms.HmacSha256));
        return new
        {
            accessToken = new JwtSecurityTokenHandler().WriteToken(token),
            tokenType = "Bearer",
            expiresAt = expiry,
            usuario = usuario.NombreUsuario,
            usuarioId = usuario.Id
        };
    }
}
