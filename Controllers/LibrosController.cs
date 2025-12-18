using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Proyecto_Libreria_Final.Models;
using System.Data;

namespace Proyecto_Libreria_Final.Controllers
{
    public class LibrosController : Controller
    {
        private readonly string _connectionString;

        public LibrosController(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Cadena de conexión 'DefaultConnection' no está configurada.");
        }

        // ==========================================
        // MÉTODO AUXILIAR: VALIDAR SI ES ADMIN
        // ==========================================
        private bool EsAdmin()
        {
            var rol = HttpContext.Session.GetString("Rol");
            var usuario = HttpContext.Session.GetString("Usuario");

            return rol == "Administrador" || usuario == "admin";
        }

        // ==========================================
        // VISTA PRINCIPAL - LISTADO DE LIBROS
        // ==========================================
        public IActionResult Index(string? busqueda, int? categoriaId)
        {
            List<dynamic> libros = new List<dynamic>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_BuscarLibros", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@Busqueda", (object?)busqueda ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@CategoriaID", (object?)categoriaId ?? DBNull.Value);

                conn.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    libros.Add(new
                    {
                        LibroID = Convert.ToInt32(dr["LibroID"]),
                        ISBN = dr["ISBN"].ToString()!,
                        Titulo = dr["Titulo"].ToString()!,
                        Autor = dr["Autor"].ToString()!,
                        Precio = Convert.ToDecimal(dr["Precio"]),
                        Stock = Convert.ToInt32(dr["Stock"]),
                        StockMinimo = dr["StockMinimo"] == DBNull.Value
                                        ? 5
                                        : Convert.ToInt32(dr["StockMinimo"]),
                        Descripcion = dr["Descripcion"] == DBNull.Value
                                        ? ""
                                        : dr["Descripcion"].ToString()!,
                        NombreCategoria = dr["NombreCategoria"].ToString()!,
                        Imagen = dr["Imagen"] == DBNull.Value
                                    ? ""
                                    : dr["Imagen"].ToString()!
                    });
                }
            }

            // Cargar categorías para el filtro
            ViewBag.Categorias = ObtenerCategorias();

