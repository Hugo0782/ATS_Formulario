using ATS_Formulario.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Text.Json;

namespace ATS_Formulario.Controllers
{
    public class HomeController : Controller
    {
        private readonly string _connectionString;
        private readonly string _cloudflareSecret;
        private readonly IHttpClientFactory _httpClientFactory;

        public HomeController(IConfiguration configuration, IHttpClientFactory httpClientFactory)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _cloudflareSecret = configuration["Cloudflare:SecretKey"];
            _httpClientFactory = httpClientFactory;
        }

        // Página de bienvenida
        public IActionResult Welcome()
        {
            return View();
        }

        // GET - Muestra el formulario
        public IActionResult Index()
        {
            var modelo = new CandidatoViewModel
            {
                Posiciones = ObtenerPosiciones()
            };
            return View(modelo);
        }

        // POST - Recibe el formulario
        [HttpPost]
        public async Task<IActionResult> Index(CandidatoViewModel modelo)
        {
            if (!await VerificarCloudflare(modelo.CloudflareToken))
            {
                ModelState.AddModelError("", "Verificación anti-spam fallida. Inténtalo de nuevo.");
                modelo.Posiciones = ObtenerPosiciones();
                return View(modelo);
            }

            if (modelo.CV != null)
            {
                var extension = Path.GetExtension(modelo.CV.FileName).ToLower();
                if (extension != ".pdf")
                {
                    ModelState.AddModelError("CV", "Solo se permiten archivos PDF.");
                    modelo.Posiciones = ObtenerPosiciones();
                    return View(modelo);
                }

                if (modelo.CV.Length > 10 * 1024 * 1024)
                {
                    ModelState.AddModelError("CV", "El archivo no puede superar los 10MB.");
                    modelo.Posiciones = ObtenerPosiciones();
                    return View(modelo);
                }
            }

            if (!ModelState.IsValid)
            {
                modelo.Posiciones = ObtenerPosiciones();
                return View(modelo);
            }

            byte[] cvBytes = null;
            string cvNombre = null;
            if (modelo.CV != null)
            {
                using var ms = new MemoryStream();
                await modelo.CV.CopyToAsync(ms);
                cvBytes = ms.ToArray();
                cvNombre = modelo.CV.FileName;
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();

                var sql = @"INSERT INTO Candidato 
                            (Nombre, Apellidos, Email, Telefono, PosicionId, EstadoId, CV, CVNombreFichero)
                            VALUES 
                            (@Nombre, @Apellidos, @Email, @Telefono, @PosicionId, 1, @CV, @CVNombre)";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Nombre", modelo.Nombre);
                cmd.Parameters.AddWithValue("@Apellidos", modelo.Apellidos);
                cmd.Parameters.AddWithValue("@Email", modelo.Email);
                cmd.Parameters.AddWithValue("@Telefono", modelo.Telefono ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@PosicionId", modelo.PosicionId);
                cmd.Parameters.AddWithValue("@CV", cvBytes ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CVNombre", cvNombre ?? (object)DBNull.Value);

                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error al guardar: " + ex.Message);
                modelo.Posiciones = ObtenerPosiciones();
                return View(modelo);
            }

            return RedirectToAction("Gracias");
        }

        public IActionResult Gracias()
        {
            return View();
        }

        private List<Posicion> ObtenerPosiciones()
        {
            var posiciones = new List<Posicion>();

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();

                var sql = "SELECT Id, Titulo, Descripcion FROM Posicion WHERE Activa = 1";
                using var cmd = new SqlCommand(sql, conn);
                using var reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    posiciones.Add(new Posicion
                    {
                        Id = reader.GetInt32(0),
                        Titulo = reader.GetString(1),
                        Descripcion = reader.IsDBNull(2) ? "" : reader.GetString(2)
                    });
                }
            }
            catch
            {
                // Devuelve lista vacía si no hay BD disponible
            }

            return posiciones;
        }

        private async Task<bool> VerificarCloudflare(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;

            try
            {
                var client = _httpClientFactory.CreateClient();
                var response = await client.PostAsync(
                    "https://challenges.cloudflare.com/turnstile/v0/siteverify",
                    new FormUrlEncodedContent(new[]
                    {
                        new KeyValuePair<string, string>("secret", _cloudflareSecret),
                        new KeyValuePair<string, string>("response", token)
                    })
                );

                var json = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                return doc.RootElement.GetProperty("success").GetBoolean();
            }
            catch
            {
                return false;
            }
        }
    }
}