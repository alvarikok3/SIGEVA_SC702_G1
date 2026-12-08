namespace SIGEVA_Web.Models;
public class ReporteVentasModel
{
    public int CantidadVentas { get; set; }
    public decimal MontoAcumulado { get; set; }
    public List<ReporteProductoModel> Productos { get; set; } = new();
}
public class ReporteProductoModel
{
    public int IdProducto { get; set; }
    public int CantidadVendida { get; set; }
    public decimal TotalGenerado { get; set; }
}
