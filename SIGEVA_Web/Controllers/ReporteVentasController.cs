using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SIGEVA_Web.Controllers;
public class ReporteVentasController(IHttpClientFactory factory, IConfiguration config) : Controller
{
    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Index(DateTime? fechaInicio = null, DateTime? fechaFin = null)
    {
        var token = HttpContext.Session.GetString("Token");
        if (string.IsNullOrWhiteSpace(token)) return RedirectToAction("Index", "Login");
        if (HttpContext.Session.GetInt32("IdRol") != 1) return StatusCode(403);
        if (fechaInicio.HasValue && fechaFin.HasValue && fechaInicio.Value.Date > fechaFin.Value.Date)
            return BadRequest("La fecha inicial no puede superar la fecha final.");

        ViewBag.FechaInicio = fechaInicio?.ToString("yyyy-MM-dd") ?? "";
        ViewBag.FechaFin = fechaFin?.ToString("yyyy-MM-dd") ?? "";
        var url = (config["Valores:UrlApi"] ?? "https://localhost:7273/api/").TrimEnd('/') + "/ReporteVentas/Consultar";
        var filtros = new List<string>();
        if (fechaInicio.HasValue) filtros.Add("fechaInicio=" + Uri.EscapeDataString(fechaInicio.Value.ToString("yyyy-MM-dd")));
        if (fechaFin.HasValue) filtros.Add("fechaFin=" + Uri.EscapeDataString(fechaFin.Value.ToString("yyyy-MM-dd")));
        if (filtros.Count > 0) url += "?" + string.Join("&", filtros);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try
        {
            using var response = await client.GetAsync(url);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Index", "Login");
            }
            if (response.StatusCode == HttpStatusCode.Forbidden) return StatusCode(403);
            if (!response.IsSuccessStatusCode) return StatusCode(502, "No se pudo consultar el reporte de ventas.");
            return View(await response.Content.ReadFromJsonAsync<ReporteVentasModel>() ?? new ReporteVentasModel());
        }
        catch (HttpRequestException) { return StatusCode(502, "No fue posible conectar con la API."); }
        catch (TaskCanceledException) { return StatusCode(504, "La API tardó demasiado en responder."); }
    }
}
