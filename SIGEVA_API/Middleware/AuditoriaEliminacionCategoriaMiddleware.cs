
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Security.Claims;

namespace SIGEVA_API.Middleware
{
    // HU-CATE-004 - CA-03:
    // Registra intentos rechazados de eliminar categorías.
    public class AuditoriaEliminacionCategoriaMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IConfiguration _config;
        private readonly ILogger<AuditoriaEliminacionCategoriaMiddleware> _logger;

        public AuditoriaEliminacionCategoriaMiddleware(
            RequestDelegate next,
            IConfiguration config,
            ILogger<AuditoriaEliminacionCategoriaMiddleware> logger)
        {
            _next = next;
            _config = config;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var esEliminacionCategoria =
                HttpMethods.IsDelete(context.Request.Method) &&
                context.Request.Path.Value?.StartsWith(
                    "/api/Categoria/EliminarCategoria/",
                    StringComparison.OrdinalIgnoreCase) == true;

            await _next(context);

            if (!esEliminacionCategoria)
                return;

            if (context.Response.StatusCode != 401 &&
                context.Response.StatusCode != 403)
                return;

            var idUsuarioTexto =
                context.User.FindFirst("IdUsuario")?.Value;

            int? idUsuario = null;

            if (int.TryParse(idUsuarioTexto, out int id))
            {
                idUsuario = id;
            }

            // Obtener el identificador solicitado.
            var ruta = context.Request.Path.Value ?? "";
            var idCategoria = ruta.Split(
                '/',
                StringSplitOptions.RemoveEmptyEntries)
                .LastOrDefault() ?? "Desconocido";

            var estado = context.Response.StatusCode;

            var descripcion =
                $"Intento rechazado de eliminar la categoría " +
                $"{idCategoria}. Código HTTP: {estado}.";

            try
            {
                using var conexion = new SqlConnection(
                    _config.GetConnectionString(
                        "DefaultConnection"));

                await conexion.ExecuteAsync(
                    "dbo.RegistrarAuditoria",
                    new
                    {
                        IdUsuario = idUsuario,
                        Modulo = "Categorías",
                        Accion = "Eliminación denegada",
                        Descripcion = descripcion,
                        RegistroAfectado = idCategoria
                    },
                    commandType: CommandType.StoredProcedure);
            }
            catch (Exception ex)
            {
                // No alterar el rechazo original si falla
                // el registro de auditoría.
                _logger.LogError(
                    ex,
                    "No se pudo auditar el intento rechazado " +
                    "de eliminar la categoría {IdCategoria}.",
                    idCategoria);
            }
        }
    }
}
