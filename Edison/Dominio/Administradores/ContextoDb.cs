using Microsoft.EntityFrameworkCore;
using Dominio.Modelos;

namespace Dominio.Administradores;

public class ContextoDb : DbContext
{
    public ContextoDb(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Usuario>()
            .HasData(
                new Usuario()
                {
                    Nombre = "Admin",
                    Contrasena = "admin"
                });

    }
}