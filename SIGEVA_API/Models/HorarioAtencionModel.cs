using System.ComponentModel.DataAnnotations;
namespace SIGEVA_API.Models;
public class HorarioAtencionModel {
 [Range(1,7)] public byte DiaSemana {get;set;}
 public bool Habilitado {get;set;}
 public TimeSpan? HoraInicio {get;set;}
 public TimeSpan? HoraFin {get;set;}
}
