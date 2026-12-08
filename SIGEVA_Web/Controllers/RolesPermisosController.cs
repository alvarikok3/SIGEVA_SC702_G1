using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SIGEVA_Web.Controllers;

public class RolesPermisosController(IHttpClientFactory factory, IConfiguration config) : Controller
{
    private HttpClient? Cliente()
    {
        var token = HttpContext.Session.GetString("Token");
        if (string.IsNullOrWhiteSpace(token) || HttpContext.Session.GetInt32("IdRol") != 1) return null;
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
    private IActionResult SinAcceso() => string.IsNullOrWhiteSpace(HttpContext.Session.GetString("Token"))
        ? RedirectToAction("Index", "Login")
        : StatusCode(403, "No tiene permisos para administrar roles.");
    private string RutaApi(string ruta) => (config["Valores:UrlApi"] ?? "").TrimEnd('/') + "/RolesPermisos/" + ruta;
    public async Task<IActionResult> Index()
    {
        using var client = Cliente();
        if (client == null) return SinAcceso();
        var response = await client.GetAsync(RutaApi("roles"));
        if (!response.IsSuccessStatusCode) return StatusCode((int)response.StatusCode, "No fue posible consultar los roles.");
        var roles = await response.Content.ReadFromJsonAsync<List<RolVista>>() ?? new();
        return View(roles);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(int? idRol, string nombreRol, bool estado = false)
    {
        using var client = Cliente();
        if (client == null) return SinAcceso();
        var response = await client.PostAsJsonAsync(RutaApi("roles"), new { idRol, nombreRol, estado });
        TempData["Mensaje"] = response.IsSuccessStatusCode ? "Rol guardado." : "No fue posible guardar el rol: " + await response.Content.ReadAsStringAsync();
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int idRol)
    {
        using var client = Cliente();
        if (client == null) return SinAcceso();
        var response = await client.DeleteAsync(RutaApi($"roles/{idRol}"));
        TempData["Mensaje"] = response.IsSuccessStatusCode ? "Rol eliminado." : "No se pudo eliminar: " + await response.Content.ReadAsStringAsync();
        return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    public async Task<IActionResult> Permisos(int idRol)
    {
        using var client = Cliente();
        if (client == null) return SinAcceso();
        var rolesResponse = await client.GetAsync(RutaApi("roles"));
        if (!rolesResponse.IsSuccessStatusCode) return StatusCode((int)rolesResponse.StatusCode);
        var roles = await rolesResponse.Content.ReadFromJsonAsync<List<RolVista>>() ?? new();
        var rol = roles.FirstOrDefault(r => r.IdRol == idRol);
        if (rol == null) return NotFound();
        var permisosResponse = await client.GetAsync(RutaApi("permisos"));
        var asignadosResponse = await client.GetAsync(RutaApi($"roles/{idRol}/permisos"));
        if (!permisosResponse.IsSuccessStatusCode || !asignadosResponse.IsSuccessStatusCode)
            return StatusCode(502, "No se pudieron consultar los permisos.");
        var permisos = await permisosResponse.Content.ReadFromJsonAsync<List<PermisoVista>>() ?? new();
        var asignados = await asignadosResponse.Content.ReadFromJsonAsync<List<PermisoVista>>() ?? new();
        return View(new PermisosRolVista(rol, permisos, asignados.Select(p => p.IdPermiso).ToHashSet()));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarPermiso(int idRol, int idPermiso, bool asignar)
    {
        using var client = Cliente();
        if (client == null) return SinAcceso();
        using var response = asignar
            ? await client.PostAsJsonAsync(RutaApi("permisos/asignar"), new { idRol, idPermiso })
            : await client.DeleteAsync(RutaApi($"permisos/revocar/{idRol}/{idPermiso}"));
        TempData["Mensaje"] = response.IsSuccessStatusCode
            ? "Permiso actualizado correctamente."
            : "No se pudo actualizar el permiso.";
        return RedirectToAction(nameof(Permisos), new { idRol });
    }

    public record RolVista(int IdRol, string NombreRol, bool Estado);
    public record PermisoVista(int IdPermiso, string NombrePermiso, string? Descripcion, bool Estado);
    public record PermisosRolVista(RolVista Rol, List<PermisoVista> Permisos, HashSet<int> Asignados);
}
