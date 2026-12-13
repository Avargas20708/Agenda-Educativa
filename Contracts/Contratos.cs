using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CasoPractico2_VargasAnaCarolina.Validation;

namespace CasoPractico2_VargasAnaCarolina.Contracts;
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class EventoEntrada
{
    [Required(ErrorMessage = "El nombre del evento es obligatorio."), StringLength(120, ErrorMessage = "El nombre admite como máximo 120 caracteres.")]
    public string Nombre { get; set; } = "";

    [StringLength(2000, ErrorMessage = "La descripción admite como máximo 2000 caracteres.")]
    public string? Descripcion { get; set; } = "";

    [Required(ErrorMessage = "La fecha es obligatoria."), FechaNoPasada]
    public string? Fecha { get; set; }

    [StringLength(160, ErrorMessage = "El lugar admite como máximo 160 caracteres.")]
    public string? Lugar { get; set; } = "";
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class LoginEntrada
{
    [Required(ErrorMessage = "Ingrese su usuario."), StringLength(60)]
    public string Usuario { get; set; } = "";

    [Required(ErrorMessage = "Ingrese su contraseña."), StringLength(200)]
    public string Password { get; set; } = "";
}

public record EventoSalida(int Id, string Nombre, string Descripcion, DateOnly Fecha, string Lugar, int UsuarioCreadorId);
public record PaginaEventos(List<EventoSalida> Items, int Total, int Page, int PageSize, int TotalPages);
