
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SIGEVA_API.Models;
using System.Data;

namespace SIGEVA_API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TratamientoController(IConfiguration config) : ControllerBase
{
    private SqlConnection Db() =>
        new(config.GetConnectionString("DefaultConnection"));

    private bool Identidad(out int usuario, out int rol)
    {
        usuario = 0;
        rol = 0;

        bool usuarioValido = int.TryParse(
            User.FindFirst("IdUsuario")?.Value,
            out usuario);

        bool rolValido = int.TryParse(
            User.FindFirst("IdRol")?.Value,
            out rol);

        return usuarioValido && rolValido;
    }

    private IActionResult? Permiso(out int usuario)
    {
        usuario = 0;

        if (!Identidad(out var id, out var rol))
            return Unauthorized("Sesión inválida.");

        if (rol != 1 && rol != 3)
            return StatusCode(403, "Permisos insuficientes.");

        usuario = id;
        return null;
    }

    // HU-PRO-001: Registrar tratamiento
    [HttpPost("Registrar")]
    public IActionResult Registrar([FromBody] TratamientoModel m)
    {
        var acceso = Permiso(out var usuario);
        if (acceso != null)
            return acceso;

        if (m == null ||
            m.IdPaciente <= 0 ||
            m.FechaInicio == default ||
            string.IsNullOrWhiteSpace(m.Descripcion) ||
            (m.FechaFin.HasValue &&
             m.FechaFin.Value < m.FechaInicio))
        {
            return BadRequest(
                "Paciente, fecha de inicio y descripción son obligatorios; revise las fechas.");
        }

        if (!Identidad(out _, out var rol))
            return Unauthorized("Sesión inválida.");

        // Médico: utiliza su propia identidad.
        // Administrador: selecciona un médico responsable.
        int idMedico = rol == 3 ? usuario : m.IdUsuario;

        if (idMedico <= 0)
            return BadRequest(
                "Debe seleccionar un médico responsable.");

        using var db = Db();

        var id = db.ExecuteScalar<int>(
            "dbo.PRO_RegistrarTratamiento",
            new
            {
                m.IdPaciente,
                IdUsuario = idMedico,
                m.FechaInicio,
                m.FechaFin,
                m.Descripcion
            },
            commandType: CommandType.StoredProcedure
        );

        return id switch
        {
            -1 => NotFound(
                "Paciente inexistente. Regístrelo primero."),

            -2 => BadRequest(
                "El médico seleccionado no existe, está inactivo o no tiene rol médico."),

            -3 => BadRequest("Datos inválidos."),

            _ when id > 0 => Ok(new { IdTratamiento = id }),

            _ => BadRequest(
                "No se pudo registrar el tratamiento.")
        };
    }

    // HU-PRO-002: Consultar tratamientos
    [HttpGet("Consultar")]
    public IActionResult Consultar(
        int? idPaciente,
        string? estado,
        string? texto)
    {
        var acceso = Permiso(out _);
        if (acceso != null)
            return acceso;

        if ((idPaciente.HasValue && idPaciente.Value <= 0) ||
            (estado != null &&
             estado != "Activo" &&
             estado != "Inactivo"))
        {
            return BadRequest("Filtros inválidos.");
        }

        using var db = Db();

        var datos = db.Query<TratamientoModel>(
            "dbo.PRO_ConsultarTratamientos",
            new
            {
                IdPaciente = idPaciente,
                Estado = estado,
                Texto = texto
            },
            commandType: CommandType.StoredProcedure
        );

        return Ok(datos);
    }

    // Consultar tratamiento por ID
    [HttpGet("Consultar/{id:int}")]
    public IActionResult ConsultarPorId(int id)
    {
        var acceso = Permiso(out _);
        if (acceso != null)
            return acceso;

        if (id <= 0)
            return BadRequest("Identificador inválido.");

        using var db = Db();

        var dato = db.QueryFirstOrDefault<TratamientoModel>(
            "dbo.PRO_ConsultarTratamientoPorId",
            new { IdTratamiento = id },
            commandType: CommandType.StoredProcedure
        );

        return dato == null
            ? NotFound("Tratamiento no encontrado.")
            : Ok(dato);
    }

    // HU-PRO-003: Actualizar tratamiento
    [HttpPut("Actualizar/{id:int}")]
    public IActionResult Actualizar(
        int id,
        [FromBody] TratamientoModel m)
    {
        var acceso = Permiso(out var usuario);
        if (acceso != null)
            return acceso;

        if (m == null ||
            id <= 0 ||
            m.FechaInicio == default ||
            string.IsNullOrWhiteSpace(m.Descripcion) ||
            (m.FechaFin.HasValue &&
             m.FechaFin.Value < m.FechaInicio))
        {
            return BadRequest(
                "Complete la fecha y descripción; revise las fechas.");
        }

        if (!Identidad(out _, out var rol))
            return Unauthorized("Sesión inválida.");

        int idMedico = rol == 3 ? usuario : m.IdUsuario;

        if (idMedico <= 0)
            return BadRequest(
                "Debe seleccionar un médico responsable.");

        using var db = Db();

        var resultado = db.ExecuteScalar<int>(
            "dbo.PRO_ActualizarTratamiento",
            new
            {
                IdTratamiento = id,
                IdUsuario = idMedico,
                m.FechaInicio,
                m.FechaFin,
                m.Descripcion
            },
            commandType: CommandType.StoredProcedure
        );

        return resultado switch
        {
            -1 => NotFound("Tratamiento no disponible."),

            -2 => BadRequest(
                "El médico responsable no está activo."),

            -3 => BadRequest("Datos inválidos."),

            1 => Ok("Tratamiento actualizado."),

            _ => BadRequest(
                "No se pudo actualizar el tratamiento.")
        };
    }

    // HU-PRO-004: Desactivar tratamiento
    [HttpPost("Desactivar/{id:int}")]
    public IActionResult Desactivar(int id)
    {
        var acceso = Permiso(out var usuario);
        if (acceso != null)
            return acceso;

        if (id <= 0)
            return BadRequest("Identificador inválido.");

        using var db = Db();

        var resultado = db.ExecuteScalar<int>(
            "dbo.PRO_DesactivarTratamiento",
            new
            {
                IdTratamiento = id,
                IdUsuario = usuario
            },
            commandType: CommandType.StoredProcedure
        );

        return resultado switch
        {
            -1 => Conflict(
                "Tratamiento inexistente o inactivo."),

            -2 => StatusCode(
                403,
                "El usuario no es un médico activo."),

            1 => Ok(
                "Tratamiento desactivado; historial conservado."),

            _ => BadRequest(
                "No se pudo desactivar el tratamiento.")
        };
    }
}
