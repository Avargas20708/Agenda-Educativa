using System.ComponentModel.DataAnnotations;

namespace CasoPractico2_VargasAnaCarolina.Models;
public class Evento
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Nombre { get; set; } = "";

    [StringLength(2000)]
    public string Descripcion { get; set; } = "";
    public DateOnly Fecha { get; set; }

    [StringLength(160)]
    public string Lugar { get; set; } = "";
    // Clave normalizada exclusivamente para búsquedas sin diferencias de tildes/mayúsculas.
    public string NombreBusqueda { get; set; } = "";
    public int UsuarioCreadorId { get; set; }
    public Usuario UsuarioCreador { get; set; } = null!;
}
