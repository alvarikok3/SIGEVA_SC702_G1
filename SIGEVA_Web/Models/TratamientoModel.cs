namespace SIGEVA_Web.Models;
public class TratamientoModel
{
 public int IdTratamiento {get;set;}
 public int IdPaciente {get;set;}
 public int IdUsuario {get;set;}
 public string? NombrePaciente {get;set;}
 public string? NombreMedico {get;set;}
 public DateTime FechaInicio {get;set;}
 public DateTime? FechaFin {get;set;}
 public string Descripcion {get;set;} = "";
 public string Estado {get;set;} = "Activo";
 public DateTime FechaRegistro {get;set;}
}
