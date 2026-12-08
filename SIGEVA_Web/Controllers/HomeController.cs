
using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;
using System.Diagnostics;

namespace SIGEVA_Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        // Página principal
        public IActionResult Index()
        {
            return View();
        }

        // Página de privacidad
        public IActionResult Privacy()
        {
            return View();
        }

        // HU-CAT-004:
        // Pantalla para usuarios sin permisos de administración.
        [HttpGet]
        public IActionResult AccesoDenegado()
        {
            // Evitar almacenar la página en caché.
            Response.Headers.CacheControl = "no-store";

            // Indicar que el acceso está prohibido.
            Response.StatusCode = StatusCodes.Status403Forbidden;

            return View();
        }

        // Manejo de errores
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}
