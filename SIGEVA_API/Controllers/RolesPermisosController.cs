using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Security.Claims;

namespace SIGEVA_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RolesPermisosController(IConfiguration config) : ControllerBase
{
    private SqlConnection AbrirConexion() => new(config.GetConnectionString("DefaultConnection"));
    // Las operaciones administrativas requieren el rol de administrador.
    // Se valida el identificador desde el JWT firmado, no desde el cuerpo de la petición.
    private bool EsAdministrador() => User.FindFirstValue("IdRol") == "1";
    public record RolSolicitud(int? IdRol, string NombreRol, bool Estado);
    public record PermisoSolicitud(int IdRol, int IdPermiso);

    [HttpGet("roles")]
    public async Task<IActionResult> Roles()
    {
        if (!EsAdministrador()) return Forbid();
        using var db = AbrirConexion();
        var rows = await db.QueryAsync("dbo.ListarRolesAdministracion", commandType: CommandType.StoredProcedure);
        return Ok(rows);
    }

    [HttpGet("permisos")]
    public async Task<IActionResult> Permisos()
    {
        if (!EsAdministrador()) return Forbid();
        using var db = AbrirConexion();
        var rows = await db.QueryAsync("dbo.ListarPermisosAdministracion", commandType: CommandType.StoredProcedure);
        return Ok(rows);
    }

    [HttpGet("roles/{idRol:int}/permisos")]
    public async Task<IActionResult> PermisosRol(int idRol)
    {
        if (!EsAdministrador()) return Forbid();
        if (idRol <= 0) return BadRequest("Rol inválido.");
        using var db = AbrirConexion();
        var rows = await db.QueryAsync("dbo.ConsultarPermisosRol", new { IdRol = idRol }, commandType: CommandType.StoredProcedure);
        return Ok(rows);
    }

    [HttpPost("roles")]
    public async Task<IActionResult> GuardarRol([FromBody] RolSolicitud model)
    {
        if (!EsAdministrador()) return Forbid();
        if (string.IsNullOrWhiteSpace(model.NombreRol) || model.NombreRol.Trim().Length > 50)
            return BadRequest("Nombre requerido (máximo 50 caracteres).");
        if (model.IdRol is <= 0) return BadRequest("IdRol inválido.");
        using var db = AbrirConexion();
        try
        {
            var id = await db.QuerySingleAsync<int>("dbo.GuardarRol",
                new { model.IdRol, NombreRol = model.NombreRol.Trim(), model.Estado }, commandType: CommandType.StoredProcedure);
            return Ok(new { IdRol = id });
        }
        catch (SqlException ex) when (ex.Number is >= 51001 and <= 51005)
        { return BadRequest(ex.Message); }
    }

    [HttpPost("permisos/asignar")]
    public async Task<IActionResult> Asignar([FromBody] PermisoSolicitud model)
    {
        if (!EsAdministrador()) return Forbid();
        if (model.IdRol <= 0 || model.IdPermiso <= 0) return BadRequest("Datos inválidos.");
        using var db = AbrirConexion();
        await db.ExecuteAsync("dbo.AsignarPermisoRol", model, commandType: CommandType.StoredProcedure);
        return Ok(new { mensaje = "Permiso asignado." });
    }

    [HttpDelete("permisos/revocar/{idRol:int}/{idPermiso:int}")]
    public async Task<IActionResult> Revocar(int idRol, int idPermiso)
    {
        if (!EsAdministrador()) return Forbid();
        if (idRol <= 0 || idPermiso <= 0) return BadRequest("Datos inválidos.");
        using var db = AbrirConexion();
        var filas = await db.QuerySingleAsync<int>("dbo.RevocarPermisoRol", new { IdRol = idRol, IdPermiso = idPermiso }, commandType: CommandType.StoredProcedure);
        return filas == 0 ? NotFound() : Ok(new { mensaje = "Permiso revocado." });
    }

    [HttpDelete("roles/{idRol:int}")]
    public async Task<IActionResult> Eliminar(int idRol)
    {
        if (!EsAdministrador()) return Forbid();
        if (idRol <= 0 || idRol == 1) return BadRequest("No se puede eliminar este rol.");
        using var db = AbrirConexion();
        try
        {
            await db.ExecuteAsync("dbo.EliminarRolSeguro", new { IdRol = idRol }, commandType: CommandType.StoredProcedure);
            return Ok(new { mensaje = "Rol eliminado." });
        }
        catch (SqlException ex) when (ex.Number is >= 51001 and <= 51005)
        { return BadRequest(ex.Message); }
    }
}
