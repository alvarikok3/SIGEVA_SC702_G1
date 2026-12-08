using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SIGEVA_API.Models;
using System.Data;
namespace SIGEVA_API.Controllers;
[ApiController,Route("api/[controller]"),Authorize(Policy="SoloAdministrador")]
public class ConfiguracionGeneralController(IConfiguration config) : ControllerBase {
 private SqlConnection Db()=>new(config.GetConnectionString("DefaultConnection"));
 [HttpGet("Consultar")]
 public IActionResult Consultar(){using var db=Db();return Ok(db.Query<ParametroSistemaModel>("SELECT Clave,Valor,Descripcion FROM dbo.ConfiguracionSistema ORDER BY Clave").ToList());}
 [HttpPut("Guardar")]
 public IActionResult Guardar([FromBody] ParametroSistemaModel modelo){
  if(modelo==null || modelo.Clave!="MinutosBloqueoLogin" || !int.TryParse(modelo.Valor,out var minutos) || minutos<1 || minutos>1440) return BadRequest("MinutosBloqueoLogin debe ser un entero entre 1 y 1440.");
  if(!int.TryParse(User.FindFirst("IdUsuario")?.Value,out var id))return Unauthorized();
  using var db=Db();db.Open();using var tx=db.BeginTransaction();
  db.Execute(@"UPDATE dbo.ConfiguracionSistema SET Valor=@Valor,FechaActualizacion=GETDATE() WHERE Clave=@Clave; IF @@ROWCOUNT=0 INSERT dbo.ConfiguracionSistema(Clave,Valor,Descripcion,FechaActualizacion) VALUES(@Clave,@Valor,'Minutos de bloqueo por intentos fallidos',GETDATE());",new {modelo.Clave,Valor=minutos.ToString()},tx);
  db.Execute("dbo.RegistrarAuditoria",new {IdUsuario=id,Modulo="Configuración general",Accion="Actualizar parámetro",Descripcion="Tiempo de bloqueo configurado",RegistroAfectado=modelo.Clave},tx,commandType:CommandType.StoredProcedure);
  tx.Commit();return Ok(new {Mensaje="Parámetro actualizado."});
 }
}
