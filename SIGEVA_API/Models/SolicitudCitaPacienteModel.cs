
using System;
using System.ComponentModel.DataAnnotations;

namespace SIGEVA_API.Models
{
    public class SolicitudCitaPacienteModel
    {
        [Required(ErrorMessage = "Debe seleccionar un médico.")]
        [Range(1, int.MaxValue,
            ErrorMessage = "Debe seleccionar un médico válido.")]
        public int IdMedico { get; set; }

        [Required(ErrorMessage = "Debe seleccionar una fecha y hora.")]
        public DateTime FechaHora { get; set; }

        [StringLength(500,
            ErrorMessage = "El motivo no puede superar 500 caracteres.")]
        public string? Observaciones { get; set; }
    }
}
