
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;

namespace SIGEVA_Web.Controllers;

public class PromocionController : Controller
{
    private readonly IHttpClientFactory _http;
    private readonly IConfiguration _config;

    public PromocionController(
        IHttpClientFactory http,
        IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    private string BaseUrl =>
        _config["Valores:UrlApi"] + "Promocion/";

    // ==========================================
    // VALIDAR ADMINISTRADOR
    // ==========================================

    private IActionResult? ValidarAdmin()
    {
        if (string.IsNullOrWhiteSpace(
            HttpContext.Session.GetString("Token")))
        {
            return RedirectToAction("Index", "Login");
        }

        return HttpContext.Session.GetInt32("IdRol") == 1
            ? null
            : StatusCode(403, "Permisos insuficientes.");
    }

    // ==========================================
    // CLIENTE HTTP CON JWT
    // ==========================================

    private HttpClient Cliente()
    {
        var cliente = _http.CreateClient();

        var token = HttpContext.Session.GetString("Token");

        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return cliente;
    }

    // ==========================================
    // LISTAR PROMOCIONES
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var acceso = ValidarAdmin();
        if (acceso != null)
            return acceso;

        using var cliente = Cliente();

        var respuesta = await cliente.GetAsync(
            BaseUrl + "Listar");

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return RedirectToAction("Index", "Login");

        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            return StatusCode(403, "Permisos insuficientes.");

        if (!respuesta.IsSuccessStatusCode)
        {
            return StatusCode(
                (int)respuesta.StatusCode,
                "No se pudo consultar promociones.");
        }

        var promociones = await respuesta.Content
            .ReadFromJsonAsync<List<PromocionListadoModel>>()
            ?? new List<PromocionListadoModel>();

        return View(promociones);
    }

    // ==========================================
    // CREAR PROMOCIÓN - GET
    // ==========================================

    [HttpGet]
    public IActionResult Crear()
    {
        var acceso = ValidarAdmin();
        if (acceso != null)
            return acceso;

        return View(new PromocionCrearModel
        {
            FechaInicio = DateTime.Now,
            FechaFin = DateTime.Now.AddDays(7)
        });
    }

    // ==========================================
    // CREAR PROMOCIÓN - POST
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(
        PromocionCrearModel model)
    {
        var acceso = ValidarAdmin();
        if (acceso != null)
            return acceso;

        if (model.FechaFin <= model.FechaInicio ||
            model.FechaFin <= DateTime.Now)
        {
            ModelState.AddModelError(
                nameof(model.FechaFin),
                "La fecha final debe ser posterior al inicio y al momento actual.");
        }

        if (!ModelState.IsValid)
            return View(model);

        using var cliente = Cliente();

        var respuesta = await cliente.PostAsJsonAsync(
            BaseUrl + "Crear",
            model);

        if (respuesta.IsSuccessStatusCode)
        {
            TempData["Mensaje"] =
                "Promoción creada correctamente.";

            return RedirectToAction(nameof(Index));
        }

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return RedirectToAction("Index", "Login");

        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            return StatusCode(403, "Permisos insuficientes.");

        var detalle = await respuesta.Content.ReadAsStringAsync();

        ModelState.AddModelError(
            "",
            $"Error HTTP {(int)respuesta.StatusCode} " +
            $"({respuesta.ReasonPhrase}). " +
            (string.IsNullOrWhiteSpace(detalle)
                ? "La API no devolvió detalles."
                : detalle));

        return View(model);
    }

    // ==========================================
    // EDITAR PROMOCIÓN - GET
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var acceso = ValidarAdmin();
        if (acceso != null)
            return acceso;

        if (id <= 0)
            return BadRequest("Promoción inválida.");

        using var cliente = Cliente();

        var respuesta = await cliente.GetAsync(
            BaseUrl + "Listar");

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return RedirectToAction("Index", "Login");

        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            return StatusCode(403, "Permisos insuficientes.");

        if (!respuesta.IsSuccessStatusCode)
        {
            return StatusCode(
                (int)respuesta.StatusCode,
                "No se pudo consultar la promoción.");
        }

        var promociones = await respuesta.Content
            .ReadFromJsonAsync<List<PromocionListadoModel>>()
            ?? new List<PromocionListadoModel>();

        var promocion = promociones
            .FirstOrDefault(p => p.IdPromocion == id);

        if (promocion == null)
            return NotFound("Promoción no encontrada.");

        if (!promocion.Estado)
        {
            return BadRequest(
                "No se puede editar una promoción inactiva.");
        }

