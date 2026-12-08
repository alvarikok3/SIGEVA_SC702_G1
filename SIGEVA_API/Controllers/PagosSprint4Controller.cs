using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace SIGEVA_API.Controllers;

[ApiController]
[Route("api/Sprint4/Pagos")]
[Authorize]
public class PagosSprint4Controller : ControllerBase
{
    private readonly IConfiguration _config;

    public PagosSprint4Controller(IConfiguration config)
    {
        _config = config;
    }

    private SqlConnection Db()
    {
        return new SqlConnection(
            _config.GetConnectionString("DefaultConnection"));
    }

    private int? UsuarioId()
    {
        return int.TryParse(
            User.FindFirst("IdUsuario")?.Value,
            out var id) ? id : null;
    }

    private bool EsAdministrador()
    {
        return User.FindFirst("IdRol")?.Value == "1";
    }

    // ==========================================
    // CONSULTAR PAGOS
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> Consultar()
    {
        if (!EsAdministrador())
            return Forbid();

        await using var db = Db();

        var pagos = await db.QueryAsync(
            "dbo.ConsultarPagos",
            commandType: CommandType.StoredProcedure);

        return Ok(pagos);
    }

    // ==========================================
    // CONSULTAR PACIENTES ACTIVOS
    // ==========================================

    [HttpGet("pacientes")]
    public async Task<IActionResult> Pacientes()
    {
        if (!EsAdministrador())
            return Forbid();

        await using var db = Db();

        var pacientes = await db.QueryAsync(@"
            SELECT IdPaciente, Nombre, Identificacion
            FROM dbo.Pacientes
            WHERE Estado = 1
            ORDER BY Nombre");

        return Ok(pacientes);
    }

    // ==========================================
    // INICIAR PAGO ELECTRONICO DE PRUEBA
    // ==========================================

    [HttpPost("registrar")]
    public async Task<IActionResult> Registrar(
        [FromBody] SolicitudPagoS4 solicitud)
    {
        if (!EsAdministrador() || UsuarioId() == null)
            return Forbid();

        if (solicitud.IdPaciente <= 0 ||
            solicitud.Monto <= 0 ||
            solicitud.Monto > 9999999999.99m ||
            decimal.Round(solicitud.Monto, 2) != solicitud.Monto)
        {
            return BadRequest(new
            {
                mensaje = "Paciente o monto inválido."
            });
        }

        var metodo = solicitud.MetodoPago?
            .Trim().ToUpperInvariant();

        if (metodo != "SINPE" && metodo != "TARJETA")
        {
            return BadRequest(new
            {
                mensaje = "Método de pago no permitido."
            });
        }

        var referencia = "DEMO-" + metodo + "-" +
            Guid.NewGuid().ToString("N");

        await using var db = Db();
        await db.OpenAsync();

        await using var tx = await db.BeginTransactionAsync();

        try
        {
            var idPago = await db.ExecuteScalarAsync<int>(
                "dbo.RegistrarPago",
                new
                {
                    solicitud.IdPaciente,
                    IdUsuario = UsuarioId(),
                    solicitud.Monto,
                    MetodoPago = metodo == "SINPE"
                        ? "SINPE" : "Tarjeta",
                    EstadoPago = "Pendiente",
                    Referencia = referencia
                },
                transaction: tx,
                commandType: CommandType.StoredProcedure);

            if (idPago <= 0)
            {
                await tx.RollbackAsync();

                return BadRequest(new
                {
                    mensaje = "Paciente no disponible."
                });
            }

            await db.ExecuteAsync(@"
                INSERT INTO dbo.BitacoraAuditoria
                (
                    IdUsuario,
                    Modulo,
                    Accion,
                    Descripcion,
                    RegistroAfectado,
                    Fecha
                )
                VALUES
                (
                    @IdUsuario,
                    'Pagos electrónicos',
                    'Iniciar pago de prueba',
                    @Descripcion,
                    @Registro,
                    GETDATE()
                )",
                new
                {
                    IdUsuario = UsuarioId(),
                    Descripcion =
                        $"Solicitud DEMO mediante {metodo}",
                    Registro = idPago.ToString()
                },
                transaction: tx);

            await tx.CommitAsync();

            return Ok(new
            {
                idPago,
                referencia,
                estado = "Pendiente",
                modo = "Demostración",
                mensaje = "Solicitud de pago registrada. " +
                          "No se realizó ningún cobro real."
            });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // ==========================================
    // CONSULTAR UN PAGO
    // ==========================================

    [HttpGet("{id:int}")]
    public async Task<IActionResult> ConsultarPago(int id)
    {
        if (!EsAdministrador())
            return Forbid();

        await using var db = Db();

        var pago = await db.QueryFirstOrDefaultAsync(@"
            SELECT
                PG.IdPago,
                PG.IdPaciente,
                P.Nombre AS Paciente,
                PG.Monto,
                PG.MetodoPago,
                PG.EstadoPago,
                PG.Referencia,
                PG.FechaPago,
                PG.FechaRegistro
            FROM dbo.Pagos PG
            INNER JOIN dbo.Pacientes P
                ON PG.IdPaciente = P.IdPaciente
            WHERE PG.IdPago = @IdPago",
            new { IdPago = id });

        if (pago == null)
            return NotFound();

        return Ok(pago);
    }

    // ==========================================
    // CANCELAR SOLICITUD DE PRUEBA
    // ==========================================

    [HttpPut("{id:int}/anular")]
    public async Task<IActionResult> Anular(int id)
    {
        if (!EsAdministrador() || UsuarioId() == null)
            return Forbid();

        await using var db = Db();
        await db.OpenAsync();

        await using var tx = await db.BeginTransactionAsync();

        try
        {
            var filas = await db.ExecuteAsync(@"
                UPDATE dbo.Pagos
                SET EstadoPago = 'Anulado'
                WHERE IdPago = @IdPago
                AND EstadoPago = 'Pendiente'
                AND Referencia LIKE 'DEMO-%'",
                new { IdPago = id },
                transaction: tx);

            if (filas == 0)
            {
                await tx.RollbackAsync();

                return BadRequest(new
                {
                    mensaje = "Solo se pueden anular " +
                              "solicitudes de prueba pendientes."
                });
            }

            await db.ExecuteAsync(@"
                INSERT INTO dbo.BitacoraAuditoria
                (
                    IdUsuario,
                    Modulo,
                    Accion,
                    Descripcion,
                    RegistroAfectado,
                    Fecha
                )
                VALUES
                (
                    @IdUsuario,
                    'Pagos electrónicos',
                    'Anular pago de prueba',
                    'Solicitud de prueba anulada',
                    @Registro,
                    GETDATE()
                )",
                new
                {
                    IdUsuario = UsuarioId(),
                    Registro = id.ToString()
                },
                transaction: tx);

            await tx.CommitAsync();

            return Ok(new
            {
                mensaje = "Solicitud anulada correctamente."
            });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}

// ==============================================
// MODELO DE SOLICITUD
// ==============================================

public class SolicitudPagoS4
{
    public int IdPaciente { get; set; }

    public decimal Monto { get; set; }

    public string MetodoPago { get; set; } = "";
}