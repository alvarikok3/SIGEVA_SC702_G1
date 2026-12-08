
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SIGEVA_API.Models;
using System.Data;
using System.Text.Json;

namespace SIGEVA_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PromocionController : ControllerBase
{
    private readonly IConfiguration _config;

    public PromocionController(IConfiguration config)
    {
        _config = config;
    }

    private SqlConnection Db()
    {
        return new SqlConnection(
            _config.GetConnectionString("DefaultConnection"));
    }

    private IActionResult? ValidarAdministrador()
    {
        if (!int.TryParse(
            User.FindFirst("IdUsuario")?.Value,
            out int idUsuario) || idUsuario <= 0)
        {
            return Unauthorized("Sesión inválida.");
        }

        if (User.FindFirst("IdRol")?.Value != "1")
        {
            return StatusCode(403, "Permisos insuficientes.");
        }

        return null;
    }

    // ==========================================
    // HU-PRM-001: CREAR PROMOCIÓN
    // ==========================================

    [HttpPost("Crear")]
    public async Task<IActionResult> Crear(
        [FromBody] CrearPromocionRequest model)
    {
        var acceso = ValidarAdministrador();

        if (acceso != null)
            return acceso;

        if (model == null || !ModelState.IsValid)
            return ValidationProblem(ModelState);

        if (model.FechaFin <= model.FechaInicio ||
            model.FechaFin <= DateTime.Now)
        {
            return BadRequest(
                "Las fechas de vigencia son inválidas.");
        }

        if (model.IdProductos == null ||
            model.IdProductos.Count == 0 ||
            model.IdProductos.Any(x => x <= 0))
        {
            return BadRequest(
                "Seleccione productos válidos.");
        }

        int idUsuario = int.Parse(
            User.FindFirst("IdUsuario")!.Value);

        using var cn = Db();

        var parametros = new DynamicParameters();

        parametros.Add("@Nombre", model.Nombre);
        parametros.Add(
            "@PorcentajeDescuento",
            model.PorcentajeDescuento);
        parametros.Add(
            "@FechaInicio",
            model.FechaInicio);
        parametros.Add(
            "@FechaFin",
            model.FechaFin);
        parametros.Add(
            "@IdUsuarioCreador",
            idUsuario);
        parametros.Add(
            "@ProductosJson",
            JsonSerializer.Serialize(model.IdProductos));

        var id = await cn.ExecuteScalarAsync<int>(
            "dbo.CrearPromocionSIGEVA",
            parametros,
            commandType: CommandType.StoredProcedure);

        return id switch
        {
            -1 => BadRequest(
                "Porcentaje o fechas inválidas."),

            -2 => StatusCode(
                403,
                "Administrador no autorizado."),

            -3 => BadRequest(
                "Seleccione al menos un producto existente."),

            > 0 => Ok(new
            {
                IdPromocion = id,
                Mensaje = "Promoción registrada."
            }),

            _ => BadRequest(
                "No se pudo registrar la promoción.")
        };
    }

    // ==========================================
    // CONSULTAR PROMOCIONES
    // ==========================================

    [HttpGet("Listar")]
    public async Task<IActionResult> Listar()
    {
        var acceso = ValidarAdministrador();

        if (acceso != null)
            return acceso;

        using var cn = Db();

        var promociones = await cn.QueryAsync(
            "dbo.ListarPromocionesSIGEVA",
            commandType: CommandType.StoredProcedure);

        return Ok(promociones);
    }

    // ==========================================
    // ACTUALIZAR PROMOCIÓN
    // ==========================================

