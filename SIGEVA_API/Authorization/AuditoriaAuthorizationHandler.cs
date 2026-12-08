
using Microsoft.AspNetCore.Authorization;
using SIGEVA_API.Interfaces;

namespace SIGEVA_API.Authorization
{
    public class AuditoriaAuthorizationHandler
        : AuthorizationHandler<AuditoriaRequirement>
    {
        private readonly IAuditoriaData _auditoriaData;

        public AuditoriaAuthorizationHandler(
            IAuditoriaData auditoriaData)
        {
            _auditoriaData = auditoriaData;
        }

        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            AuditoriaRequirement requirement)
        {
            if (context.User.Identity?.IsAuthenticated != true)
                return Task.CompletedTask;

            var identificador =
                context.User.FindFirst("IdUsuario")?.Value;

            var rol = context.User.FindFirst("IdRol")?.Value;

            if (!int.TryParse(identificador, out int idUsuario))
                return Task.CompletedTask;

            if (idUsuario != 1 || rol != "1")
                return Task.CompletedTask;

            if (_auditoriaData.TieneAccesoAuditoria(idUsuario))
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }

    public class AuditoriaRequirement : IAuthorizationRequirement
    {
    }
}
