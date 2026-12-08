
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SIGEVA_Web.Controllers;

[AutoValidateAntiforgeryToken]
public class PagosController(
    IHttpClientFactory factory,
    IConfiguration config) : Controller
{
    private string Base =>
        (config["Valores:UrlApi"] ??
        "https://localhost:7273/api/")
        .TrimEnd('/') + "/Sprint4/Pagos";

    private bool Admin =>
        HttpContext.Session.GetInt32("IdRol") == 1;

    private HttpClient Client()
    {
        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                HttpContext.Session.GetString("Token"));

        return client;
    }

    // CONSULTAR PAGOS Y PACIENTES ACTIVOS
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (string.IsNullOrWhiteSpace(
            HttpContext.Session.GetString("Token")))
        {
            return RedirectToAction("Index", "Login");
        }

        if (!Admin)
            return StatusCode(403);

        using var client = Client();

        try
        {
            using var respuesta =
                await client.GetAsync(Base);

            if (!respuesta.IsSuccessStatusCode)
                return StatusCode((int)respuesta.StatusCode);

            var pagos = await respuesta.Content
                .ReadFromJsonAsync<List<PagoWebModel>>()
                ?? new List<PagoWebModel>();

            using var respuestaPacientes =
                await client.GetAsync(Base + "/pacientes");

            var pacientes = respuestaPacientes.IsSuccessStatusCode
                ? await respuestaPacientes.Content
                    .ReadFromJsonAsync<List<PacientePagoWebModel>>()
                : new List<PacientePagoWebModel>();

            ViewBag.Pacientes = pacientes
                ?? new List<PacientePagoWebModel>();

            if (!respuestaPacientes.IsSuccessStatusCode)
            {
                ViewBag.Error =
                    "No fue posible consultar los pacientes activos.";
            }

            return View(pagos);
        }
        catch (HttpRequestException)
        {
            ViewBag.Error =
                "No fue posible establecer conexión con la API.";

            ViewBag.Pacientes =
                new List<PacientePagoWebModel>();

            return View(new List<PagoWebModel>());
        }
    }

    // REGISTRAR SOLICITUD DE PAGO
    [HttpPost]
    public async Task<IActionResult> Registrar(
        int idPaciente,
        decimal monto,
        string metodoPago)
    {
        if (!Admin)
            return StatusCode(403);

        if (!ModelState.IsValid ||
            idPaciente <= 0 ||
            monto <= 0 ||
            monto > 9999999999.99m ||
            decimal.Round(monto, 2) != monto)
        {
            TempData["Error"] =
                "Seleccione un paciente e ingrese un monto válido.";

            return RedirectToAction(nameof(Index));
        }

        if (metodoPago != "SINPE" &&
            metodoPago != "Tarjeta")
        {
            TempData["Error"] =
                "Método de pago no permitido.";

            return RedirectToAction(nameof(Index));
        }

        using var client = Client();

        var solicitud = new
        {
            idPaciente,
            monto,
            metodoPago
        };

        try
        {
            using var respuesta =
                await client.PostAsJsonAsync(
                    Base + "/registrar",
                    solicitud);

            if (respuesta.IsSuccessStatusCode)
            {
                var resultado = await respuesta.Content
                    .ReadFromJsonAsync<ResultadoPagoWebModel>();

                TempData["Mensaje"] =
                    "Solicitud de demostración registrada correctamente. " +
                    "No se realizó ningún cobro real.";

                TempData["Referencia"] =
                    resultado?.Referencia ?? "";
            }
            else
            {
                TempData["Error"] =
                    $"No se pudo registrar la solicitud. " +
                    $"Código HTTP: {(int)respuesta.StatusCode}.";
            }
        }
        catch (HttpRequestException)
        {
            TempData["Error"] =
                "No se pudo confirmar el resultado. " +
                "Revise el historial antes de intentar nuevamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    // CONSULTAR DETALLE DE UN PAGO
    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        if (!Admin)
            return StatusCode(403);

        using var client = Client();

        try
        {
            using var respuesta =
                await client.GetAsync(Base + $"/{id}");

            if (!respuesta.IsSuccessStatusCode)
                return StatusCode((int)respuesta.StatusCode);

            var pago = await respuesta.Content
                .ReadFromJsonAsync<PagoWebModel>();

            if (pago == null)
                return NotFound();

            return Json(pago);
        }
        catch (HttpRequestException)
        {
            return StatusCode(503);
        }
    }

    // ANULAR SOLICITUD DE PAGO
    [HttpPost]
    public async Task<IActionResult> Anular(int id)
    {
        if (!Admin)
            return StatusCode(403);

        using var client = Client();

        try
        {
            using var respuesta =
                await client.PutAsync(
                    Base + $"/{id}/anular",
                    null);

            if (respuesta.IsSuccessStatusCode)
            {
                TempData["Mensaje"] =
                    "Solicitud anulada correctamente.";
            }
            else
            {
                TempData["Error"] =
                    $"No se pudo anular la solicitud. " +
                    $"Código HTTP: {(int)respuesta.StatusCode}.";
            }
        }
        catch (HttpRequestException)
        {
            TempData["Error"] =
                "No se pudo confirmar la anulación. " +
                "Revise el historial de pagos.";
        }

        return RedirectToAction(nameof(Index));
    }
}

// MODELO PARA CONSULTAR PAGOS
public class PagoWebModel
{
    public int IdPago { get; set; }
    public int IdPaciente { get; set; }
    public string Paciente { get; set; } = "";
    public int IdUsuario { get; set; }
    public string Usuario { get; set; } = "";
    public decimal Monto { get; set; }
    public string MetodoPago { get; set; } = "";
    public string EstadoPago { get; set; } = "";
    public string? Referencia { get; set; }
    public DateTime? FechaPago { get; set; }
    public DateTime FechaRegistro { get; set; }
}

// MODELO PARA SELECCIONAR PACIENTES
public class PacientePagoWebModel
{
    public int IdPaciente { get; set; }
    public string Nombre { get; set; } = "";
    public string Identificacion { get; set; } = "";
}

// MODELO PARA LA RESPUESTA DEL REGISTRO
public class ResultadoPagoWebModel
{
    public int IdPago { get; set; }
    public string Referencia { get; set; } = "";
    public string Estado { get; set; } = "";
    public string Modo { get; set; } = "";
    public string Mensaje { get; set; } = "";
}
