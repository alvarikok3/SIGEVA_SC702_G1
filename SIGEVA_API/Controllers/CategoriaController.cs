
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SIGEVA_API.Models;
using System.Data;
using System.Security.Claims;

namespace SIGEVA_API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "SoloAdministrador")]
public class CategoriaController(IConfiguration config) : ControllerBase
{
    // ==========================================
    // HU-CATE-002: Consultar y buscar categorías
    // ==========================================

    [HttpGet("ConsultarCategorias")]
    public IActionResult ConsultarCategorias(
        [FromQuery] string? busqueda = null)
    {
        if (busqueda?.Length > 100)
        {
            return BadRequest(
                "La búsqueda no puede superar los 100 caracteres.");
        }

        using var db = new SqlConnection(
            config.GetConnectionString("DefaultConnection"));

        var categorias = db.Query<CategoriaModel>(
            """
            SELECT
                IdCategoria,
                Nombre,
                Descripcion,
                Estado,
                FechaRegistro
            FROM dbo.Categorias
            WHERE @Busqueda IS NULL
               OR CHARINDEX(@Busqueda, Nombre) > 0
            ORDER BY Nombre, IdCategoria
            """,
            new
            {
                Busqueda = string.IsNullOrWhiteSpace(busqueda)
                    ? null
                    : busqueda.Trim()
            }).ToList();

        return Ok(categorias);
    }

    // ==========================================
    // HU-CATE-001: Registrar categoría
    // ==========================================

    [HttpPost("RegistrarCategoria")]
    public IActionResult RegistrarCategoria(
        [FromBody] RegistrarCategoriaRequest model)
    {
        if (model == null ||
            string.IsNullOrWhiteSpace(model.Nombre))
        {
            return BadRequest(new
            {
                Mensaje = "El nombre es obligatorio."
            });
        }

        var nombre = model.Nombre.Trim();

        if (nombre.Length > 100)
        {
            return BadRequest(new
            {
                Mensaje = "El nombre supera 100 caracteres."
            });
        }

        var descripcion = model.Descripcion?.Trim();

        using var db = new SqlConnection(
            config.GetConnectionString("DefaultConnection"));

        // Evitar nombres duplicados
        var existe = db.ExecuteScalar<int>(
            """
            SELECT COUNT(1)
            FROM dbo.Categorias
            WHERE UPPER(LTRIM(RTRIM(Nombre))) =
                  UPPER(@Nombre)
            """,
            new
            {
                Nombre = nombre
            });

        if (existe > 0)
        {
            return Conflict(new
            {
                Mensaje = "Ya existe una categoría con ese nombre."
            });
        }

        var id = db.ExecuteScalar<int>(
            "dbo.RegistrarCategoria",
            new
            {
                Nombre = nombre,
                Descripcion = descripcion
            },
            commandType: CommandType.StoredProcedure);

        if (id <= 0)
        {
            return Conflict(new
            {
                Mensaje = "No se pudo registrar la categoría; verifique si ya existe."
            });
        }

        return Ok(new
        {
            IdCategoria = id,
            Mensaje = "La categoría se registró correctamente."
        });
    }

    // ==========================================
    // HU-CATE-003: Actualizar con auditoría
    // ==========================================

