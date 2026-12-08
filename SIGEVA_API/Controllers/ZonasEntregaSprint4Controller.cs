using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace SIGEVA_API.Controllers;

public record ZonaEntregaDto(int IdZona, string NombreZona, decimal CostoEntrega, bool Estado);
public class ZonaEntregaInput
{
    [Required, StringLength(100)] public string NombreZona { get; set; } = "";
    [Range(0, 9999999999.99)] public decimal CostoEntrega { get; set; }
    public bool Estado { get; set; } = true;
}

[ApiController]
[Route("api/Sprint4/ZonasEntrega")]
[Authorize]
public class ZonasEntregaSprint4Controller(IConfiguration config) : ControllerBase
{
    private SqlConnection Db() => new(config.GetConnectionString("DefaultConnection"));
    private bool EsAdmin() => User.FindFirst("IdRol")?.Value == "1";
    private int? UsuarioId() => int.TryParse(User.FindFirst("IdUsuario")?.Value, out var id) ? id : null;
    private static string SqlListado = "SELECT IdZona, NombreZona, CostoEntrega, Estado FROM dbo.ZonasEntrega";

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        await using var db = Db();
        var zonas = await db.QueryAsync<ZonaEntregaDto>(SqlListado + " WHERE Estado=1 ORDER BY NombreZona");
        return Ok(zonas);
    }

    [HttpGet("administrar")]
    public async Task<IActionResult> Administrar()
    {
        if (!EsAdmin()) return Forbid();
        await using var db = Db();
        return Ok(await db.QueryAsync<ZonaEntregaDto>(SqlListado + " ORDER BY NombreZona"));
    }

    [HttpGet("cotizar/{id:int}")]
    public async Task<IActionResult> Cotizar(int id)
    {
        await using var db = Db();
        var zona = await db.QuerySingleOrDefaultAsync<ZonaEntregaDto>(SqlListado + " WHERE IdZona=@id AND Estado=1", new { id });
        return zona == null ? NotFound(new { mensaje = "Zona no disponible." }) : Ok(new { zona.IdZona, zona.NombreZona, zona.CostoEntrega });
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] ZonaEntregaInput model)
    {
        if (!EsAdmin()) return Forbid();
        if (string.IsNullOrWhiteSpace(model.NombreZona)) return BadRequest(new { mensaje = "El nombre es obligatorio." });
        var nombre = model.NombreZona.Trim();
        await using var db = Db();
        await db.OpenAsync();
        await using var tx = (SqlTransaction)await db.BeginTransactionAsync();
        try
        {
            if (await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.ZonasEntrega WITH (UPDLOCK,HOLDLOCK) WHERE NombreZona=@nombre", new { nombre }, tx) > 0)
                return Conflict(new { mensaje = "La zona ya existe." });
            var id = await db.ExecuteScalarAsync<int>("INSERT INTO dbo.ZonasEntrega(NombreZona,CostoEntrega,Estado) OUTPUT INSERTED.IdZona VALUES(@nombre,@costo,@estado)", new { nombre, costo = model.CostoEntrega, estado = model.Estado }, tx);
            await Auditar(db,tx,"Crear zona",id);
            await tx.CommitAsync();
            return CreatedAtAction(nameof(Cotizar), new { id }, new { id, mensaje = "Zona creada." });
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Conflict(new { mensaje = "La zona ya existe." }); }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Editar(int id, [FromBody] ZonaEntregaInput model)
    {
        if (!EsAdmin()) return Forbid();
        if (id <= 0 || string.IsNullOrWhiteSpace(model.NombreZona)) return BadRequest();
        var nombre = model.NombreZona.Trim();
        await using var db = Db();
        await db.OpenAsync();
        await using var tx = (SqlTransaction)await db.BeginTransactionAsync();
        try
        {
            if (await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.ZonasEntrega WITH (UPDLOCK,HOLDLOCK) WHERE NombreZona=@nombre AND IdZona<>@id", new { nombre,id }, tx)>0)
                return Conflict(new { mensaje = "El nombre ya existe." });
            var filas = await db.ExecuteAsync("UPDATE dbo.ZonasEntrega SET NombreZona=@nombre,CostoEntrega=@costo,Estado=@estado WHERE IdZona=@id",new { id,nombre,costo=model.CostoEntrega,estado=model.Estado },tx);
            if (filas == 0) return NotFound();
            await Auditar(db,tx,"Editar zona",id);
            await tx.CommitAsync();
            return Ok(new { mensaje = "Zona actualizada." });
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Conflict(new { mensaje = "El nombre ya existe." }); }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        if (!EsAdmin()) return Forbid();
        if (id <= 0) return BadRequest();
        await using var db = Db();
        await db.OpenAsync();
        await using var tx = (SqlTransaction)await db.BeginTransactionAsync();
        if (await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Entregas WHERE IdZona=@id",new{id},tx)>0)
            return Conflict(new { mensaje = "La zona tiene entregas asociadas y no puede eliminarse." });
        var filas = await db.ExecuteAsync("DELETE FROM dbo.ZonasEntrega WHERE IdZona=@id",new{id},tx);
        if (filas == 0) return NotFound();
        await Auditar(db,tx,"Eliminar zona",id);
        await tx.CommitAsync();
        return Ok(new { mensaje = "Zona eliminada." });
    }

    private async Task Auditar(SqlConnection db, SqlTransaction tx, string accion, int id)
    {
        await db.ExecuteAsync("INSERT INTO dbo.BitacoraAuditoria(IdUsuario,Modulo,Accion,Descripcion,RegistroAfectado,Fecha) VALUES(@usuario,'Zonas de entrega',@accion,@descripcion,@registro,GETDATE())",
            new { usuario=UsuarioId(), accion, descripcion=$"{accion}: {id}",registro=id.ToString() },tx);
    }
}