    [HttpPut("Actualizar/{id:int}")]
    public async Task<IActionResult> Actualizar(
        int id,
        [FromBody] ActualizarPromocionRequest model)
    {
        var acceso = ValidarAdministrador();

        if (acceso != null)
            return acceso;

        if (id <= 0)
        {
            return BadRequest(
                "El identificador de promoción es inválido.");
        }

        if (model == null || !ModelState.IsValid)
            return ValidationProblem(ModelState);

        if (string.IsNullOrWhiteSpace(model.Nombre))
        {
            return BadRequest(
                "El nombre de la promoción es obligatorio.");
        }

        if (model.TipoDescuento != "Porcentaje" &&
            model.TipoDescuento != "Monto")
        {
            return BadRequest(
                "El tipo de descuento no es válido.");
        }

        if (model.ValorDescuento <= 0 ||
            (model.TipoDescuento == "Porcentaje" &&
             model.ValorDescuento > 100))
        {
            return BadRequest(
                "El valor del descuento es inválido.");
        }

        if (model.FechaFin <= model.FechaInicio)
        {
            return BadRequest(
                "La fecha de fin debe ser posterior a la fecha de inicio.");
        }

        using var cn = Db();

        var parametros = new DynamicParameters();

        parametros.Add("@IdPromocion", id);
        parametros.Add("@Nombre", model.Nombre);
        parametros.Add("@Descripcion", model.Descripcion);
        parametros.Add(
            "@TipoDescuento",
            model.TipoDescuento);
        parametros.Add(
            "@ValorDescuento",
            model.ValorDescuento);
        parametros.Add(
            "@FechaInicio",
            model.FechaInicio);
        parametros.Add(
            "@FechaFin",
            model.FechaFin);

        var resultado = await cn.ExecuteScalarAsync<int?>(
            "dbo.ActualizarPromocionSIGEVA",
            parametros,
            commandType: CommandType.StoredProcedure);

        return resultado switch
        {
            1 => Ok(
                "Promoción actualizada correctamente."),

            -1 => NotFound(
                "La promoción no existe o está inactiva."),

            -2 => BadRequest(
                "Los datos de la promoción son inválidos."),

            _ => BadRequest(
                "No se pudo actualizar la promoción.")
        };
    }

    // ==========================================
    // DESACTIVAR PROMOCIÓN
    // ==========================================

    [HttpPost("Desactivar/{id:int}")]
    public async Task<IActionResult> Desactivar(int id)
    {
        var acceso = ValidarAdministrador();

        if (acceso != null)
            return acceso;

        if (id <= 0)
        {
            return BadRequest(
                "El identificador de promoción es inválido.");
        }

        using var cn = Db();

        var resultado = await cn.ExecuteScalarAsync<int?>(
            "dbo.DesactivarPromocionSIGEVA",
            new
            {
                IdPromocion = id
            },
            commandType: CommandType.StoredProcedure);

        return resultado switch
        {
            1 => Ok(
                "Promoción desactivada correctamente."),

            -1 => NotFound(
                "La promoción no existe o ya está inactiva."),

            _ => BadRequest(
                "No se pudo desactivar la promoción.")
        };
    }
    // ==========================================
    // HU-PRM: REACTIVAR PROMOCIÓN
    // ==========================================

    [HttpPost("Reactivar/{id:int}")]
    public async Task<IActionResult> Reactivar(int id)
    {
        var acceso = ValidarAdministrador();

        if (acceso != null)
            return acceso;

        if (id <= 0)
        {
            return BadRequest(
                "El identificador de promoción es inválido.");
        }

        using var cn = Db();

        var parametros = new DynamicParameters();

        parametros.Add(
            "@IdPromocion",
            id,
            DbType.Int32,
            ParameterDirection.Input);

        parametros.Add(
            "@Resultado",
            dbType: DbType.Int32,
            direction: ParameterDirection.ReturnValue);

        await cn.ExecuteAsync(
            "dbo.ReactivarPromocionSIGEVA",
            parametros,
            commandType: CommandType.StoredProcedure);

        int resultado = parametros.Get<int>("@Resultado");

        return resultado switch
        {
            1 => Ok(new
            {
                Mensaje = "Promoción reactivada correctamente."
            }),

            -1 => NotFound(
                "La promoción no existe."),

            -2 => BadRequest(
                "El identificador es inválido."),

            -3 => Conflict(
                "La promoción ya está activa."),

            -4 => BadRequest(
                "La promoción está vencida y no puede reactivarse."),

            _ => BadRequest(
                "No fue posible reactivar la promoción.")
        };
    }
    // ==========================================
    // CONSULTAR DESCUENTO POR PRODUCTO
    // ==========================================

    [AllowAnonymous]
    [HttpGet("DescuentoProducto/{idProducto:int}")]
    public async Task<IActionResult> DescuentoProducto(
        int idProducto)
    {
        if (idProducto <= 0)
        {
            return BadRequest("Producto inválido.");
        }

        using var cn = Db();

        var descuento =
            await cn.ExecuteScalarAsync<decimal>(
                "dbo.ConsultarDescuentoProductoSIGEVA",
                new
                {
                    IdProducto = idProducto
                },
                commandType: CommandType.StoredProcedure);

        return Ok(new
        {
            IdProducto = idProducto,
            PorcentajeDescuento = descuento
        });
    }
}