            return View(libros);
        }

        // ==========================================
        // CREAR LIBRO - GET
        // ==========================================
        public IActionResult Crear()
        {
            if (!EsAdmin())
            {
                TempData["Error"] = "No tiene permisos para crear libros.";
                return RedirectToAction("Index");
            }

            ViewBag.Categorias = ObtenerCategorias();
            return View();
        }

        // ==========================================
        // CREAR LIBRO - POST
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Crear(Libro libro)
        {
            if (!EsAdmin())
            {
                TempData["Error"] = "No tiene permisos para crear libros.";
                return RedirectToAction("Index");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Categorias = ObtenerCategorias();
                return View(libro);
            }

            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_CrearLibro", conn))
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
                cmd.Parameters.AddWithValue("@UsuarioID", (object?)usuarioId ?? DBNull.Value);

                conn.Open();

                try
                {
                    cmd.ExecuteNonQuery();
                    TempData["Mensaje"] = "Libro creado exitosamente";
                    return RedirectToAction("Index");
                }
                catch (SqlException ex)
                {
                    ViewBag.Error = ex.Message;
                    ViewBag.Categorias = ObtenerCategorias();
                    return View(libro);
                }
            }
        }

        // ==========================================
        // EDITAR LIBRO - GET
        // ==========================================
        public IActionResult Editar(int id)
        {
            if (!EsAdmin())
            {
                TempData["Error"] = "No tiene permisos para editar libros.";
                return RedirectToAction("Index");
            }

            Libro? libro = null;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("SELECT * FROM Libros WHERE LibroID = @LibroID", conn))
            {
                cmd.Parameters.AddWithValue("@LibroID", id);
                conn.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    libro = new Libro
                    {
                        LibroID = Convert.ToInt32(dr["LibroID"]),
                        ISBN = dr["ISBN"].ToString()!,
                        Titulo = dr["Titulo"].ToString()!,
                        Autor = dr["Autor"].ToString()!,
                        CategoriaID = Convert.ToInt32(dr["CategoriaID"]),
                        Precio = Convert.ToDecimal(dr["Precio"]),
                        Stock = Convert.ToInt32(dr["Stock"]),
                        StockMinimo = dr["StockMinimo"] == DBNull.Value
                                        ? 5
                                        : Convert.ToInt32(dr["StockMinimo"]),
                        Descripcion = dr["Descripcion"] == DBNull.Value
                                        ? ""
                                        : dr["Descripcion"].ToString()!,
                        Activo = dr["Activo"] == DBNull.Value
                                    ? true
                                    : Convert.ToBoolean(dr["Activo"]),
                        Imagen = dr["Imagen"] == DBNull.Value
                                    ? ""
                                    : dr["Imagen"].ToString()!
                    };
                }
            }

            if (libro == null)
            {
                return NotFound();
            }

            ViewBag.Categorias = ObtenerCategorias();
            return View(libro);
        }

        // ==========================================
        // EDITAR LIBRO - POST
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Editar(Libro libro)
        {
            if (!EsAdmin())
            {
                TempData["Error"] = "No tiene permisos para editar libros.";
                return RedirectToAction("Index");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Categorias = ObtenerCategorias();
                return View(libro);
            }

            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_ActualizarLibro", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@LibroID", libro.LibroID);
                cmd.Parameters.AddWithValue("@ISBN", libro.ISBN);
                cmd.Parameters.AddWithValue("@Titulo", libro.Titulo);
                cmd.Parameters.AddWithValue("@Autor", libro.Autor);
                cmd.Parameters.AddWithValue("@CategoriaID", libro.CategoriaID);
                cmd.Parameters.AddWithValue("@Precio", libro.Precio);
                cmd.Parameters.AddWithValue("@Stock", libro.Stock);
                cmd.Parameters.AddWithValue("@StockMinimo", libro.StockMinimo);
                cmd.Parameters.AddWithValue("@Descripcion", (object?)libro.Descripcion ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Activo", libro.Activo);
                cmd.Parameters.AddWithValue("@Imagen", (object?)libro.Imagen ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@UsuarioID", (object?)usuarioId ?? DBNull.Value);

                conn.Open();

                try
                {
                    cmd.ExecuteNonQuery();
                    TempData["Mensaje"] = "Libro actualizado exitosamente";
                    return RedirectToAction("Index");
                }
                catch (SqlException ex)
                {
                    ViewBag.Error = ex.Message;
                    ViewBag.Categorias = ObtenerCategorias();
                    return View(libro);
                }
            }
        }

        // ==========================================
        // ELIMINAR LIBRO (DESACTIVAR / ELIMINAR)
        // ==========================================
        public IActionResult Eliminar(int id)
        {
            if (!EsAdmin())
            {
                TempData["Error"] = "No tiene permisos para eliminar libros.";
                return RedirectToAction("Index");
            }

            int? usuarioId = HttpContext.Session.GetInt32("UsuarioID");

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_EliminarLibro", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@LibroID", id);
                cmd.Parameters.AddWithValue("@UsuarioID", (object?)usuarioId ?? DBNull.Value);

                conn.Open();

                try
                {
                    cmd.ExecuteNonQuery();
                    TempData["Mensaje"] = "Libro eliminado exitosamente";
                }
                catch (SqlException ex)
                {
                    TempData["Error"] = ex.Message;
                }
            }

            return RedirectToAction("Index");
        }

        // ==========================================
        // LIBROS CON STOCK BAJO
        // ==========================================
        public IActionResult StockBajo()
        {
            if (!EsAdmin())
            {
                TempData["Error"] = "No tiene permisos para ver el stock bajo.";
                return RedirectToAction("Index");
            }

            List<dynamic> libros = new List<dynamic>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("sp_LibrosStockBajo", conn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                conn.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    libros.Add(new
                    {
                        LibroID = Convert.ToInt32(dr["LibroID"]),
                        Titulo = dr["Titulo"].ToString()!,
                        Autor = dr["Autor"].ToString()!,
                        Stock = Convert.ToInt32(dr["Stock"]),
                        StockMinimo = Convert.ToInt32(dr["StockMinimo"]),
                        NombreCategoria = dr["NombreCategoria"].ToString()!,
                        Imagen = dr["Imagen"] == DBNull.Value
                                    ? ""
                                    : dr["Imagen"].ToString()!
                    });
                }
            }

            return View(libros);
        }

        // ==========================================
        // MÉTODO AUXILIAR - OBTENER CATEGORÍAS
        // ==========================================
        private List<Categoria> ObtenerCategorias()
        {
            List<Categoria> categorias = new List<Categoria>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            using (SqlCommand cmd = new SqlCommand("SELECT CategoriaID, NombreCategoria FROM Categorias ORDER BY NombreCategoria", conn))
            {
                conn.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    categorias.Add(new Categoria
                    {
                        CategoriaID = Convert.ToInt32(dr["CategoriaID"]),
                        NombreCategoria = dr["NombreCategoria"].ToString()!
                    });
                }
            }

            return categorias;
        }
    }
}
