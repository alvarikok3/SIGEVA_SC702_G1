
using System.ComponentModel.DataAnnotations;

namespace SIGEVA_API.Models
{
    public class ActualizarEstadoOrdenServicioModel
    {
        [Required(ErrorMessage = "Debe indicar el servicio médico.")]
        [Range(1, int.MaxValue,
            ErrorMessage = "El servicio médico no es válido.")]
        public int? IdServicio { get; set; }

        [Required(ErrorMessage = "Debe seleccionar un estado válido.")]
        public bool? Estado { get; set; }

        [Required(ErrorMessage = "Debe indicar el orden.")]
        [Range(1, int.MaxValue,
            ErrorMessage = "El orden debe ser mayor que cero.")]
        public int? Orden { get; set; }
    }
}
