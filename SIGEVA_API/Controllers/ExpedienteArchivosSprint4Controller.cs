using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace SIGEVA_API.Controllers;

[ApiController]
[Route("api/Sprint4/Expedientes/{idPaciente:int}/archivos")]
[Authorize]
public class ExpedienteArchivosSprint4Controller(
    IConfiguration config,
    IWebHostEnvironment env) : ControllerBase
{
    private SqlConnection Db() =>
        new(config.GetConnectionString("DefaultConnection"));

    private int? UsuarioId() =>
        int.TryParse(User.FindFirst("IdUsuario")?.Value, out var id)
            ? id
            : null;

    private bool PuedeVer() =>
        new[] { "1", "2" }.Contains(
            User.FindFirst("IdRol")?.Value);

    private bool PuedeEliminar() =>
        new[] { "1", "2" }.Contains(
            User.FindFirst("IdRol")?.Value);

    private string Carpeta =>
        Path.Combine(
            env.ContentRootPath,
            "AlmacenPrivado",
            "Expedientes");

    // ==========================================
    // VALIDACIÓN DE FORMATOS
    // ==========================================

    private static bool FirmaValida(byte[] h, string mime) =>
        mime switch
        {
            "image/jpeg" =>
                h.Length >= 3 &&
                h[0] == 0xFF &&
                h[1] == 0xD8 &&
                h[2] == 0xFF,

            "image/png" =>
                h.Length >= 8 &&
                h.AsSpan(0, 8).SequenceEqual(
                    new byte[]
                    {
                        137, 80, 78, 71, 13, 10, 26, 10
                    }),

            "application/pdf" =>
                h.Length >= 5 &&
                h.AsSpan(0, 5).SequenceEqual("%PDF-"u8),

            _ => false
        };

    private static string? Extension(string mime) =>
        mime switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "application/pdf" => ".pdf",
            _ => null
        };

    // ==========================================
    // AUDITORÍA
    // ==========================================

    private async Task Auditar(
        SqlConnection db,
        string accion,
        int id)
    {
        await db.ExecuteAsync(
            @"INSERT INTO dbo.BitacoraAuditoria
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
                @usuario,
                'Expedientes clínicos',
                @accion,
                @descripcion,
                @registro,
                GETDATE()
            )",
            new
            {
                usuario = UsuarioId(),
                accion,
                descripcion = $"Archivo clínico {id}",
                registro = id.ToString()
            });
    }

    // ==========================================
    // HU-IMG-002: LISTAR ARCHIVOS DEL EXPEDIENTE
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> Listar(int idPaciente)
    {
        if (!PuedeVer())
            return Forbid();

        await using var db = Db();

        var existe = await db.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)
              FROM dbo.Pacientes
              WHERE IdPaciente = @idPaciente",
            new { idPaciente });

        if (existe == 0)
            return NotFound();

        var archivos = await db.QueryAsync(
            @"SELECT
                IdArchivo,
                IdPaciente,
                NombreOriginal,
                TipoMime,
                TamanoBytes,
                Categoria,
                Descripcion,
                Version,
                FechaRegistro
              FROM dbo.ExpedienteArchivos
              WHERE IdPaciente = @idPaciente
                AND Eliminado = 0
              ORDER BY FechaRegistro DESC",
            new { idPaciente });

        return Ok(archivos);
    }

    // ==========================================
    // HU-IMG-001: CARGAR IMAGEN O DOCUMENTO
    // CORRECCIÓN DE SWAGGER
    // ==========================================

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(11_000_000)]
    public async Task<IActionResult> Subir(
        int idPaciente,
        IFormFile archivo,
        [FromForm] string? categoria,
        [FromForm] string? descripcion)
    {
        if (!PuedeVer() || UsuarioId() == null)
            return Forbid();

        if (archivo == null ||
            archivo.Length == 0 ||
            archivo.Length > 10 * 1024 * 1024)
        {
            return BadRequest(new
            {
                mensaje = "Archivo vacío o mayor a 10 MB."
            });
        }

        if (categoria?.Length > 80 ||
            descripcion?.Length > 300)
        {
            return BadRequest(new
            {
                mensaje = "Descripción o categoría demasiado larga."
            });
        }

        var mime = archivo.ContentType.ToLowerInvariant();

        var extension = Extension(mime);

        if (extension == null)
        {
            return BadRequest(new
            {
                mensaje = "Solo se permiten archivos JPG, PNG o PDF."
            });
        }

        byte[] cabecera =
            new byte[(int)Math.Min(8, archivo.Length)];

        await using (var s = archivo.OpenReadStream())
        {
            await s.ReadExactlyAsync(cabecera.AsMemory());
        }

        if (!FirmaValida(cabecera, mime))
        {
            return BadRequest(new
            {
                mensaje = "La firma del archivo no coincide con el formato."
            });
        }

        await using var db = Db();

        var existe = await db.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*)
              FROM dbo.Pacientes
              WHERE IdPaciente = @idPaciente
                AND Estado = 1",
            new { idPaciente });

        if (existe == 0)
        {
            return NotFound(new
            {
                mensaje = "Paciente no disponible."
            });
        }

        Directory.CreateDirectory(Carpeta);

        var interno =
            Guid.NewGuid().ToString("N") + extension;

        var ruta = Path.Combine(Carpeta, interno);

        var nombreOriginal =
            Path.GetFileName(archivo.FileName);

        if (nombreOriginal.Length > 200)
            nombreOriginal = nombreOriginal[..200];

        await db.OpenAsync();

        await using var transaccion =
            await db.BeginTransactionAsync();

        try
        {
            await using (var fs = new FileStream(
                ruta,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await archivo.CopyToAsync(fs);
            }

            var id = await db.ExecuteScalarAsync<int>(
                @"INSERT INTO dbo.ExpedienteArchivos
                (
                    IdPaciente,
                    NombreOriginal,
                    NombreInterno,
                    TipoMime,
                    TamanoBytes,
                    Categoria,
                    Descripcion,
                    IdUsuarioRegistro
                )
                OUTPUT INSERTED.IdArchivo
                VALUES
                (
                    @idPaciente,
                    @nombre,
                    @interno,
                    @mime,
                    @tamano,
                    @categoria,
                    @descripcion,
                    @usuario
                )",
                new
                {
                    idPaciente,
                    nombre = nombreOriginal,
                    interno,
                    mime,
                    tamano = archivo.Length,
                    categoria,
                    descripcion,
                    usuario = UsuarioId()
                },
                transaction: transaccion);

            await db.ExecuteAsync(
                @"INSERT INTO dbo.BitacoraAuditoria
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
                    @usuario,
                    'Expedientes clínicos',
                    'Cargar imagen/documento',
                    @descripcion,
                    @registro,
                    GETDATE()
                )",
                new
                {
                    usuario = UsuarioId(),
                    descripcion = $"Archivo clínico {id}",
                    registro = id.ToString()
                },
                transaction: transaccion);

            await transaccion.CommitAsync();

            return Ok(new
            {
                id,
                mensaje = "Archivo cargado correctamente."
            });
        }
        catch (Exception ex)
        {
            await transaccion.RollbackAsync();

            if (System.IO.File.Exists(ruta))
                System.IO.File.Delete(ruta);

            Console.WriteLine("ERROR AL CARGAR ARCHIVO:");
            Console.WriteLine(ex.ToString());

            return StatusCode(500, new
            {
                mensaje = "Error al guardar el archivo. Revisar la consola de la API."
            });
        }
    }

    // ==========================================
    // HU-IMG-002: DESCARGAR ARCHIVO
    // ==========================================

    [HttpGet("{idArchivo:int}/contenido")]
    public async Task<IActionResult> Descargar(
        int idPaciente,
        int idArchivo)
    {
        if (!PuedeVer())
            return Forbid();

        await using var db = Db();

        var archivo =
            await db.QuerySingleOrDefaultAsync<ArchivoPrivado>(
                @"SELECT
                    NombreInterno,
                    NombreOriginal,
                    TipoMime
                  FROM dbo.ExpedienteArchivos
                  WHERE IdArchivo = @idArchivo
                    AND IdPaciente = @idPaciente
                    AND Eliminado = 0",
                new
                {
                    idPaciente,
                    idArchivo
                });

        if (archivo == null ||
            string.IsNullOrWhiteSpace(archivo.NombreInterno))
        {
            return NotFound();
        }

        var ruta = Path.Combine(
            Carpeta,
            Path.GetFileName(archivo.NombreInterno));

        if (!System.IO.File.Exists(ruta))
        {
            return NotFound(new
            {
                mensaje = "Archivo físico no disponible."
            });
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "no-store";

        return PhysicalFile(
            ruta,
            archivo.TipoMime,
            archivo.NombreOriginal);
    }

    // ==========================================
    // HU-IMG-003: CLASIFICAR ARCHIVO
    // ==========================================

    [HttpPut("{idArchivo:int}/clasificacion")]
    public async Task<IActionResult> Clasificar(
        int idPaciente,
        int idArchivo,
        [FromBody] ClasificacionArchivo request)
    {
        if (!PuedeVer())
            return Forbid();

        if (request.Categoria?.Length > 80 ||
            request.Descripcion?.Length > 300)
        {
            return BadRequest(new
            {
                mensaje = "Descripción o categoría demasiado larga."
            });
        }

        await using var db = Db();

        var filas = await db.ExecuteAsync(
            @"UPDATE dbo.ExpedienteArchivos
              SET
                Categoria = @Categoria,
                Descripcion = @Descripcion,
                FechaModificacion = SYSUTCDATETIME()
              WHERE IdPaciente = @idPaciente
                AND IdArchivo = @idArchivo
                AND Eliminado = 0",
            new
            {
                idPaciente,
                idArchivo,
                request.Categoria,
                request.Descripcion
            });

        if (filas == 0)
            return NotFound();

        await Auditar(
            db,
            "Clasificar archivo",
            idArchivo);

        return Ok(new
        {
            mensaje = "Clasificación actualizada correctamente."
        });
    }

    // ==========================================
    // HU-IMG-004: ELIMINACIÓN LÓGICA
    // ==========================================

    [HttpDelete("{idArchivo:int}")]
    public async Task<IActionResult> Eliminar(
        int idPaciente,
        int idArchivo)
    {
        if (!PuedeEliminar())
            return Forbid();

        await using var db = Db();

        var filas = await db.ExecuteAsync(
            @"UPDATE dbo.ExpedienteArchivos
              SET
                Eliminado = 1,
                FechaModificacion = SYSUTCDATETIME()
              WHERE IdPaciente = @idPaciente
                AND IdArchivo = @idArchivo
                AND Eliminado = 0",
            new
            {
                idPaciente,
                idArchivo
            });

        if (filas == 0)
        {
            return NotFound(new
            {
                mensaje = "El archivo no existe o ya fue eliminado."
            });
        }

        await Auditar(
            db,
            "Eliminar archivo lógico",
            idArchivo);

        return Ok(new
        {
            mensaje = "Archivo retirado del expediente; conservado para trazabilidad."
        });
    }
}

// ==========================================
// MODELOS AUXILIARES
// ==========================================

public class ClasificacionArchivo
{
    public string? Categoria { get; set; }

    public string? Descripcion { get; set; }
}

public class ArchivoPrivado
{
    public string NombreInterno { get; set; } = "";

    public string NombreOriginal { get; set; } = "";

    public string TipoMime { get; set; } = "";
}