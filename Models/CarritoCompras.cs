using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Proyecto_Libreria_Final.Models
{
    [Table("CarritoCompras")]
    public class CarritoCompra // Prueba de carrito de compras
    {
        [Key]
        public int CarritoID { get; set; }

        [Required]
        public int UsuarioID { get; set; }

        [Required]
        public int LibroID { get; set; }

        public int Cantidad { get; set; }

        // Navegación
        [ForeignKey(nameof(UsuarioID))]
        public Usuarios Usuario { get; set; }

        [ForeignKey(nameof(LibroID))]
        public Libro Libro { get; set; }

    }
}
