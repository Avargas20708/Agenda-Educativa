using System.ComponentModel.DataAnnotations;

namespace CasoPractico2_VargasAnaCarolina.Models;
public class Usuario
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string NombreUsuario { get; set; } = "";

    [Required]
    public string PasswordHash { get; set; } = "";
    public ICollection<Evento> EventosCreados { get; set; } = new List<Evento>();
}
