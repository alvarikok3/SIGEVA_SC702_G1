
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIGEVA_API.Interfaces;

namespace SIGEVA_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "SoloAuditorPrincipal")]
    public class AuditoriaController : ControllerBase
    {
        private readonly IAuditoriaData _auditoriaData;

        public AuditoriaController(IAuditoriaData auditoriaData)
        {
            _auditoriaData = auditoriaData;
        }

        // GET: api/Auditoria/Consultar
        [HttpGet("Consultar")]
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Consultar(
            [FromQuery] string? modulo = null,
            [FromQuery] DateTime? fechaInicio = null,
            [FromQuery] DateTime? fechaFin = null)
        {
            // El identificador se obtiene del JWT autenticado.
            // Nunca se acepta desde los parámetros del navegador.
            var identificador =
                User.FindFirst("IdUsuario")?.Value;

            if (!int.TryParse(
                    identificador,
                    out int idUsuario))
            {
                return Unauthorized(new
                {
                    mensaje = "Debe iniciar sesión nuevamente."
                });
            }

            if (fechaInicio.HasValue &&
                fechaFin.HasValue &&
                fechaInicio.Value.Date > fechaFin.Value.Date)
            {
                return BadRequest(new
                {
                    mensaje =
                        "La fecha inicial no puede ser posterior a la fecha final."
                });
            }

            if (!string.IsNullOrWhiteSpace(modulo) &&
                modulo.Length > 100)
            {
                return BadRequest(new
                {
                    mensaje = "El filtro de módulo no es válido."
                });
            }

            var registros = _auditoriaData.ConsultarAuditoria(
                idUsuario,
                string.IsNullOrWhiteSpace(modulo)
                    ? null
                    : modulo.Trim(),
                fechaInicio,
                fechaFin
            );

            return Ok(new
            {
                total = registros.Count(),
                registros
            });
        }
    }
}
