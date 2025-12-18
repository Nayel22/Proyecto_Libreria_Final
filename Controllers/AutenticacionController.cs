using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Proyecto_Libreria_Final.Models;
using System.Data;

namespace Proyecto_Libreria_Final.Controllers
{
    public class AutenticacionController : Controller
    {
        private readonly string _connectionString;

        public AutenticacionController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Cadena de conexión 'DefaultConnection' no está configurada.");
        }

        // ============================
        // REGISTRAR (GET)
        // ============================
        [HttpGet]
        public IActionResult Registrar()
        {
            return View();
        }

        // ============================
        // REGISTRAR (POST)
        // ============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Registrar(Usuarios modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_Usuarios_Registrar", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@Nombre", modelo.Nombre);
                cmd.Parameters.AddWithValue("@Apellido", modelo.Apellido);
                cmd.Parameters.AddWithValue("@NombreUsuario", modelo.NombreUsuario);
                cmd.Parameters.AddWithValue("@Email", modelo.Email);
                cmd.Parameters.AddWithValue("@Contrasenha", modelo.Contrasenha);
                cmd.Parameters.AddWithValue("@Telefono", (object?)modelo.Telefono ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@RolID", modelo.RolID);             
                cmd.Parameters.AddWithValue("@Direccion", (object?)modelo.Direccion ?? DBNull.Value);

                conn.Open();

                try
                {
                    cmd.ExecuteNonQuery();
                    TempData["Mensaje"] = "Usuario registrado correctamente. Ahora puede iniciar sesión.";
                    return RedirectToAction("Login");
                }
                catch (SqlException ex)
                {
                    ViewBag.Error = ex.Message;
                    return View(modelo);
                }
            }
        }

        // ============================
        // LOGIN (GET)
        // ============================
        [HttpGet]
        public IActionResult Login()
        {
            if (TempData["Mensaje"] != null)
                ViewBag.Mensaje = TempData["Mensaje"];

            return View();
        }

        // ============================
        // LOGIN (POST)
        // ============================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string nombreUsuario, string contrasenha)
        {
            if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrWhiteSpace(contrasenha))
            {
                ViewBag.Error = "Debe indicar nombre de usuario y contraseña.";
                return View();
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_Usuarios_Login", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@NombreUsuario", nombreUsuario);
                cmd.Parameters.AddWithValue("@Contrasenha", contrasenha);

                conn.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    int usuarioId = Convert.ToInt32(dr["UsuarioID"]);
                    string usuario = dr["NombreUsuario"].ToString()!;
                    string rol = dr["Rol"].ToString()!;   

                    // Guardar en sesión
                    HttpContext.Session.SetInt32("UsuarioID", usuarioId);
                    HttpContext.Session.SetString("Usuario", usuario);
                    HttpContext.Session.SetString("Rol", rol);

                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    ViewBag.Error = "Usuario o contraseña incorrectos.";
                    return View();
                }
            }
        }

        // ============================
        // LOGOUT
        // ============================
        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
