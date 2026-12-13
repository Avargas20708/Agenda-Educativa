using Microsoft.EntityFrameworkCore;
using CasoPractico2_VargasAnaCarolina.Models;

namespace CasoPractico2_VargasAnaCarolina.Data;
public class EventosContext(DbContextOptions<EventosContext> options) : DbContext(options)
{
    public DbSet<Evento> Eventos => Set<Evento>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Usuario>().HasIndex(x => x.NombreUsuario).IsUnique();
        model.Entity<Evento>().HasOne(x => x.UsuarioCreador).WithMany(x => x.EventosCreados).HasForeignKey(x => x.UsuarioCreadorId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Evento>().HasIndex(x => new { x.Fecha, x.Id });
        model.Entity<Evento>().ToTable("Eventos", t =>
        {
            t.HasCheckConstraint("CK_Evento_Nombre", "length(trim(Nombre)) BETWEEN 1 AND 120");
            t.HasCheckConstraint("CK_Evento_Descripcion", "length(Descripcion) <= 2000");
            t.HasCheckConstraint("CK_Evento_Lugar", "length(Lugar) <= 160");
        });
    }
}
