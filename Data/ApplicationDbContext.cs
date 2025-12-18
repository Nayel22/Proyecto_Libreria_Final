using Microsoft.EntityFrameworkCore;
using Proyecto_Libreria_Final.Models;
using static Proyecto_Libreria_Final.Models.Roles;



namespace Proyecto_Libreria_Final.Data
{
    public class ApplicationDbContext : DbContext
    {

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Bitacora> Bitacoras { get; set; }
        public DbSet<CarritoCompra> CarritosCompras { get; set; }
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<DetallePedido> DetallesPedido { get; set; }
        public DbSet<Libro> Libros { get; set; }
        public DbSet<Pedido> Pedidos { get; set; }
        public DbSet<Rol> Roles { get; set; }
        public DbSet<Usuarios> Usuarios { get; set; }



    }
}