    [HttpPut("ActualizarCategoria/{id:int}")]
    public IActionResult ActualizarCategoria(
        int id,
        [FromBody] ActualizarCategoriaRequest model)
    {
        if (!int.TryParse(User.FindFirst("IdUsuario")?.Value, out int idUsuario))
            return Unauthorized(new { Mensaje = "No se pudo identificar al usuario." });

        if (id <= 0)
            return BadRequest(new { Mensaje = "Identificador inválido." });

        if (model == null || string.IsNullOrWhiteSpace(model.Nombre))
            return BadRequest(new { Mensaje = "El nombre es obligatorio." });

        var nombre = model.Nombre.Trim();
        var descripcion = model.Descripcion?.Trim();
        if (nombre.Length > 100 || descripcion?.Length > 300)
            return BadRequest(new { Mensaje = "Longitud no permitida." });

        using var db = new SqlConnection(
            config.GetConnectionString("DefaultConnection"));
        db.Open();

        // Una transacción impide que el cambio quede guardado sin su auditoría.
        using var tx = db.BeginTransaction(IsolationLevel.Serializable);
        var actual = db.QueryFirstOrDefault<CategoriaModel>(
            """
            SELECT IdCategoria, Nombre, Descripcion, Estado, FechaRegistro
            FROM dbo.Categorias WITH (UPDLOCK, HOLDLOCK)
            WHERE IdCategoria = @IdCategoria
            """,
            new { IdCategoria = id }, tx);

        if (actual == null)
        {
            tx.Commit();
            // Registrar el intento rechazado sin crear/modificar la categoría.
            db.Execute("dbo.RegistrarAuditoria", new
            {
                IdUsuario = (int?)idUsuario,
                Modulo = "Categorías",
                Accion = "Actualizar categoría rechazada",
                Descripcion = "Intento de actualizar categoría inexistente.",
                RegistroAfectado = id.ToString()
            }, commandType: CommandType.StoredProcedure);
            return NotFound(new { Mensaje = "La categoría no existe." });
        }

        var duplicado = db.ExecuteScalar<int>(
            """
            SELECT COUNT(1) FROM dbo.Categorias
            WHERE IdCategoria <> @IdCategoria
              AND UPPER(LTRIM(RTRIM(Nombre))) = UPPER(@Nombre)
            """,
            new { IdCategoria = id, Nombre = nombre }, tx);
        if (duplicado > 0)
        {
            tx.Rollback();
            return Conflict(new { Mensaje = "Ya existe otra categoría con ese nombre." });
        }

        var resultado = db.ExecuteScalar<int>(
            "dbo.ActualizarCategoria",
            new { IdCategoria = id, Nombre = nombre, Descripcion = descripcion },
            transaction: tx,
            commandType: CommandType.StoredProcedure);

        if (resultado <= 0)
        {
            tx.Rollback();
            return Conflict(new { Mensaje = "No fue posible actualizar la categoría." });
        }

        db.Execute("dbo.RegistrarAuditoria", new
        {
            IdUsuario = (int?)idUsuario,
            Modulo = "Categorías",
            Accion = "Actualizar categoría",
            Descripcion = $"Categoría actualizada: {actual.Nombre} → {nombre}",
            RegistroAfectado = id.ToString()
        }, transaction: tx, commandType: CommandType.StoredProcedure);

        tx.Commit();
        return Ok(new
        {
            IdCategoria = id,
            Mensaje = "Categoría actualizada correctamente."
        });
    }

    // ==========================================
    // HU-CATE-004: Eliminar categoría
    // ==========================================

    [HttpDelete("EliminarCategoria/{id:int}")]
    public IActionResult EliminarCategoria(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new
            {
                Mensaje = "Identificador de categoría inválido."
            });
        }

        // Obtener el usuario autenticado
        var identificador =
            User.FindFirst("IdUsuario")?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (!int.TryParse(
            identificador,
            out int idUsuario))
        {
            return Unauthorized(new
            {
                Mensaje = "No se pudo identificar al usuario autenticado."
            });
        }

        using var db = new SqlConnection(
            config.GetConnectionString("DefaultConnection"));

        // Ejecutar eliminación protegida
        // y registrar auditoría
        var resultado = db.ExecuteScalar<int>(
            "dbo.EliminarCategoria",
            new
            {
                IdCategoria = id,
                IdUsuario = idUsuario
            },
            commandType: CommandType.StoredProcedure);

        return resultado switch
        {
            1 => Ok(new
            {
                Mensaje = "Categoría eliminada correctamente."
            }),

            -1 => NotFound(new
            {
                Mensaje = "La categoría no existe."
            }),

            -2 => Conflict(new
            {
                Mensaje = "No se puede eliminar la categoría porque tiene productos o servicios médicos asociados. Primero debe reasignar o eliminar esos registros."
            }),

            -3 => StatusCode(403, new
            {
                Mensaje = "No tiene permisos para eliminar categorías."
            }),

            _ => StatusCode(500, new
            {
                Mensaje = "No fue posible eliminar la categoría."
            })
        };
    }
}
