using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Proyecto_Libreria_Final.Models
{
    [Table("Bitacora")]
    public class Bitacora
    {
        [Key]
        public int BitacoraID { get; set; }

        public int? UsuarioID { get; set; }

        [Required]
        [StringLength(100)]
        public string Accion { get; set; }

        [StringLength(500)]
        public string Descripcion { get; set; }

        [StringLength(50)]
        public string Tabla { get; set; }

        public DateTime FechaAccion { get; set; } = DateTime.UtcNow;

        public bool Exitoso { get; set; } = true;

        // Navegación
        [ForeignKey(nameof(UsuarioID))]
        public Usuarios Usuario { get; set; }

        //  Campo para mostrar el nombre del usuario que devuelve el SP
        [NotMapped]
        public string UsuarioNombre { get; set; }
    }
}
