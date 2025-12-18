using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using Proyecto_Libreria_Final.Models;

namespace Proyecto_Libreria_Final.Controllers
{
    public class PedidosController : Controller
    {
        private readonly string _connectionString;

        public PedidosController(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection");
        }

        // ==========================================
        // MIS PEDIDOS - LISTADO
        // ==========================================
        public IActionResult MisPedidos()
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioId == null)
            {
                TempData["Error"] = "Debe iniciar sesión para ver sus pedidos";
                return RedirectToAction("Login", "Autenticacion");
            }

            List<dynamic> pedidos = new List<dynamic>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_HistorialPedidos", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@UsuarioID", usuarioId.Value);

                conn.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    pedidos.Add(new
                    {
                        PedidoID = Convert.ToInt32(dr["PedidoID"]),
                        FechaPedido = Convert.ToDateTime(dr["FechaPedido"]),
                        Estado = dr["Estado"].ToString(),
                        Total = Convert.ToDecimal(dr["Total"]),
                        DireccionEnvio = dr["DireccionEnvio"].ToString(),
                        CantidadItems = Convert.ToInt32(dr["CantidadItems"])
                    });
                }
            }

            return View(pedidos);
        }

        // ==========================================
        // DETALLE DE PEDIDO
        // ==========================================
        public IActionResult Detalle(int id)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (usuarioId == null)
            {
                TempData["Error"] = "Debe iniciar sesión";
                return RedirectToAction("Login", "Autenticacion");
            }

            dynamic pedido = null;
            List<dynamic> detalles = new List<dynamic>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_DetallePedido", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@PedidoID", id);

                conn.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                // Primer resultado: datos del pedido
                if (dr.Read())
                {
                    // Verificar que el pedido pertenece al usuario actual (seguridad)
                    int pedidoUsuarioId = ObtenerUsuarioIdDePedido(id);

                    if (pedidoUsuarioId != usuarioId.Value && HttpContext.Session.GetString("Rol") != "Administrador")
                    {
                        TempData["Error"] = "No tiene permiso para ver este pedido";
                        return RedirectToAction("MisPedidos");
                    }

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

            if (pedido == null)
            {
                TempData["Error"] = "Pedido no encontrado";
                return RedirectToAction("MisPedidos");
            }

            ViewBag.Pedido = pedido;
            ViewBag.Detalles = detalles;

            return View();
        }

        // ==========================================
        // TODOS LOS PEDIDOS (SOLO ADMIN)
        // ==========================================
        public IActionResult Index(string estado = null, DateTime? fechaInicio = null, DateTime? fechaFin = null)
        {
            string rol = HttpContext.Session.GetString("Rol");

            if (rol != "Administrador")
            {
                TempData["Error"] = "No tiene permisos para acceder a esta sección";
                return RedirectToAction("Index", "Home");
            }

            List<dynamic> pedidos = new List<dynamic>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT P.PedidoID, P.FechaPedido, P.Estado, P.Total, P.DireccionEnvio,
                       U.NombreUsuario, U.Nombre + ' ' + U.Apellido AS Cliente,
                       COUNT(DP.DetallePedidoID) AS CantidadItems
                FROM Pedidos P
                INNER JOIN Usuarios U ON P.UsuarioID = U.UsuarioID
                LEFT JOIN DetallePedidos DP ON P.PedidoID = DP.PedidoID
                WHERE (@Estado IS NULL OR P.Estado = @Estado)
                  AND (@FechaInicio IS NULL OR P.FechaPedido >= @FechaInicio)
                  AND (@FechaFin IS NULL OR P.FechaPedido <= @FechaFin)
                GROUP BY P.PedidoID, P.FechaPedido, P.Estado, P.Total, P.DireccionEnvio,
                         U.NombreUsuario, U.Nombre, U.Apellido
                ORDER BY P.FechaPedido DESC", conn))
            {
                cmd.Parameters.AddWithValue("@Estado", (object)estado ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@FechaInicio", (object)fechaInicio ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@FechaFin", (object)fechaFin ?? DBNull.Value);

                conn.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    pedidos.Add(new
                    {
                        PedidoID = Convert.ToInt32(dr["PedidoID"]),
                        FechaPedido = Convert.ToDateTime(dr["FechaPedido"]),
                        Estado = dr["Estado"].ToString(),
                        Total = Convert.ToDecimal(dr["Total"]),
                        NombreUsuario = dr["NombreUsuario"].ToString(),
                        Cliente = dr["Cliente"].ToString(),
                        CantidadItems = Convert.ToInt32(dr["CantidadItems"])
                    });
                }
            }

            ViewBag.EstadoFiltro = estado;
            return View(pedidos);
        }

        // ==========================================
        // ACTUALIZAR ESTADO DEL PEDIDO (ADMIN)
        // ==========================================
        [HttpPost]
        public IActionResult ActualizarEstado(int pedidoId, string nuevoEstado)
        {
            string rol = HttpContext.Session.GetString("Rol");
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            if (rol != "Administrador")
            {
                return Json(new { success = false, message = "No tiene permisos" });
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_ActualizarEstadoPedido", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@PedidoID", pedidoId);
                cmd.Parameters.AddWithValue("@NuevoEstado", nuevoEstado);
                cmd.Parameters.AddWithValue("@UsuarioID", (object)usuarioId ?? DBNull.Value);

                conn.Open();

                try
                {
                    cmd.ExecuteNonQuery();
                    return Json(new { success = true, message = "Estado actualizado correctamente" });
                }
                catch (SqlException ex)
                {
                    return Json(new { success = false, message = ex.Message });
                }
            }
        }

        // ==========================================
        // MÉTODO AUXILIAR - OBTENER USUARIO ID DEL PEDIDO
        // ==========================================
        private int ObtenerUsuarioIdDePedido(int pedidoId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand(@"
                SELECT UsuarioID FROM Pedidos WHERE PedidoID = @PedidoID", conn))
            {
                cmd.Parameters.AddWithValue("@PedidoID", pedidoId);
                conn.Open();

                object result = cmd.ExecuteScalar();
                return result != null ? Convert.ToInt32(result) : 0;
            }
        }
    }
}