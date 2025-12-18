using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Proyecto_Libreria_Final.Models;
using System.Data;

namespace Proyecto_Libreria_Final.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LibrosApiController : ControllerBase
    {
        private readonly string _connectionString;

        public LibrosApiController(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Cadena de conexión 'DefaultConnection' no está configurada.");
        }

        // GET: api/LibrosApi
        [HttpGet]
        public IActionResult GetLibros()
        {
            var libros = new List<Libro>();

            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand("sp_BuscarLibros", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Busqueda", DBNull.Value);
                cmd.Parameters.AddWithValue("@CategoriaID", DBNull.Value);

                conn.Open();
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    libros.Add(new Libro
                    {
                        LibroID = Convert.ToInt32(dr["LibroID"]),
                        ISBN = dr["ISBN"].ToString()!,
                        Titulo = dr["Titulo"].ToString()!,
                        Autor = dr["Autor"].ToString()!,
                        CategoriaID = Convert.ToInt32(dr["CategoriaID"]),
                        Precio = Convert.ToDecimal(dr["Precio"]),
                        Stock = Convert.ToInt32(dr["Stock"]),
                        StockMinimo = dr["StockMinimo"] == DBNull.Value ? 5 : Convert.ToInt32(dr["StockMinimo"]),
                        Descripcion = dr["Descripcion"] == DBNull.Value ? "" : dr["Descripcion"].ToString()!,
                        Activo = dr["Activo"] == DBNull.Value ? true : Convert.ToBoolean(dr["Activo"]),
                        Imagen = dr["Imagen"] == DBNull.Value ? "" : dr["Imagen"].ToString()!
                    });
                }
            }

            return Ok(libros); // JSON
        }

        // POST: api/LibrosApi
        [HttpPost]
        public IActionResult CrearLibro([FromBody] Libro libro)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand("sp_CrearLibro", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@ISBN", libro.ISBN);
                cmd.Parameters.AddWithValue("@Titulo", libro.Titulo);
                cmd.Parameters.AddWithValue("@Autor", libro.Autor);
                cmd.Parameters.AddWithValue("@CategoriaID", libro.CategoriaID);
                cmd.Parameters.AddWithValue("@Precio", libro.Precio);
                cmd.Parameters.AddWithValue("@Stock", libro.Stock);
                cmd.Parameters.AddWithValue("@StockMinimo", libro.StockMinimo);
                cmd.Parameters.AddWithValue("@Descripcion", (object?)libro.Descripcion ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Imagen", (object?)libro.Imagen ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UsuarioID", DBNull.Value); // o el ID de usuario si lo quieres usar

                conn.Open();
                cmd.ExecuteNonQuery();
            }

            return Ok(new { mensaje = "Libro creado correctamente" });
        }
    }
}
