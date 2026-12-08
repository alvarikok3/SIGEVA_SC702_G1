
using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using SIGEVA_API.Interfaces;
using SIGEVA_API.Models;

namespace SIGEVA_API.Data
{
    public class AuditoriaData : IAuditoriaData
    {
        private readonly string _connection;

        public AuditoriaData(IConfiguration configuration)
        {
            _connection =
                configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "No se encontró la conexión DefaultConnection.");
        }

        public bool TieneAccesoAuditoria(int idUsuario)
        {
            if (idUsuario != 1)
                return false;

            using var context = new SqlConnection(_connection);

            return context.ExecuteScalar<bool>(
                "dbo.ValidarAccesoAuditoria",
                new { IdUsuario = idUsuario },
                commandType: CommandType.StoredProcedure);
        }

        public IEnumerable<AuditoriaModel> ConsultarAuditoria(
            int idUsuarioSolicitante,
            string? modulo,
            DateTime? fechaInicio,
            DateTime? fechaFin)
        {
            using var context = new SqlConnection(_connection);

            return context.Query<AuditoriaModel>(
                "dbo.ConsultarAuditoriaSistema",
                new
                {
                    IdUsuarioSolicitante = idUsuarioSolicitante,
                    Modulo = modulo,
                    FechaInicio = fechaInicio,
                    FechaFin = fechaFin
                },
                commandType: CommandType.StoredProcedure
            ).ToList();
        }
    }
}
