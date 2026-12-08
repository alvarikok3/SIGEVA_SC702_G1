
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SIGEVA_Web.Filters
{
    public class AccesoFilter : IActionFilter
    {
        public void OnActionExecuting(ActionExecutingContext context)
        {
            var controller = context.RouteData.Values["controller"]
                ?.ToString() ?? "";

            var action = context.RouteData.Values["action"]
                ?.ToString() ?? "";

            // Controladores protegidos actualmente.
            var esHome = controller.Equals(
                "Home", StringComparison.OrdinalIgnoreCase);

            var esUsuario = controller.Equals(
                "Usuario", StringComparison.OrdinalIgnoreCase);

            var esRoles = controller.Equals(
                "RolesPermisos", StringComparison.OrdinalIgnoreCase);

            // Nuevo módulo: Auditoría del sistema.
            var esHorarios = controller.Equals("HorarioAtencion", StringComparison.OrdinalIgnoreCase);

            var esCategorias = controller.Equals("Categorias", StringComparison.OrdinalIgnoreCase);

            var esReporteVentas = controller.Equals("ReporteVentas", StringComparison.OrdinalIgnoreCase);

            var esTratamiento = controller.Equals("Tratamiento", StringComparison.OrdinalIgnoreCase);
            var esPromocion = controller.Equals("Promocion", StringComparison.OrdinalIgnoreCase);

            var esInventario = controller.Equals("Inventario", StringComparison.OrdinalIgnoreCase);
            var esConfiguracionGeneral = controller.Equals("ConfiguracionGeneral", StringComparison.OrdinalIgnoreCase);
            var esAuditoria = controller.Equals(
                "Auditoria", StringComparison.OrdinalIgnoreCase);

            if (!esHome && !esUsuario && !esRoles && !esAuditoria && !esCategorias && !esHorarios && !esReporteVentas && !esTratamiento && !esPromocion && !esInventario && !esConfiguracionGeneral)
                return;

            // Permitir mostrar la página de error.
            if (esHome && action.Equals(
                "Error", StringComparison.OrdinalIgnoreCase))
                return;

            var session = context.HttpContext.Session;

            // Comprobar que existe una sesión con JWT.
            if (string.IsNullOrWhiteSpace(session.GetString("Token")))
            {
                context.Result =
                    new RedirectToActionResult("Index", "Login", null);
                return;
            }

            // Conservar la seguridad de usuarios y roles.
            if ((esUsuario || esRoles || esCategorias || esHorarios || esReporteVentas || esPromocion || esConfiguracionGeneral) &&
                session.GetInt32("IdRol") != 1)
            {
                context.Result = new ContentResult
                {
                    StatusCode = StatusCodes.Status403Forbidden,
                    ContentType = "text/plain; charset=utf-8",
                    Content = "No tiene permiso para administrar usuarios."
                };

                return;
            }

            if (esInventario && session.GetInt32("IdRol") != 1 && session.GetInt32("IdRol") != 3)
            {
                context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
                return;
            }

            if (esTratamiento && session.GetInt32("IdRol") != 1 && session.GetInt32("IdRol") != 3)
            {
                context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
                return;
            }

            // Protección preliminar de la auditoría.
            // La API verificará nuevamente el permiso vigente en SQL.
            if (esAuditoria &&
                (session.GetInt32("IdUsuario") != 1 ||
                 session.GetInt32("IdRol") != 1))
            {
                context.Result = new ContentResult
                {
                    StatusCode = StatusCodes.Status403Forbidden,
                    ContentType = "text/plain; charset=utf-8",
                    Content = "No tiene autorización para consultar la auditoría del sistema."
                };

                return;
            }
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
        }
    }
}