        return View(new PromocionEditarModel
        {
            IdPromocion = promocion.IdPromocion,
            Nombre = promocion.Nombre,
            Descripcion = promocion.Descripcion,
            TipoDescuento = promocion.TipoDescuento,
            ValorDescuento = promocion.ValorDescuento,
            FechaInicio = promocion.FechaInicio,
            FechaFin = promocion.FechaFin
        });
    }

    // ==========================================
    // EDITAR PROMOCIÓN - POST
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        PromocionEditarModel model)
    {
        var acceso = ValidarAdmin();
        if (acceso != null)
            return acceso;

        if (model.IdPromocion <= 0)
        {
            ModelState.AddModelError(
                "",
                "Promoción inválida.");
        }

        if (string.IsNullOrWhiteSpace(model.Nombre))
        {
            ModelState.AddModelError(
                nameof(model.Nombre),
                "El nombre es obligatorio.");
        }

        if (model.TipoDescuento != "Porcentaje" &&
            model.TipoDescuento != "Monto")
        {
            ModelState.AddModelError(
                nameof(model.TipoDescuento),
                "Seleccione un tipo de descuento válido.");
        }

        if (model.ValorDescuento <= 0 ||
            (model.TipoDescuento == "Porcentaje" &&
             model.ValorDescuento > 100))
        {
            ModelState.AddModelError(
                nameof(model.ValorDescuento),
                "El valor del descuento es inválido.");
        }

        if (model.FechaFin <= model.FechaInicio)
        {
            ModelState.AddModelError(
                nameof(model.FechaFin),
                "La fecha final debe ser posterior al inicio.");
        }

        if (!ModelState.IsValid)
            return View(model);

        using var cliente = Cliente();

        var respuesta = await cliente.PutAsJsonAsync(
            BaseUrl + "Actualizar/" + model.IdPromocion,
            model);

        if (respuesta.IsSuccessStatusCode)
        {
            TempData["Mensaje"] =
                "Promoción actualizada correctamente.";

            return RedirectToAction(nameof(Index));
        }

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return RedirectToAction("Index", "Login");

        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            return StatusCode(403, "Permisos insuficientes.");

        var detalle = await respuesta.Content.ReadAsStringAsync();

        ModelState.AddModelError(
            "",
            $"Error HTTP {(int)respuesta.StatusCode} " +
            $"({respuesta.ReasonPhrase}). " +
            (string.IsNullOrWhiteSpace(detalle)
                ? "La API no devolvió detalles."
                : detalle));

        return View(model);
    }

    // ==========================================
    // DESACTIVAR PROMOCIÓN - POST
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Desactivar(int id)
    {
        var acceso = ValidarAdmin();
        if (acceso != null)
            return acceso;

        if (id <= 0)
            return BadRequest("Promoción inválida.");

        using var cliente = Cliente();

        var respuesta = await cliente.PostAsync(
            BaseUrl + "Desactivar/" + id,
            null);

        if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
            return RedirectToAction("Index", "Login");

        if (respuesta.StatusCode == HttpStatusCode.Forbidden)
            return StatusCode(403, "Permisos insuficientes.");

        var detalle = await respuesta.Content.ReadAsStringAsync();

        TempData["Mensaje"] = respuesta.IsSuccessStatusCode
            ? "Promoción desactivada correctamente."
            : $"No se pudo desactivar. HTTP {(int)respuesta.StatusCode} " +
              $"({respuesta.ReasonPhrase}). " +
              (string.IsNullOrWhiteSpace(detalle)
                  ? "La API no devolvió detalles."
                  : detalle);

        return RedirectToAction(nameof(Index));
    }

    // ==========================================
    // REACTIVAR PROMOCIÓN - POST
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivar(int id)
    {
        var acceso = ValidarAdmin();

        if (acceso != null)
            return acceso;

        if (id <= 0)
        {
            TempData["Error"] = "Promoción inválida.";
            return RedirectToAction(nameof(Index));
        }

        using var cliente = Cliente();

        try
        {
            using var respuesta = await cliente.PostAsync(
                BaseUrl + "Reactivar/" + id,
                null);

            if (respuesta.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            if (respuesta.StatusCode == HttpStatusCode.Forbidden)
                return StatusCode(403, "Permisos insuficientes.");

            if (respuesta.IsSuccessStatusCode)
            {
                TempData["Mensaje"] =
                    "Promoción reactivada correctamente.";
            }
            else
            {
                TempData["Error"] = respuesta.StatusCode switch
                {
                    HttpStatusCode.NotFound =>
                        "La promoción no existe.",

                    HttpStatusCode.Conflict =>
                        "La promoción ya está activa.",

                    HttpStatusCode.BadRequest =>
                        "No se pudo reactivar. Verifique que la promoción no esté vencida.",

                    _ => "No fue posible reactivar la promoción."
                };
            }
        }
        catch (HttpRequestException)
        {
            TempData["Error"] =
                "No fue posible conectar con la API.";
        }

        return RedirectToAction(nameof(Index));
    }
}

// ==========================================
// MODELO DE LISTADO
// ==========================================

public class PromocionListadoModel
{
    public int IdPromocion { get; set; }

    public string Nombre { get; set; } = "";

    public string? Descripcion { get; set; }

    public string TipoDescuento { get; set; } = "";

    public decimal ValorDescuento { get; set; }

    public DateTime FechaInicio { get; set; }

    public DateTime FechaFin { get; set; }

    public bool Estado { get; set; }

    public decimal PorcentajeDescuento =>
        TipoDescuento == "Porcentaje"
            ? ValorDescuento
            : 0;

    public bool Habilitada => Estado;

    public string EstadoVigencia
    {
        get
        {
            if (!Estado)
                return "Inactiva";

            if (DateTime.Now < FechaInicio)
                return "Pendiente";

            if (DateTime.Now > FechaFin)
                return "Vencida";

            return "Vigente";
        }
    }
}

// ==========================================
// MODELO PARA EDITAR
// ==========================================

public class PromocionEditarModel
{
    public int IdPromocion { get; set; }

    public string Nombre { get; set; } = "";

    public string? Descripcion { get; set; }

    public string TipoDescuento { get; set; } = "Porcentaje";

    public decimal ValorDescuento { get; set; }

    public DateTime FechaInicio { get; set; }

    public DateTime FechaFin { get; set; }
}
