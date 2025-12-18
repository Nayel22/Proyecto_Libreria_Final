using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using Proyecto_Libreria_Final.Models;

namespace Proyecto_Libreria_Final.Controllers
{
    public class BitacoraController : Controller
    {
        private readonly string _connectionString;

        public BitacoraController(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection");
        }

        public IActionResult Index(int? usuarioId, DateTime? fechaInicio, DateTime? fechaFin, int top = 100)
        {
            // Debug: verificar qué valores están llegando
            System.Diagnostics.Debug.WriteLine($"UsuarioID: {usuarioId}");
            System.Diagnostics.Debug.WriteLine($"FechaInicio: {fechaInicio}");
            System.Diagnostics.Debug.WriteLine($"FechaFin: {fechaFin}");
            System.Diagnostics.Debug.WriteLine($"Top: {top}");

            List<Bitacora> lista = new List<Bitacora>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                using (SqlCommand cmd = new SqlCommand("sp_VerBitacora", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;

                    // Agregar parámetros con valores apropiados
                    if (usuarioId.HasValue)
                        cmd.Parameters.AddWithValue("@UsuarioID", usuarioId.Value);
                    else
                        cmd.Parameters.AddWithValue("@UsuarioID", DBNull.Value);

                    if (fechaInicio.HasValue)
                        cmd.Parameters.AddWithValue("@FechaInicio", fechaInicio.Value);
                    else
                        cmd.Parameters.AddWithValue("@FechaInicio", DBNull.Value);

                    if (fechaFin.HasValue)
                    {
                        // Agregar 23:59:59 a la fecha fin para incluir todo el día
                        DateTime fechaFinCompleta = fechaFin.Value.Date.AddHours(23).AddMinutes(59).AddSeconds(59);
                        cmd.Parameters.AddWithValue("@FechaFin", fechaFinCompleta);
                    }
                    else
                        cmd.Parameters.AddWithValue("@FechaFin", DBNull.Value);

                    cmd.Parameters.AddWithValue("@Top", top);

                    conn.Open();
                    
                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            lista.Add(new Bitacora
                            {
                                BitacoraID = Convert.ToInt32(dr["BitacoraID"]),
                                FechaAccion = Convert.ToDateTime(dr["FechaAccion"]),
                                UsuarioNombre = dr["Usuario"].ToString(),
                                Accion = dr["Accion"].ToString(),
                                Descripcion = dr["Descripcion"].ToString(),
                                Tabla = dr["Tabla"].ToString(),
                                Exitoso = Convert.ToBoolean(dr["Exitoso"])
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log del error para debugging
                System.Diagnostics.Debug.WriteLine($"Error en Index: {ex.Message}");
                ViewBag.Error = $"Error al consultar la bitácora: {ex.Message}";
            }

            return View(lista);
        }
    }
}