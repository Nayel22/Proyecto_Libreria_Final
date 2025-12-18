using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using Proyecto_Libreria_Final.Models;
using System.Linq;

namespace Proyecto_Libreria_Final.Controllers
{
    public class CarritoController : Controller
    {
        private readonly string _connectionString;

        public CarritoController(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Cadena de conexión 'DefaultConnection' no está configurada.");
        }

        // ==========================================
        // VER CARRITO
        // ==========================================
        public IActionResult Index()
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioId == null)
            {
                TempData["Error"] = "Debe iniciar sesión para ver el carrito";
                return RedirectToAction("Login", "Autenticacion");
            }

            List<dynamic> carrito = ObtenerCarrito(usuarioId.Value);

            decimal total = carrito.Sum(item => (decimal)item.Subtotal);
            ViewBag.Total = total;

            return View(carrito);
        }

        // ==========================================
        // AGREGAR AL CARRITO
        // ==========================================
        [HttpPost]
        public IActionResult Agregar(int libroId, int cantidad = 1)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioId == null)
            {
                TempData["Error"] = "Debe iniciar sesión para agregar productos al carrito";
                return RedirectToAction("Login", "Autenticacion");
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_AgregarAlCarrito", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@UsuarioID", usuarioId.Value);
                cmd.Parameters.AddWithValue("@LibroID", libroId);
                cmd.Parameters.AddWithValue("@Cantidad", cantidad);

                conn.Open();

                try
                {
                    cmd.ExecuteNonQuery();
                    TempData["Mensaje"] = "Producto agregado al carrito exitosamente";
                }
                catch (SqlException ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }

            return RedirectToAction("Index", "Libros");
        }

        // ==========================================
        // ACTUALIZAR CANTIDAD EN CARRITO (AJAX)
        // ==========================================
        [HttpPost]
        public IActionResult ActualizarCantidad(int carritoId, int cantidad)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioId == null)
            {
                return Json(new { success = false, message = "Sesión expirada" });
            }

            if (cantidad <= 0)
            {
                return Json(new { success = false, message = "La cantidad debe ser mayor a cero" });
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE CarritoCompras 
                SET Cantidad = @Cantidad 
                WHERE CarritoID = @CarritoID AND UsuarioID = @UsuarioID", conn))
            {
                cmd.Parameters.AddWithValue("@CarritoID", carritoId);
                cmd.Parameters.AddWithValue("@Cantidad", cantidad);
                cmd.Parameters.AddWithValue("@UsuarioID", usuarioId.Value);

                conn.Open();

                try
                {
                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        // Volvemos a leer el carrito para recalcular totales
                        List<dynamic> carrito = ObtenerCarrito(usuarioId.Value);

                        decimal total = carrito.Sum(item => (decimal)item.Subtotal);

                        var item = carrito.FirstOrDefault(c => c.CarritoID == carritoId);
                        decimal subtotal = item != null ? (decimal)item.Subtotal : 0;

                        return Json(new { success = true, subtotal = subtotal, total = total });
                    }
                    else
                    {
                        return Json(new { success = false, message = "No se pudo actualizar" });
                    }
                }
                catch (SqlException ex)
                {
                    return Json(new { success = false, message = ex.Message });
                }
            }
        }

        // ==========================================
        // ELIMINAR DEL CARRITO
        // ==========================================
        public IActionResult Eliminar(int carritoId)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioId == null)
            {
                TempData["Error"] = "Sesión expirada";
                return RedirectToAction("Login", "Autenticacion");
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(@"
                DELETE FROM CarritoCompras 
                WHERE CarritoID = @CarritoID AND UsuarioID = @UsuarioID", conn))
            {
                cmd.Parameters.AddWithValue("@CarritoID", carritoId);
                cmd.Parameters.AddWithValue("@UsuarioID", usuarioId.Value);

                conn.Open();

                try
                {
                    cmd.ExecuteNonQuery();
                    TempData["Mensaje"] = "Producto eliminado del carrito";
                }
                catch (SqlException ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }

            return RedirectToAction("Index");
        }

        // ==========================================
        // VACIAR CARRITO
        // ==========================================
        public IActionResult Vaciar()
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioId == null)
            {
                TempData["Error"] = "Sesión expirada";
                return RedirectToAction("Login", "Autenticacion");
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(@"
                DELETE FROM CarritoCompras WHERE UsuarioID = @UsuarioID", conn))
            {
                cmd.Parameters.AddWithValue("@UsuarioID", usuarioId.Value);

                conn.Open();

                try
                {
                    cmd.ExecuteNonQuery();
                    TempData["Mensaje"] = "Carrito vaciado exitosamente";
                }
                catch (SqlException ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }

            return RedirectToAction("Index");
        }

        // ==========================================
        // FINALIZAR COMPRA - VISTA
        // ==========================================
        public IActionResult FinalizarCompra()
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioId == null)
            {
                TempData["Error"] = "Debe iniciar sesión";
                return RedirectToAction("Login", "Autenticacion");
            }

            List<dynamic> carrito = ObtenerCarrito(usuarioId.Value);

            if (carrito.Count == 0)
            {
                TempData["Error"] = "El carrito está vacío";
                return RedirectToAction("Index");
            }

            decimal total = carrito.Sum(item => (decimal)item.Subtotal);
            ViewBag.Total = total;
            ViewBag.Carrito = carrito;

            string direccion = ObtenerDireccionUsuario(usuarioId.Value);
            ViewBag.DireccionUsuario = direccion;

            return View();
        }

        // ==========================================
        // CREAR PEDIDO - POST
        // ==========================================
        [HttpPost]
        public IActionResult CrearPedido(string direccionEnvio)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioId == null)
            {
                TempData["Error"] = "Sesión expirada";
                return RedirectToAction("Login", "Autenticacion");
            }

            if (string.IsNullOrWhiteSpace(direccionEnvio))
            {
                TempData["Error"] = "Debe proporcionar una dirección de envío";
                return RedirectToAction("FinalizarCompra");
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_CrearPedido", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@UsuarioID", usuarioId.Value);
                cmd.Parameters.AddWithValue("@DireccionEnvio", direccionEnvio);

                conn.Open();

                try
                {
                    SqlDataReader dr = cmd.ExecuteReader();

                    if (dr.Read())
                    {
                        int pedidoId = Convert.ToInt32(dr["PedidoID"]);
                        TempData["Mensaje"] = $"¡Pedido #{pedidoId} creado exitosamente!";
                        return RedirectToAction("Confirmacion", new { pedidoId = pedidoId });
                    }
                    else
                    {
                        TempData["Error"] = "No se pudo crear el pedido";
                        return RedirectToAction("FinalizarCompra");
                    }
                }
                catch (SqlException ex)
                {
                    TempData["Error"] = ex.Message;
                    return RedirectToAction("FinalizarCompra");
                }
            }
        }

        // ==========================================
        // CONFIRMACIÓN DE PEDIDO
        // ==========================================
        public IActionResult Confirmacion(int pedidoId)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioId == null)
            {
                return RedirectToAction("Login", "Autenticacion");
            }

            dynamic? pedido = null;
            List<dynamic> detalles = new List<dynamic>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_DetallePedido", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@PedidoID", pedidoId);

                conn.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                // Primer resultado: datos del pedido
                if (dr.Read())
                {
                    pedido = new
                    {
                        PedidoID = Convert.ToInt32(dr["PedidoID"]),
                        FechaPedido = Convert.ToDateTime(dr["FechaPedido"]),
                        Estado = dr["Estado"].ToString(),
                        Total = Convert.ToDecimal(dr["Total"]),
                        DireccionEnvio = dr["DireccionEnvio"].ToString(),
                        Cliente = dr["Cliente"].ToString(),
                        Email = dr["Email"].ToString(),
                        Telefono = dr["Telefono"].ToString()
                    };
                }

                // Segundo resultado: detalles del pedido
                if (dr.NextResult())
                {
                    while (dr.Read())
                    {
                        detalles.Add(new
                        {
                            Titulo = dr["Titulo"].ToString(),
                            Autor = dr["Autor"].ToString(),
                            Cantidad = Convert.ToInt32(dr["Cantidad"]),
                            PrecioUnitario = Convert.ToDecimal(dr["PrecioUnitario"]),
                            Subtotal = Convert.ToDecimal(dr["Subtotal"])
                        });
                    }
                }
            }

            ViewBag.Pedido = pedido;
            ViewBag.Detalles = detalles;

            return View();
        }

        // ==========================================
        // MÉTODO AUXILIAR - OBTENER CARRITO
        // ==========================================
        private List<dynamic> ObtenerCarrito(int usuarioId)
        {
            List<dynamic> carrito = new List<dynamic>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_VerCarrito", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@UsuarioID", usuarioId);

                conn.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    carrito.Add(new
                    {
                        CarritoID = Convert.ToInt32(dr["CarritoID"]),
                        LibroID = Convert.ToInt32(dr["LibroID"]),
                        Titulo = dr["Titulo"].ToString(),
                        Autor = dr["Autor"].ToString(),
                        Precio = Convert.ToDecimal(dr["Precio"]),
                        Cantidad = Convert.ToInt32(dr["Cantidad"]),
                        Subtotal = Convert.ToDecimal(dr["Subtotal"]),
                        Imagen = dr["Imagen"] == DBNull.Value ? "" : dr["Imagen"].ToString()
                    });
                }
            }

            return carrito;
        }

        // ==========================================
        // OBTENER CANTIDAD DE ITEMS EN EL CARRITO (AJAX)
        // ==========================================
        [HttpGet]
        public JsonResult ObtenerCantidadItems()
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioId == null)
            {
                return Json(new { cantidad = 0 });
            }

            int cantidadTotal = 0;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT ISNULL(SUM(Cantidad), 0) 
                FROM CarritoCompras 
                WHERE UsuarioID = @UsuarioID", conn))
            {
                cmd.Parameters.AddWithValue("@UsuarioID", usuarioId.Value);
                conn.Open();

                cantidadTotal = Convert.ToInt32(cmd.ExecuteScalar());
            }

            return Json(new { cantidad = cantidadTotal });
        }

        // ==========================================
        // MÉTODO AUXILIAR - OBTENER DIRECCIÓN DEL USUARIO
        // ==========================================
        private string ObtenerDireccionUsuario(int usuarioId)
        {
            string direccion = "";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT Direccion FROM Usuarios WHERE UsuarioID = @UsuarioID", conn))
            {
                cmd.Parameters.AddWithValue("@UsuarioID", usuarioId);
                conn.Open();

                object? result = cmd.ExecuteScalar();
                direccion = result?.ToString() ?? "";
            }

            return direccion;
        }
    }
}
