using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;
using System.Net;
using System.Net.Http.Json;

namespace SIGEVA_Web.Controllers
{
    public class LoginController : Controller
    {
        private readonly IHttpClientFactory _httpClient;
        private readonly IConfiguration _configuration;

        public LoginController(IHttpClientFactory httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        private string UrlApi => (_configuration["Valores:UrlApi"]
            ?? "https://localhost:7273/api/").TrimEnd('/') + "/Usuario/";

        [HttpGet]
        public IActionResult Index() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LoginModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Mensaje = "Revise el correo y la contraseña.";
                return View(model);
            }

            try
            {
                using var client = _httpClient.CreateClient();
                using var response = await client.PostAsJsonAsync(UrlApi + "Login", model);
                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.Mensaje = response.StatusCode == HttpStatusCode.Unauthorized
                        ? "Acceso rechazado. Verifique sus credenciales o espere si la cuenta está bloqueada."
                        : $"No se pudo iniciar sesión (HTTP {(int)response.StatusCode}).";
                    return View(model);
                }

                var datos = await response.Content.ReadFromJsonAsync<LoginRespuestaModel>();
                if (datos?.RequiereDobleFactor == true)
                {
                    if (string.IsNullOrWhiteSpace(datos.Ticket))
                    {
                        ViewBag.Mensaje = "La API no proporcionó un ticket de verificación.";
                        return View(model);
                    }

                    // No se crea sesión autenticada hasta validar el segundo factor.
                    HttpContext.Session.Clear();
                    HttpContext.Session.SetString("2FA_Ticket", datos.Ticket);
                    return RedirectToAction(nameof(VerificarCodigo2FA));
                }

                if (datos == null || string.IsNullOrWhiteSpace(datos.Token))
                {
                    ViewBag.Mensaje = "La API no devolvió un token válido.";
                    return View(model);
                }

                GuardarSesion(datos);
                return RedirectToAction("Index", "Home");
            }
            catch (HttpRequestException)
            {
                ViewBag.Mensaje = "No se pudo conectar con la API. Verifique que esté ejecutándose.";
                return View(model);
            }
            catch (TaskCanceledException)
            {
                ViewBag.Mensaje = "La API tardó demasiado en responder.";
                return View(model);
            }
            catch (System.Text.Json.JsonException)
            {
                ViewBag.Mensaje = "La respuesta de autenticación no tiene el formato esperado.";
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult VerificarCodigo2FA()
        {
            if (string.IsNullOrWhiteSpace(HttpContext.Session.GetString("2FA_Ticket")))
                return RedirectToAction(nameof(Index));
            return View(new VerificarCodigo2FAViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerificarCodigo2FA(VerificarCodigo2FAViewModel model)
        {
            var ticket = HttpContext.Session.GetString("2FA_Ticket");
            if (string.IsNullOrWhiteSpace(ticket))
                return RedirectToAction(nameof(Index));
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                using var client = _httpClient.CreateClient();
                using var response = await client.PostAsJsonAsync(
                    UrlApi + "VerificarCodigo2FA", new { Ticket = ticket, Codigo = model.Codigo });

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.Mensaje = "Código incorrecto, vencido o sin intentos disponibles. Si venció, inicie sesión nuevamente.";
                    return View(model);
                }

                var datos = await response.Content.ReadFromJsonAsync<LoginRespuestaModel>();
                if (datos == null || string.IsNullOrWhiteSpace(datos.Token))
                {
                    ViewBag.Mensaje = "No se recibió un token después de verificar el código.";
                    return View(model);
                }

                HttpContext.Session.Remove("2FA_Ticket");
                GuardarSesion(datos);
                return RedirectToAction("Index", "Home");
            }
            catch (HttpRequestException)
            {
                ViewBag.Mensaje = "No fue posible conectar con la API.";
                return View(model);
            }
            catch (TaskCanceledException)
            {
                ViewBag.Mensaje = "La verificación tardó demasiado en responder.";
                return View(model);
            }
            catch (System.Text.Json.JsonException)
            {
                ViewBag.Mensaje = "La API devolvió una respuesta inesperada.";
                return View(model);
            }
        }

        private void GuardarSesion(LoginRespuestaModel datos)
        {
            HttpContext.Session.SetString("Token", datos.Token);
            HttpContext.Session.SetString("Nombre", datos.Nombre ?? "");
            HttpContext.Session.SetString("Correo", datos.Correo ?? "");
            HttpContext.Session.SetInt32("IdUsuario", datos.IdUsuario);
            HttpContext.Session.SetInt32("IdRol", datos.IdRol);
        }

        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction(nameof(Index));
        }
    }
}
