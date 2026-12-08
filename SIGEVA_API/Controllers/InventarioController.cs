
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SIGEVA_API.Models;
using System.Data;

namespace SIGEVA_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InventarioController(IConfiguration config) : ControllerBase
{
    private SqlConnection Db() =>
        new(config.GetConnectionString("DefaultConnection"));

    private int Rol =>
        int.TryParse(User.FindFirst("IdRol")?.Value, out var rol)
            ? rol : 0;

    private int Usuario =>
        int.TryParse(User.FindFirst("IdUsuario")?.Value, out var id)
            ? id : 0;

    private IActionResult Denegado(string accion)
    {
        try
        {
            using var db = Db();

            db.Execute(
                "dbo.RegistrarAuditoria",
                new
                {
                    IdUsuario = (int?)(Usuario > 0 ? Usuario : null),
                    Modulo = "Inventario",
                    Accion = "Acceso denegado",
                    Descripcion = accion,
                    RegistroAfectado = (string?)null
                },
                commandType: CommandType.StoredProcedure
            );
        }
        catch (SqlException)
        {
            // El control de acceso no depende de auditoría.
        }

        return StatusCode(403, "Permisos insuficientes.");
    }

    // HU-INV-001: Consultar inventario
    [HttpGet("Consultar")]
    public IActionResult Consultar(string? buscar = null)
    {
        if (Rol != 1 && Rol != 3)
            return Denegado("Consultar inventario");

        using var db = Db();

        var items = db.Query<InventarioItemModel>(
            @"SELECT
                p.IdProducto,
                p.Nombre AS Producto,
                COALESCE(i.CantidadActual, 0) AS CantidadActual,
                COALESCE(i.StockMinimo, 0) AS StockMinimo
              FROM dbo.Productos p
              LEFT JOIN dbo.Inventario i
                ON i.IdProducto = p.IdProducto
              WHERE (
                  @Buscar IS NULL
                  OR p.Nombre LIKE '%' + @Buscar + '%'
                  OR CONVERT(varchar(20), p.IdProducto)
                     LIKE '%' + @Buscar + '%'
              )
              ORDER BY p.Nombre",
            new
            {
                Buscar = string.IsNullOrWhiteSpace(buscar)
                    ? null
                    : buscar.Trim()
            }
        ).ToList();

        return Ok(items);
    }

    // HU-INV-002: Registrar entradas y salidas
    [HttpPost("Movimiento")]
    public IActionResult Movimiento(
        [FromBody] MovimientoInventarioModel model)
    {
        if (Rol != 1)
            return Denegado("Registrar movimiento");

        if (model == null ||
            model.IdProducto <= 0 ||
            model.Cantidad <= 0 ||
            (model.TipoMovimiento != "Entrada" &&
             model.TipoMovimiento != "Salida"))
        {
            return BadRequest(
                "Producto, tipo Entrada/Salida y cantidad positiva son obligatorios."
            );
        }

        using var db = Db();

        var resultado = db.ExecuteScalar<int>(
            "dbo.SIG_RegistrarMovimientoSeguro",
            new
            {
                model.IdProducto,
                IdUsuario = Usuario,
                model.TipoMovimiento,
                model.Cantidad,
                model.Observacion
            },
            commandType: CommandType.StoredProcedure
        );

        return resultado switch
        {
            1 => Ok(new
            {
                Mensaje = "Movimiento registrado correctamente."
            }),

            -2 => BadRequest(
                "Existencias insuficientes para la salida."
            ),

            -1 => NotFound(
                "Producto sin inventario. Configure su nivel mínimo primero."
            ),

            _ => BadRequest(
                "No fue posible registrar el movimiento."
            )
        };
    }

    // HU-INV-003: Configurar nivel mínimo
    [HttpPut("Minimo")]
    public IActionResult Minimo(
        [FromBody] MinimoInventarioModel model)
    {
        if (Rol != 1)
            return Denegado("Configurar mínimo");

        if (model == null ||
            model.IdProducto <= 0 ||
            model.StockMinimo < 0)
        {
            return BadRequest(
                "Producto y nivel mínimo no negativo son obligatorios."
            );
        }

        using var db = Db();

        // CORREGIDO:
        // El procedimiento SQL acepta solamente
        // IdProducto y StockMinimo.
        var resultado = db.ExecuteScalar<int>(
            "dbo.SIG_ConfigurarMinimoSeguro",
            new
            {
                model.IdProducto,
                model.StockMinimo
            },
            commandType: CommandType.StoredProcedure
        );

        return resultado == 1
            ? Ok(new
            {
                Mensaje = "Nivel mínimo actualizado."
            })
            : NotFound("Producto inexistente.");
    }
}
