
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SIGEVA_API.Models;
using System.Data;

namespace SIGEVA_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ServicioMedicoController : ControllerBase
    {
        private readonly IConfiguration _config;

        public ServicioMedicoController(IConfiguration config)
        {
            _config = config;
        }

        // ==========================================
        // HU-CAT-002
        // Consultar y filtrar servicios médicos
        // ==========================================

        [Authorize]
        [HttpGet("ConsultarCatalogoServicios")]
        public IActionResult ConsultarCatalogoServicios(
            [FromQuery] string? busqueda = null,
            [FromQuery] int? idCategoria = null)
        {
            if (idCategoria.HasValue && idCategoria.Value <= 0)
            {
                return BadRequest(
                    "La categoría seleccionada no es válida.");
            }

            if (busqueda != null && busqueda.Length > 150)
            {
                return BadRequest(
                    "La búsqueda no puede superar los 150 caracteres.");
            }

            var parametros = new DynamicParameters();

            parametros.Add(
                "@Busqueda",
                string.IsNullOrWhiteSpace(busqueda)
                    ? null
                    : busqueda.Trim(),
                DbType.String,
                size: 150);

            parametros.Add(
                "@IdCategoria",
                idCategoria,
                DbType.Int32);

            try
            {
                using var db = new SqlConnection(
                    _config["ConnectionStrings:DefaultConnection"]);

                var servicios = db.Query<ServicioMedicoModel>(
                    "dbo.ConsultarCatalogoServicios",
                    parametros,
                    commandType: CommandType.StoredProcedure
                ).ToList();

                return Ok(servicios);
            }
            catch (SqlException)
            {
                return StatusCode(
                    500,
                    "No fue posible consultar el catálogo de servicios médicos.");
            }
        }

        // ==========================================
        // HU-CAT-002
        // Consultar categorías activas
        // ==========================================

        [Authorize]
        [HttpGet("ConsultarCategoriasServicios")]
        public IActionResult ConsultarCategoriasServicios()
        {
            try
            {
                using var db = new SqlConnection(
                    _config["ConnectionStrings:DefaultConnection"]);

                var categorias = db.Query(
                    @"SELECT DISTINCT
                          C.IdCategoria,
                          C.Nombre
                      FROM dbo.Categorias AS C
                      INNER JOIN dbo.ServiciosMedicos AS S
                          ON S.IdCategoria = C.IdCategoria
                      WHERE C.Estado = 1
                        AND S.Estado = 1
                      ORDER BY C.Nombre"
                ).ToList();

                return Ok(categorias);
            }
            catch (SqlException)
            {
                return StatusCode(
                    500,
                    "No fue posible consultar las categorías de servicios.");
            }
        }

        // ==========================================
        // HU-CAT-004
        // Consultar servicios para administración
        // ==========================================

        [Authorize(Policy = "SoloAdministrador")]
        [HttpGet("ConsultarServiciosAdministracion")]
        public IActionResult ConsultarServiciosAdministracion()
        {
            try
            {
                using var db = new SqlConnection(
                    _config["ConnectionStrings:DefaultConnection"]);

                var servicios = db.Query<ServicioMedicoModel>(
                    @"SELECT
                          S.IdServicio,
                          S.IdCategoria,
                          S.Nombre,
                          S.Descripcion,
                          S.Estado,
                          S.Orden,
                          C.Nombre AS Categoria
                      FROM dbo.ServiciosMedicos AS S
                      INNER JOIN dbo.Categorias AS C
                          ON S.IdCategoria = C.IdCategoria
                      ORDER BY
                          S.Orden ASC,
                          S.IdServicio ASC"
                ).ToList();

                return Ok(servicios);
            }
            catch (SqlException)
            {
                return StatusCode(
                    500,
                    "No fue posible consultar los servicios para administración.");
            }
        }

        // ==========================================
        // HU-CAT-004
        // Actualizar estado y orden de un servicio
        // ==========================================

        [Authorize(Policy = "SoloAdministrador")]
        [HttpPut("ActualizarEstadoOrdenServicio")]
        public IActionResult ActualizarEstadoOrdenServicio(
            [FromBody] ActualizarEstadoOrdenServicioModel modelo)
        {
            if (modelo == null)
            {
                return BadRequest(new
                {
                    Resultado = 0,
                    Mensaje = "Debe ingresar los datos del servicio."
                });
            }

            if (modelo.IdServicio <= 0)
            {
                return BadRequest(new
                {
                    Resultado = 0,
                    Mensaje = "Debe seleccionar un servicio válido."
                });
            }

            if (!modelo.Estado.HasValue)
            {
                return BadRequest(new
                {
                    Resultado = 0,
                    Mensaje = "Debe seleccionar un estado válido."
                });
            }

            if (!modelo.Orden.HasValue || modelo.Orden.Value <= 0)
            {
                return BadRequest(new
                {
                    Resultado = 0,
                    Mensaje = "El orden debe ser mayor que cero."
                });
            }

            var parametros = new DynamicParameters();

            parametros.Add(
                "@IdServicio",
                modelo.IdServicio,
                DbType.Int32);

            parametros.Add(
                "@Estado",
                modelo.Estado.Value,
                DbType.Boolean);

            parametros.Add(
                "@Orden",
                modelo.Orden.Value,
                DbType.Int32);

            try
            {
                using var db = new SqlConnection(
                    _config["ConnectionStrings:DefaultConnection"]);

                var resultado = db.QueryFirstOrDefault<ResultadoServicioModel>(
                    "dbo.ActualizarEstadoOrdenServicio",
                    parametros,
                    commandType: CommandType.StoredProcedure);

                if (resultado == null)
                {
                    return StatusCode(500, new
                    {
                        Resultado = 0,
                        Mensaje = "No se recibió respuesta de la base de datos."
                    });
                }

                if (resultado.Resultado == 0)
                {
                    return BadRequest(resultado);
                }

                return Ok(resultado);
            }
            catch (SqlException)
            {
                return StatusCode(500, new
                {
                    Resultado = 0,
                    Mensaje = "No fue posible actualizar el servicio médico."
                });
            }
        }

        // ==========================================
        // Modelo de respuesta del procedimiento SQL
        // ==========================================

        public class ResultadoServicioModel
        {
            public int Resultado { get; set; }

            public string Mensaje { get; set; } = string.Empty;
        }
    }
}
