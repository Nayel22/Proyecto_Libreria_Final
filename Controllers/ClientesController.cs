using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Proyecto_Libreria_Final.Models;

namespace Proyecto_Libreria_Final.Controllers
{
    public class ClientesController : Controller
    {
        private readonly string _connectionString;

        public ClientesController(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Falta la cadena de conexión 'DefaultConnection'.");
        }

        // SOLO ADMINISTRADOR PUEDE VER CLIENTES
        public IActionResult Index()
        {
            var rol = HttpContext.Session.GetString("Rol");
            if (rol != "Administrador")
            {
                TempData["Error"] = "Solo el administrador puede ver la lista de clientes.";
                return RedirectToAction("Index", "Home");
            }

            var clientes = new List<dynamic>();

            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(@"
                    SELECT UsuarioID,
                           Nombre,
                           Apellido,
                           NombreUsuario,
                           Email,
                           ISNULL(Telefono,'') AS Telefono,
                           ISNULL(Direccion,'') AS Direccion
                    FROM Usuarios
                    WHERE RolID = 2          -- 2 = Cliente
                    ORDER BY Nombre, Apellido;", conn))
            {
                conn.Open();
                using (var dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        clientes.Add(new
                        {
                            UsuarioID = (int)dr["UsuarioID"],
                            Nombre = dr["Nombre"].ToString()!,
                            Apellido = dr["Apellido"].ToString()!,
                            NombreUsuario = dr["NombreUsuario"].ToString()!,
                            Email = dr["Email"].ToString()!,
                            Telefono = dr["Telefono"].ToString()!,
                            Direccion = dr["Direccion"].ToString()!
                        });
                    }
                }
            }

            return View(clientes);
        }
    }
}
