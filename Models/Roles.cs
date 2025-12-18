using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Proyecto_Libreria_Final.Models
{
    public class Roles
    {
        [Table("Roles")]
        public class Rol
        {
            [Key]
            public int RolID { get; set; }

            [Required]
            [StringLength(30)]
            public string NombreRol { get; set; }

            // Relación 1 a muchos con Usuarios
            public ICollection<Usuarios> Usuarios { get; set; }



        }
    }
}
