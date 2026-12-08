
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SIGEVA_Web.Controllers
{
    public class AuditoriaController : Controller
    {
        private readonly IHttpClientFactory _httpClient;
        private readonly IConfiguration _configuration;

        public AuditoriaController(
            IHttpClientFactory httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        private string UrlApi =>
            (_configuration["Valores:UrlApi"]
                ?? "https://localhost:7273/api/")
            .TrimEnd('/') + "/Auditoria/Consultar";

        [HttpGet]
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public async Task<IActionResult> Index(
            string? modulo = null,
            DateTime? fechaInicio = null,
            DateTime? fechaFin = null)
        {
            var token = HttpContext.Session.GetString("Token");

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Index", "Login");

            // Comprobación preliminar de la sesión web.
            if (HttpContext.Session.GetInt32("IdUsuario") != 1 ||
                HttpContext.Session.GetInt32("IdRol") != 1)
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden);
            }

            if (fechaInicio.HasValue &&
                fechaFin.HasValue &&
                fechaInicio.Value.Date > fechaFin.Value.Date)
            {
                return BadRequest(
                    "La fecha inicial no puede ser posterior a la final.");
            }

            using var client = _httpClient.CreateClient();

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var parametros = new List<string>();

            if (!string.IsNullOrWhiteSpace(modulo))
                parametros.Add(
                    "modulo=" + Uri.EscapeDataString(modulo));

            if (fechaInicio.HasValue)
                parametros.Add(
                    "fechaInicio=" +
                    Uri.EscapeDataString(
                        fechaInicio.Value.ToString("yyyy-MM-dd")));

            if (fechaFin.HasValue)
                parametros.Add(
                    "fechaFin=" +
                    Uri.EscapeDataString(
                        fechaFin.Value.ToString("yyyy-MM-dd")));

            var url = UrlApi;

            if (parametros.Count > 0)
                url += "?" + string.Join("&", parametros);

            try
            {
                using var response = await client.GetAsync(url);

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    HttpContext.Session.Clear();
                    return RedirectToAction("Index", "Login");
                }

                if (response.StatusCode == HttpStatusCode.Forbidden)
                {
                    return StatusCode(
                        StatusCodes.Status403Forbidden);
                }

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode(
                        StatusCodes.Status502BadGateway,
                        "No fue posible consultar la auditoría.");
                }

                var resultado =
                    await response.Content.ReadFromJsonAsync<
                        AuditoriaRespuestaWebModel>();

                // La API ya validó los permisos.
                return View(resultado ??
                    new AuditoriaRespuestaWebModel());
            }
            catch (HttpRequestException)
            {
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    "No fue posible conectar con SIGEVA_API.");
            }
            catch (TaskCanceledException)
            {
                return StatusCode(
                    StatusCodes.Status504GatewayTimeout,
                    "La consulta de auditoría tardó demasiado.");
            }
        }
    }

    public class AuditoriaRespuestaWebModel
    {
        public int Total { get; set; }

        public List<AuditoriaRegistroWebModel> Registros { get; set; }
            = new();
    }

    public class AuditoriaRegistroWebModel
    {
        public int IdAuditoria { get; set; }
        public int? IdUsuario { get; set; }
        public string? NombreUsuario { get; set; }
        public string Modulo { get; set; } = "";
        public string Accion { get; set; } = "";
        public string? Descripcion { get; set; }
        public string? RegistroAfectado { get; set; }
        public DateTime Fecha { get; set; }
    }
}
