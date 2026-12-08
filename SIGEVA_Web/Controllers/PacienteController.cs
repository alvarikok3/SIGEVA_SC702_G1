
using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SIGEVA_Web.Controllers
{
    public class PacienteController(
        IHttpClientFactory _http,
        IConfiguration _config) : Controller
    {
        private HttpClient CrearCliente()
        {
            var client = _http.CreateClient();
            var token = HttpContext.Session.GetString("Token");

            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }

            return client;
        }

        #region Consulta

        [HttpGet]
        public IActionResult Index()
        {
            using var client = CrearCliente();

            var urlApi = _config["Valores:UrlApi"]
                + "Paciente/ConsultarPacientes";

            var response = client.GetAsync(urlApi).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var datos = response.Content
                    .ReadFromJsonAsync<List<PacienteModel>>().Result;

                return View(datos ?? new List<PacienteModel>());
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            if (response.StatusCode == HttpStatusCode.Forbidden)
                return StatusCode(403, "Permisos insuficientes.");

            throw new Exception(
                "Ocurrió un error al consultar los pacientes.");
        }

        #endregion

        #region Detalle

        [HttpGet]
        public async Task<IActionResult> Detalle(int id)
        {
            var token = HttpContext.Session.GetString("Token");

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Index", "Login");

            if (id <= 0)
                return BadRequest("Identificador de paciente inválido.");

            using var client = CrearCliente();

            var urlApi = (_config["Valores:UrlApi"]
                ?? "https://localhost:7273/api/").TrimEnd('/')
                + "/Paciente/ConsultarPacientePorId/" + id;

            try
            {
                using var response = await client.GetAsync(urlApi);

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToAction("Index", "Login");

                if (response.StatusCode == HttpStatusCode.Forbidden)
                    return StatusCode(403, "Permisos insuficientes.");

                if (response.StatusCode == HttpStatusCode.NotFound)
                    return NotFound("El paciente no existe.");

                if (!response.IsSuccessStatusCode)
                    return StatusCode(
                        502,
                        "No fue posible consultar el detalle del paciente.");

                var paciente = await response.Content
                    .ReadFromJsonAsync<PacienteModel>();

                if (paciente == null)
                    return NotFound("Paciente no encontrado.");

                return View(paciente);
            }
            catch (HttpRequestException)
            {
                return StatusCode(
                    502,
                    "No fue posible conectar con SIGEVA_API.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    504,
                    "La consulta tardó demasiado.");
            }
        }

        #endregion

        #region Registrar

        [HttpGet]
        public IActionResult Registrar()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Registrar(PacienteModel model)
        {
            using var client = CrearCliente();

            var urlApi = _config["Valores:UrlApi"]
                + "Paciente/RegistrarPaciente";

            var response = client.PostAsJsonAsync(urlApi, model).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                return RedirectToAction("Index");
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                ViewBag.Mensaje = response.Content
                    .ReadAsStringAsync().Result;

                ViewBag.Tipo = "danger";

                return View(model);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            if (response.StatusCode == HttpStatusCode.Forbidden)
                return StatusCode(403, "Permisos insuficientes.");

            throw new Exception(
                "Ocurrió un error al registrar el paciente.");
        }

        #endregion

        #region Editar

        [HttpGet]
        public IActionResult Editar(int id)
        {
            using var client = CrearCliente();

            var urlApi = _config["Valores:UrlApi"]
                + "Paciente/ConsultarPacientePorId/" + id;

            var response = client.GetAsync(urlApi).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var datos = response.Content
                    .ReadFromJsonAsync<PacienteModel>().Result;

                return View(datos);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            if (response.StatusCode == HttpStatusCode.Forbidden)
                return StatusCode(403, "Permisos insuficientes.");

            throw new Exception(
                "Ocurrió un error al consultar el paciente.");
        }

        [HttpPost]
        public IActionResult Editar(PacienteModel model)
        {
            using var client = CrearCliente();

            var urlApi = _config["Valores:UrlApi"]
                + "Paciente/ActualizarPaciente";

            var response = client.PutAsJsonAsync(urlApi, model).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                return RedirectToAction("Index");
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                ViewBag.Mensaje = response.Content
                    .ReadAsStringAsync().Result;

                ViewBag.Tipo = "danger";

                return View(model);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            if (response.StatusCode == HttpStatusCode.Forbidden)
                return StatusCode(403, "Permisos insuficientes.");

            throw new Exception(
                "Ocurrió un error al actualizar el paciente.");
        }

        #endregion

        #region Estado

        [HttpGet]
        public IActionResult CambiarEstado(int id, bool estado)
        {
            if (string.IsNullOrWhiteSpace(
                HttpContext.Session.GetString("Token")))
            {
                return RedirectToAction("Index", "Login");
            }

            if (id <= 0)
                return BadRequest("Identificador de paciente inválido.");

            using var client = CrearCliente();

            var urlApi = _config["Valores:UrlApi"]
                + $"Paciente/CambiarEstadoPaciente/{id}/{estado}";

            var response = client.PutAsync(urlApi, null).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                TempData["Mensaje"] = estado
                    ? "El paciente fue activado correctamente."
                    : "El paciente fue desactivado correctamente.";

                TempData["Tipo"] = "success";

                return RedirectToAction("Index");
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                TempData["Mensaje"] =
                    "No fue posible cambiar el estado del paciente.";

                TempData["Tipo"] = "danger";

                return RedirectToAction("Index");
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            if (response.StatusCode == HttpStatusCode.Forbidden)
                return StatusCode(403, "Permisos insuficientes.");

            throw new Exception(
                "Ocurrió un error al cambiar el estado del paciente.");
        }

        #endregion

        #region Reporte

        [HttpGet]
        public IActionResult Reporte()
        {
            return View(new ReportePacientesFiltroModel());
        }

        [HttpPost]
        public IActionResult Reporte(ReportePacientesFiltroModel filtro)
        {
            using var client = CrearCliente();

            var urlApi = _config["Valores:UrlApi"]
                + "Paciente/ReportePacientes";

            var response = client.PostAsJsonAsync(
                urlApi,
                new { filtro.Nombre, filtro.Estado }).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                filtro.Resultados = response.Content
                    .ReadFromJsonAsync<List<PacienteModel>>().Result
                    ?? new List<PacienteModel>();

                return View(filtro);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            if (response.StatusCode == HttpStatusCode.Forbidden)
                return StatusCode(403, "Permisos insuficientes.");

            throw new Exception(
                "Ocurrió un error al generar el reporte de pacientes.");
        }

        #endregion
    }
}
