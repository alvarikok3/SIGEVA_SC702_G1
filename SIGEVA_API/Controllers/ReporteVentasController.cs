using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SIGEVA_API.Models;

namespace SIGEVA_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "SoloAdministrador")]
public class ReporteVentasController(IConfiguration configuration) : ControllerBase
{
    [HttpGet("Consultar")]
    public IActionResult Consultar([FromQuery] DateTime? fechaInicio = null, [FromQuery] DateTime? fechaFin = null)
    {
        if (fechaInicio.HasValue && fechaFin.HasValue && fechaInicio.Value.Date > fechaFin.Value.Date)
            return BadRequest(new { mensaje = "La fecha inicial no puede superar la fecha final." });

        using var db = new SqlConnection(configuration.GetConnectionString("DefaultConnection"));
        var parametros = new { Inicio = fechaInicio?.Date, FinExclusivo = fechaFin?.Date.AddDays(1) };
        // Solo pagos completados; no sumar las líneas de detalle para calcular la facturación global.
        var resumen = db.QuerySingle<ResumenVentasModel>(@"
            SELECT COUNT(*) AS CantidadVentas, COALESCE(SUM(Monto), 0) AS MontoAcumulado
            FROM dbo.Pagos
            WHERE LTRIM(RTRIM(EstadoPago)) = 'Pagado'
              AND (@Inicio IS NULL OR FechaPago >= @Inicio)
              AND (@FinExclusivo IS NULL OR FechaPago < @FinExclusivo);", parametros);

        var productos = db.Query<DetalleVentaProductoModel>(@"
            SELECT d.IdProducto,
                   COALESCE(SUM(d.Cantidad), 0) AS CantidadVendida,
                   COALESCE(SUM(d.Subtotal), 0) AS TotalGenerado
            FROM dbo.DetallePagos AS d
            INNER JOIN dbo.Pagos AS p ON p.IdPago = d.IdPago
            WHERE LTRIM(RTRIM(p.EstadoPago)) = 'Pagado'
              AND (@Inicio IS NULL OR p.FechaPago >= @Inicio)
              AND (@FinExclusivo IS NULL OR p.FechaPago < @FinExclusivo)
            GROUP BY d.IdProducto
            ORDER BY TotalGenerado DESC, d.IdProducto;", parametros).ToList();

        return Ok(new { resumen.CantidadVentas, resumen.MontoAcumulado, Productos = productos });
    }
}
