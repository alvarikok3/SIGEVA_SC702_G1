
using System.ComponentModel.DataAnnotations;

namespace SIGEVA_API.Models;

public class ActualizarPromocionRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100)]
    public string Nombre { get; set; } = "";

    [StringLength(500)]
    public string? Descripcion { get; set; }

    [Required]
    [StringLength(50)]
    public string TipoDescuento { get; set; } = "Porcentaje";

    [Range(0.01, 999999)]
    public decimal ValorDescuento { get; set; }

    [Required]
    public DateTime FechaInicio { get; set; }

    [Required]
    public DateTime FechaFin { get; set; }
}
