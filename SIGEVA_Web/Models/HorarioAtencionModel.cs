namespace SIGEVA_Web.Models;
public class HorarioAtencionModel {
 public byte DiaSemana {get;set;}
 public bool Habilitado {get;set;}
 public TimeSpan? HoraInicio {get;set;}
 public TimeSpan? HoraFin {get;set;}
}
public class HorarioAtencionVistaModel {
 public List<HorarioAtencionModel> Dias {get;set;}=new();
}
