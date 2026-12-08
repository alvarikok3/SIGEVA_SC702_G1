using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SIGEVA_API.Models;
using System.Data;
namespace SIGEVA_API.Controllers;
[ApiController,Route("api/[controller]"),Authorize(Policy="SoloAdministrador")]
public class HorarioAtencionController(IConfiguration config):ControllerBase {
 [HttpGet("Consultar")]
 public IActionResult Consultar(){using var db=new SqlConnection(config.GetConnectionString("DefaultConnection"));return Ok(db.Query<HorarioAtencionModel>("SELECT DiaSemana,Habilitado,HoraInicio,HoraFin FROM dbo.HorarioAtencion ORDER BY DiaSemana").ToList());}
 [HttpPut("Guardar")]
 public IActionResult Guardar([FromBody] List<HorarioAtencionModel> dias){
  if(dias==null||dias.Count!=7||dias.Select(d=>d.DiaSemana).Distinct().Count()!=7||dias.Any(d=>d.DiaSemana<1||d.DiaSemana>7||d.Habilitado&&(!d.HoraInicio.HasValue||!d.HoraFin.HasValue||d.HoraInicio>=d.HoraFin)))return BadRequest("Configure los siete días con horarios válidos.");
  if(!int.TryParse(User.FindFirst("IdUsuario")?.Value,out var usuario))return Unauthorized();
  using var db=new SqlConnection(config.GetConnectionString("DefaultConnection"));db.Open();using var tx=db.BeginTransaction();
  foreach(var dia in dias){db.Execute("UPDATE dbo.HorarioAtencion SET Habilitado=@Habilitado,HoraInicio=@HoraInicio,HoraFin=@HoraFin WHERE DiaSemana=@DiaSemana",dia,tx);}
  db.Execute("dbo.RegistrarAuditoria",new {IdUsuario=usuario,Modulo="Horarios de atención",Accion="Actualizar horarios",Descripcion="Configuración semanal de atención actualizada",RegistroAfectado=(string?)null},tx,commandType:CommandType.StoredProcedure);
  tx.Commit();return Ok(new {Mensaje="Horarios actualizados correctamente."});
 }
}
