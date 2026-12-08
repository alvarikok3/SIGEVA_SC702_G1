
using System.ComponentModel.DataAnnotations;

namespace SIGEVA_API.Models;

public class CrearPromocionRequest
{
    [Required]
    [StringLength(150)]
    public string Nombre { get; set; } = "";

    [Range(0.01, 100.0,
        ErrorMessage = "El descuento debe estar entre 0,01% y 100%.")]
    public decimal PorcentajeDescuento { get; set; }

    [Required]
    public DateTime FechaInicio { get; set; }

    [Required]
    public DateTime FechaFin { get; set; }

    [MinLength(1)]
    public List<int> IdProductos { get; set; } = new();
}
