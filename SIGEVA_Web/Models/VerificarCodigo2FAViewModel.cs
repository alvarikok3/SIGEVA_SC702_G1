using System.ComponentModel.DataAnnotations;
namespace SIGEVA_Web.Models
{
    public class VerificarCodigo2FAViewModel
    {
        [Required(ErrorMessage = "Ingrese el código recibido por correo.")]
        [RegularExpression(@"^[0-9]{6}$", ErrorMessage = "El código debe contener seis dígitos.")]
        public string Codigo { get; set; } = string.Empty;
    }
}
