
using SIGEVA_API.Models;

namespace SIGEVA_API.Interfaces
{
    public interface IAuditoriaData
    {
        bool TieneAccesoAuditoria(int idUsuario);

        IEnumerable<AuditoriaModel> ConsultarAuditoria(
            int idUsuarioSolicitante,
            string? modulo,
            DateTime? fechaInicio,
            DateTime? fechaFin);
    }
}
