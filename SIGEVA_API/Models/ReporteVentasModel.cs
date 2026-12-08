namespace SIGEVA_API.Models;
public class ResumenVentasModel { public int CantidadVentas {get;set;} public decimal MontoAcumulado {get;set;} }
public class DetalleVentaProductoModel { public int IdProducto {get;set;} public int CantidadVendida {get;set;} public decimal TotalGenerado {get;set;} }
