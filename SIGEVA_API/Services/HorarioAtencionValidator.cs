using Dapper;
using Microsoft.Data.SqlClient;
namespace SIGEVA_API.Services;
public static class HorarioAtencionValidator {
 // 1=lunes ... 7=domingo. El fin es exclusivo.
 public static bool EstaDisponible(SqlConnection db,DateTime fechaHora){
  int dia=((int)fechaHora.DayOfWeek+6)%7+1;
  return db.ExecuteScalar<int>("""
   SELECT COUNT(1) FROM dbo.HorarioAtencion
   WHERE DiaSemana=@Dia AND Habilitado=1
    AND CAST(@Hora AS time)>=HoraInicio AND CAST(@Hora AS time)<HoraFin
   """,new {Dia=dia,Hora=fechaHora.TimeOfDay})>0;
 }
}
