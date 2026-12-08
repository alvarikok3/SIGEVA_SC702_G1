
using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SIGEVA_Web.Controllers
{
    public class ServicioMedicoController : Controller
    {
        private readonly IHttpClientFactory _http;
        private readonly IConfiguration _config;

        public ServicioMedicoController(
            IHttpClientFactory http,
            IConfiguration config)
        {
            _http = http;
            _config = config;
        }

        private HttpClient CrearCliente()
        {
            var client = _http.CreateClient();

            var token = HttpContext.Session.GetString("Token");

            if (!string.IsNullOrWhiteSpace(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }

            return client;
        }

        private string? ObtenerUrlApi()
        {
            var urlBase = _config["Valores:UrlApi"];

            if (string.IsNullOrWhiteSpace(urlBase))
            {
                return null;
            }

            return urlBase.TrimEnd('/') + "/";
        }

        private bool EsAdministrador()
        {
            return HttpContext.Session.GetInt32("IdRol") == 1;
        }

        // ==========================================
        // HU-CAT-002
        // Consultar, buscar y filtrar servicios médicos
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? busqueda,
            int? idCategoria)
        {
            var token = HttpContext.Session.GetString("Token");

            if (string.IsNullOrWhiteSpace(token))
            {
                return RedirectToAction("Index", "Login");
            }

            if (idCategoria.HasValue && idCategoria.Value <= 0)
            {
                return BadRequest(
                    "La categoría seleccionada no es válida.");
            }

            if (busqueda != null && busqueda.Length > 150)
            {
                return BadRequest(
                    "La búsqueda no puede superar los 150 caracteres.");
            }

            using var client = CrearCliente();

            var urlBase = ObtenerUrlApi();

            if (urlBase == null)
            {
                return StatusCode(
                    500,
                    "No se ha configurado la dirección de la API.");
            }

            var respuestaCategorias = await client.GetAsync(
                urlBase + "ServicioMedico/ConsultarCategoriasServicios");

            if (respuestaCategorias.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            if (!respuestaCategorias.IsSuccessStatusCode)
            {
                return StatusCode(
                    (int)respuestaCategorias.StatusCode,
                    "No fue posible consultar las categorías.");
            }

            var categorias = await respuestaCategorias.Content
                .ReadFromJsonAsync<List<CategoriaServicioModel>>()
                ?? new List<CategoriaServicioModel>();

            ViewBag.Categorias = categorias;

            var parametros = new List<string>();

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                parametros.Add(
                    "busqueda=" + Uri.EscapeDataString(busqueda.Trim()));
            }

            if (idCategoria.HasValue)
            {
                parametros.Add(
                    "idCategoria=" + idCategoria.Value);
            }

            var urlServicios =
                urlBase + "ServicioMedico/ConsultarCatalogoServicios";

            if (parametros.Count > 0)
            {
                urlServicios += "?" + string.Join("&", parametros);
            }

            var respuestaServicios =
                await client.GetAsync(urlServicios);

            if (respuestaServicios.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            if (!respuestaServicios.IsSuccessStatusCode)
            {
                return StatusCode(
                    (int)respuestaServicios.StatusCode,
                    "No fue posible consultar los servicios médicos.");
            }

            var servicios = await respuestaServicios.Content
                .ReadFromJsonAsync<List<ServicioMedicoModel>>()
                ?? new List<ServicioMedicoModel>();

            ViewBag.Busqueda = busqueda;
            ViewBag.IdCategoria = idCategoria;

            return View(servicios);
        }

        // ==========================================
        // HU-CAT-004
        // Consultar servicios para administración
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Administracion()
        {
            var token = HttpContext.Session.GetString("Token");

            if (string.IsNullOrWhiteSpace(token))
            {
                return RedirectToAction("Index", "Login");
            }

            if (!EsAdministrador())
            {
                return Forbid();
            }

            var urlBase = ObtenerUrlApi();

            if (urlBase == null)
            {
                return StatusCode(
                    500,
                    "No se ha configurado la dirección de la API.");
            }

            using var client = CrearCliente();

            var respuesta = await client.GetAsync(
                urlBase + "ServicioMedico/ConsultarServiciosAdministracion");

            if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            {
                return Forbid();
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                return StatusCode(
                    (int)respuesta.StatusCode,
                    "No fue posible consultar los servicios para administración.");
            }

            var servicios = await respuesta.Content
                .ReadFromJsonAsync<List<ServicioMedicoModel>>()
                ?? new List<ServicioMedicoModel>();

            return View(servicios);
        }

        // ==========================================
        // HU-CAT-004
        // Actualizar estado y orden de un servicio
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActualizarEstadoOrden(
            int idServicio,
            bool estado,
            int orden)
        {
            var token = HttpContext.Session.GetString("Token");

            if (string.IsNullOrWhiteSpace(token))
            {
                return RedirectToAction("Index", "Login");
            }

            if (!EsAdministrador())
            {
                return Forbid();
            }

            if (idServicio <= 0 || orden <= 0)
            {
                TempData["Error"] =
                    "Debe seleccionar un servicio y un orden válido.";

                return RedirectToAction(nameof(Administracion));
            }

            var urlBase = ObtenerUrlApi();

            if (urlBase == null)
            {
                return StatusCode(
                    500,
                    "No se ha configurado la dirección de la API.");
            }

            using var client = CrearCliente();

            var datos = new
            {
                IdServicio = idServicio,
                Estado = estado,
                Orden = orden
            };

            var respuesta = await client.PutAsJsonAsync(
                urlBase + "ServicioMedico/ActualizarEstadoOrdenServicio",
                datos);

            if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            {
                return Forbid();
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                TempData["Error"] =
                    "No fue posible actualizar el servicio médico.";

                return RedirectToAction(nameof(Administracion));
            }

            TempData["Exito"] =
                "El servicio médico se actualizó correctamente.";

            return RedirectToAction(nameof(Administracion));
        }
    }
}
