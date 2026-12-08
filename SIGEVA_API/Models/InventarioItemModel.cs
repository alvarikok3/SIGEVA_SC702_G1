namespace SIGEVA_API.Models;
public class InventarioItemModel { public int IdProducto {get;set;} public string Producto {get;set;} = ""; public int CantidadActual {get;set;} public int StockMinimo {get;set;} public bool BajoMinimo => CantidadActual <= StockMinimo; }
public class MovimientoInventarioModel { public int IdProducto {get;set;} public string TipoMovimiento {get;set;} = ""; public int Cantidad {get;set;} public string? Observacion {get;set;} }
public class MinimoInventarioModel { public int IdProducto {get;set;} public int StockMinimo {get;set;} }
