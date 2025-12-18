using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Proyecto_Libreria_Final.Models
{
    [Table("DetallePedidos")]
    public class DetallePedido
    {
        [Key]
        public int DetallePedidoID { get; set; }

        [Required]
        public int PedidoID { get; set; }

        [Required]
        public int LibroID { get; set; }

        public int Cantidad { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal PrecioUnitario { get; set; }

        // En la BD es columna calculada, aquí solo se refleja:
        [NotMapped] // Opcional: si quieres que EF no intente escribirla
        public decimal Subtotal => Cantidad * PrecioUnitario;

        // Navegación
        [ForeignKey(nameof(PedidoID))]
        public Pedido Pedido { get; set; }

        [ForeignKey(nameof(LibroID))]
        public Libro Libro { get; set; }

    }

}
