using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Proyecto_Libreria_Final.Models
{
    [Table("Pedidos")]
    public class Pedido
    {
        [Key]
        public int PedidoID { get; set; }

        [Required]
        public int UsuarioID { get; set; }

        public DateTime FechaPedido { get; set; } = DateTime.UtcNow;

        [Required]
        [StringLength(20)]
        public string Estado { get; set; } = "En Proceso";

        [Column(TypeName = "decimal(12,2)")]
        public decimal Total { get; set; }

        [Required]
        [StringLength(300)]
        public string DireccionEnvio { get; set; }

        // Navegación
        [ForeignKey(nameof(UsuarioID))]
        public Usuarios Usuario { get; set; }

        public ICollection<DetallePedido> Detalles { get; set; }
    }
}
