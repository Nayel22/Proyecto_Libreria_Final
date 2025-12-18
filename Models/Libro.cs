using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Proyecto_Libreria_Final.Models
{
    [Table("Libros")]
    public class Libro
    {
        [Key]
        public int LibroID { get; set; }

        [Required]
        [StringLength(20)]
        public string ISBN { get; set; } = string.Empty;

        [Required]
        [StringLength(300)]
        public string Titulo { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Autor { get; set; } = string.Empty;

        [Required]
        public int CategoriaID { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal Precio { get; set; }

        public int Stock { get; set; } = 0;

        public int StockMinimo { get; set; } = 5;

        public string Descripcion { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;

        [StringLength(200)]
        public string Imagen { get; set; } = string.Empty;

        // Navegación
        [ForeignKey(nameof(CategoriaID))]
        public Categoria Categoria { get; set; } = null!;

        public ICollection<DetallePedido> DetallesPedido { get; set; } = new List<DetallePedido>();
        public ICollection<CarritoCompra> Carritos { get; set; } = new List<CarritoCompra>();
    }
}
