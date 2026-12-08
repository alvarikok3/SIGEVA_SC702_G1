using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
namespace SIGEVA_API.Controllers;
[ApiController,Route("api/Sprint4/Analitica"),Authorize(Policy="SoloAdministrador")]
public class AnaliticaSprint4Controller(IConfiguration config):ControllerBase {
 [HttpGet] public async Task<IActionResult> Consultar(DateTime? inicio,DateTime? fin){if(inicio?.Date>fin?.Date||fin?.Date==DateTime.MaxValue.Date)return BadRequest();await using var db=new SqlConnection(config.GetConnectionString("DefaultConnection"));var args=new{inicio=inicio?.Date,fin=fin?.Date.AddDays(1)};const string filtro=" FROM dbo.Pagos WHERE LTRIM(RTRIM(EstadoPago))='Pagado' AND FechaPago IS NOT NULL AND (@inicio IS NULL OR FechaPago>=@inicio) AND (@fin IS NULL OR FechaPago<@fin)";var resumen=await db.QuerySingleAsync<Resumen>("SELECT COALESCE(SUM(Monto),0) Ventas,COUNT(*) Pagos,COALESCE(AVG(Monto),0) Ticket"+filtro,args);var stock=await db.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.Inventario WHERE CantidadActual<=StockMinimo");var patrones=new List<Patron>();foreach(var (tipo,expr) in new[]{("Día de semana (lunes=1)","((DATEDIFF(day,'19000101',FechaPago)%7+7)%7)+1"),("Hora","DATEPART(hour,FechaPago)"),("Mes","DATEPART(month,FechaPago)")}){patrones.AddRange(await db.QueryAsync<Patron>($"SELECT '{tipo}' Tipo,{expr} Periodo,COUNT(*) Cantidad,SUM(Monto) Total"+filtro+$" GROUP BY {expr} ORDER BY {expr}",args));}return Ok(new{resumen.Ventas,resumen.Pagos,resumen.Ticket,StockBajo=stock,Patrones=patrones});}
 public class Resumen{public decimal Ventas{get;set;}public int Pagos{get;set;}public decimal Ticket{get;set;}}
 public class Patron{public string Tipo{get;set;}="";public int Periodo{get;set;}public int Cantidad{get;set;}public decimal Total{get;set;}}
}
