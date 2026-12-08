using System.ComponentModel.DataAnnotations;
namespace SIGEVA_Web.Models;
public class ArchivoS4 {public int IdArchivo{get;set;} public string NombreOriginal{get;set;}="";public string TipoMime{get;set;}="";public long TamanoBytes{get;set;}public string? Categoria{get;set;}public string? Descripcion{get;set;}public int Version{get;set;}public DateTime FechaRegistro{get;set;}}
public class ZonaS4 {public int IdZona{get;set;}[Required,StringLength(100)]public string NombreZona{get;set;}="";[Range(0,9999999999.99)]public decimal CostoEntrega{get;set;}public bool Estado{get;set;}}
public class DashboardS4 {public decimal Ventas{get;set;}public int Pagos{get;set;}public decimal Ticket{get;set;}public int StockBajo{get;set;}public List<PatronS4> Patrones{get;set;}=new();}
public class PatronS4 {public string Tipo{get;set;}="";public int Periodo{get;set;}public int Cantidad{get;set;}public decimal Total{get;set;}}
