
namespace SIGEVA_API.Models
{
    public class AuditoriaModel
    {
        public int IdAuditoria { get; set; }

        public int? IdUsuario { get; set; }

        public string? NombreUsuario { get; set; }

        public string Modulo { get; set; } = string.Empty;

        public string Accion { get; set; } = string.Empty;

        public string? Descripcion { get; set; }

        public string? RegistroAfectado { get; set; }

        public DateTime Fecha { get; set; }
    }
}
