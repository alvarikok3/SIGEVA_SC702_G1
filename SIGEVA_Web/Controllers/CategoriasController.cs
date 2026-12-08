
using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SIGEVA_Web.Controllers;

public class CategoriasController(
    IHttpClientFactory factory,
    IConfiguration config) : Controller
{
    private string ApiUrl =>
        (config["Valores:UrlApi"]
        ?? "https://localhost:7273/api/")
        .TrimEnd('/') + "/Categoria/";

    private HttpClient Cliente()
    {
        var cliente = factory.CreateClient();

        var token = HttpContext.Session.GetString("Token");

        if (!string.IsNullOrWhiteSpace(token))
        {
            cliente.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        return cliente;
    }

    private IActionResult? Verificar()
    {
        if (string.IsNullOrWhiteSpace(
            HttpContext.Session.GetString("Token")))
        {
            return RedirectToAction("Index", "Login");
        }

        if (HttpContext.Session.GetInt32("IdRol") != 1)
        {
            return StatusCode(403,
                "No tiene permisos para administrar categorías.");
        }

        return null;
    }

    // ==========================================
    // HU-CATE-002: Consultar y buscar categorías
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> Index(string? busqueda)
    {
        var denegado = Verificar();

        if (denegado != null)
            return denegado;

        if (busqueda?.Length > 100)
            return BadRequest("Búsqueda demasiado larga.");

        using var cliente = Cliente();

        var url = ApiUrl + "ConsultarCategorias";

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            url += "?busqueda=" +
                Uri.EscapeDataString(busqueda.Trim());
        }

        try
        {
            using var respuesta = await cliente.GetAsync(url);

            if (respuesta.StatusCode ==
                HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            if (respuesta.StatusCode ==
                HttpStatusCode.Forbidden)
            {
                return StatusCode(403);
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                return StatusCode(502,
                    "No fue posible consultar las categorías.");
            }

            var categorias = await respuesta.Content
                .ReadFromJsonAsync<List<CategoriaModel>>();

            return View(new CategoriaFiltroModel
            {
                Busqueda = busqueda?.Trim() ?? "",
                Categorias = categorias ?? new()
            });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502,
                "No fue posible conectar con la API.");
        }
    }

    // ==========================================
    // HU-CATE-001: Registrar categoría
    // ==========================================

    [HttpGet]
    public IActionResult Registrar()
    {
        var denegado = Verificar();

        return denegado ??
            View(new CategoriaRegistroModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(
        CategoriaRegistroModel model)
    {
        var denegado = Verificar();

        if (denegado != null)
            return denegado;

        if (string.IsNullOrWhiteSpace(model.Nombre))
        {
            ModelState.AddModelError(
                nameof(model.Nombre),
                "El nombre es obligatorio.");
        }

        if (!ModelState.IsValid)
            return View(model);

        using var cliente = Cliente();

        try
        {
            using var respuesta =
                await cliente.PostAsJsonAsync(
                    ApiUrl + "RegistrarCategoria",
                    new
                    {
                        Nombre = model.Nombre.Trim(),
                        Descripcion =
                            model.Descripcion?.Trim()
                    });

            if (respuesta.IsSuccessStatusCode)
            {
                TempData["Mensaje"] =
                    "Categoría registrada correctamente.";

                return RedirectToAction(nameof(Index));
            }

            if (respuesta.StatusCode ==
                HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            if (respuesta.StatusCode ==
                HttpStatusCode.Forbidden)
            {
                return StatusCode(403);
            }

            ModelState.AddModelError(
                respuesta.StatusCode ==
                    HttpStatusCode.Conflict
                    ? nameof(model.Nombre)
                    : "",
                respuesta.StatusCode ==
                    HttpStatusCode.Conflict
                    ? "Ya existe una categoría con ese nombre."
                    : "No fue posible registrar la categoría.");

            return View(model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                "",
                "No fue posible conectar con la API.");

            return View(model);
        }
    }

    // ==========================================
    // HU-CATE-003: Mostrar formulario de edición
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var denegado = Verificar();

        if (denegado != null)
            return denegado;

        if (id <= 0)
            return BadRequest("Identificador inválido.");

        using var cliente = Cliente();

        try
        {
            // Reutilizar el endpoint de consulta existente
            using var respuesta = await cliente.GetAsync(
                ApiUrl + "ConsultarCategorias");

            if (respuesta.StatusCode ==
                HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            if (respuesta.StatusCode ==
                HttpStatusCode.Forbidden)
            {
                return StatusCode(403);
            }

            if (!respuesta.IsSuccessStatusCode)
            {
                return StatusCode(502,
                    "No fue posible consultar las categorías.");
            }

            var categorias = await respuesta.Content
                .ReadFromJsonAsync<List<CategoriaModel>>();

            var categoria = categorias?.FirstOrDefault(
                c => c.IdCategoria == id);

            if (categoria == null)
            {
                return NotFound(
                    "La categoría solicitada no existe.");
            }

            var modelo = new CategoriaEditarModel
            {
                IdCategoria = categoria.IdCategoria,
                Nombre = categoria.Nombre,
                Descripcion = categoria.Descripcion
            };

            return View(modelo);
        }
        catch (HttpRequestException)
        {
            return StatusCode(502,
                "No fue posible conectar con la API.");
        }
    }

    // ==========================================
    // HU-CATE-003: Guardar actualización
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(
        int id,
        CategoriaEditarModel model)
    {
        var denegado = Verificar();

        if (denegado != null)
            return denegado;

        if (id <= 0 || id != model.IdCategoria)
        {
            return BadRequest(
                "El identificador de la categoría no coincide.");
        }

        if (string.IsNullOrWhiteSpace(model.Nombre))
        {
            ModelState.AddModelError(
                nameof(model.Nombre),
                "El nombre es obligatorio.");
        }

        if (!ModelState.IsValid)
            return View(model);

        using var cliente = Cliente();

        try
        {
            using var respuesta = await cliente.PutAsJsonAsync(
                ApiUrl + "ActualizarCategoria/" + id,
                new
                {
                    Nombre = model.Nombre.Trim(),
                    Descripcion = model.Descripcion?.Trim()
                });

            if (respuesta.IsSuccessStatusCode)
            {
                TempData["Mensaje"] =
                    "Categoría actualizada correctamente.";

                return RedirectToAction(nameof(Index));
            }

            if (respuesta.StatusCode ==
                HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            if (respuesta.StatusCode ==
                HttpStatusCode.Forbidden)
            {
                return StatusCode(403,
                    "No tiene permisos para actualizar categorías.");
            }

            if (respuesta.StatusCode ==
                HttpStatusCode.NotFound)
            {
                return NotFound(
                    "La categoría ya no existe.");
            }

            if (respuesta.StatusCode ==
                HttpStatusCode.Conflict)
            {
                ModelState.AddModelError(
                    nameof(model.Nombre),
                    "Ya existe otra categoría con ese nombre.");
            }
            else
            {
                ModelState.AddModelError(
                    "",
                    "No fue posible actualizar la categoría.");
            }

            return View(model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                "",
                "No fue posible conectar con la API.");

            return View(model);
        }
    }

    // ==========================================
    // HU-CATE-004: Eliminar categoría
    // ==========================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Eliminar(int id)
    {
        var denegado = Verificar();

        if (denegado != null)
            return denegado;

        if (id <= 0)
        {
            TempData["Error"] =
                "El identificador de la categoría es inválido.";

            return RedirectToAction(nameof(Index));
        }

        using var cliente = Cliente();

        try
        {
            using var respuesta = await cliente.DeleteAsync(
                ApiUrl + "EliminarCategoria/" + id);

            if (respuesta.IsSuccessStatusCode)
            {
                TempData["Mensaje"] =
                    "Categoría eliminada correctamente.";

                return RedirectToAction(nameof(Index));
            }

            if (respuesta.StatusCode ==
                HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            if (respuesta.StatusCode ==
                HttpStatusCode.Forbidden)
            {
                return StatusCode(403,
                    "No tiene permisos para eliminar categorías.");
            }

            if (respuesta.StatusCode ==
                HttpStatusCode.Conflict)
            {
                TempData["Error"] =
                    "No se puede eliminar esta categoría " +
                    "porque tiene productos o servicios " +
                    "médicos asociados. Primero debe " +
                    "reasignar o eliminar esos registros.";
            }
            else if (respuesta.StatusCode ==
                HttpStatusCode.NotFound)
            {
                TempData["Error"] =
                    "La categoría ya no existe.";
            }
            else
            {
                TempData["Error"] =
                    "No fue posible eliminar la categoría.";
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
