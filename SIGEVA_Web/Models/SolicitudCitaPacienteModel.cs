
using System;
using System.ComponentModel.DataAnnotations;

namespace SIGEVA_Web.Models
{
    public class SolicitudCitaPacienteModel
    {
        [Required(ErrorMessage = "Debe seleccionar un médico.")]
        [Range(1, int.MaxValue,
            ErrorMessage = "Debe seleccionar un médico.")]
        public int IdMedico { get; set; }

        [Required(ErrorMessage = "Debe seleccionar una fecha y hora.")]
        public DateTime FechaHora { get; set; }

        [StringLength(500,
            ErrorMessage = "Máximo 500 caracteres.")]
        public string? Observaciones { get; set; }
    }
}
