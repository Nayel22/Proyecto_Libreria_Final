using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static Proyecto_Libreria_Final.Models.Roles;

namespace Proyecto_Libreria_Final.Models
{
    public class Usuarios
    {

        [Key]
        public int UsuarioID { get; set; }

        [Required]
        [StringLength(50)]
        public string NombreUsuario { get; set; }

        [Required]
        [StringLength(100)]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [StringLength(100)]
        public string Contrasenha { get; set; }

        [Required]
        [StringLength(100)]
        public string Nombre { get; set; }

        [Required]
        [StringLength(100)]
        public string Apellido { get; set; }

        [StringLength(20)]
        [Phone]
        public string Telefono { get; set; }

        [StringLength(300)]
        public string Direccion { get; set; }

        [Required]
        public int RolID { get; set; }

        public bool Activo { get; set; } = true;

        public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

        // Navegación
        [ForeignKey(nameof(RolID))]
        public Rol Rol { get; set; }

        public ICollection<Pedido> Pedidos { get; set; }
        public ICollection<CarritoCompra> Carrito { get; set; }
        public ICollection<Bitacora> Bitacoras { get; set; }
    }



}

