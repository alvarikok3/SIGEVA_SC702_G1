using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace SIGEVA_Web.Controllers;
public class TratamientoController(IHttpClientFactory http,IConfiguration config) : Controller
{
 private string Base => config["Valores:UrlApi"] + "Tratamiento/";
 private HttpClient Cliente()
 {
  var c=http.CreateClient(); var token=HttpContext.Session.GetString("Token");
  if(!string.IsNullOrEmpty(token)) c.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
  return c;
 }
 private IActionResult? Acceso()
 {
  if(string.IsNullOrEmpty(HttpContext.Session.GetString("Token"))) return RedirectToAction("Index","Login");
  var rol=HttpContext.Session.GetInt32("IdRol");
  return rol==1 || rol==3 ? null : StatusCode(403,"Permisos insuficientes.");
 }
 [HttpGet]
 public async Task<IActionResult> Index(int? idPaciente,string? estado,string? texto)
 {
  var acceso=Acceso(); if(acceso!=null)return acceso;
  using var c=Cliente();
  var q=new List<string>(); if(idPaciente.HasValue)q.Add("idPaciente="+idPaciente);
  if(!string.IsNullOrWhiteSpace(estado))q.Add("estado="+Uri.EscapeDataString(estado));
  if(!string.IsNullOrWhiteSpace(texto))q.Add("texto="+Uri.EscapeDataString(texto));
  var r=await c.GetAsync(Base+"Consultar"+(q.Count>0?"?"+string.Join("&",q):""));
  if(r.StatusCode==HttpStatusCode.Unauthorized)return RedirectToAction("Index","Login");
  if(r.StatusCode==HttpStatusCode.Forbidden)return StatusCode(403);
  if(!r.IsSuccessStatusCode){TempData["Mensaje"]="No se pudo consultar tratamientos.";return View(new List<TratamientoModel>());}
  ViewBag.IdPaciente=idPaciente;ViewBag.Estado=estado;ViewBag.Texto=texto;
  return View(await r.Content.ReadFromJsonAsync<List<TratamientoModel>>()??new());
 }
 [HttpGet]
 public IActionResult Registrar(){var a=Acceso();return a??View(new TratamientoModel{FechaInicio=DateTime.Now});}
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> Registrar(TratamientoModel m)
 {
  var a=Acceso();if(a!=null)return a;
  if(m.IdPaciente<=0 || m.FechaInicio==default || string.IsNullOrWhiteSpace(m.Descripcion) || m.FechaFin<m.FechaInicio)
   ModelState.AddModelError("","Paciente, fecha y descripción son obligatorios; revise las fechas.");
  if(!ModelState.IsValid)return View(m);
  using var c=Cliente();var r=await c.PostAsJsonAsync(Base+"Registrar",m);
  if(r.IsSuccessStatusCode){TempData["Mensaje"]="Tratamiento registrado.";return RedirectToAction("Index");}
  ModelState.AddModelError("",await r.Content.ReadAsStringAsync());return View(m);
 }
 [HttpGet]
 public async Task<IActionResult> Editar(int id)
 {
  var a=Acceso();if(a!=null)return a;
  using var c=Cliente();var r=await c.GetAsync(Base+"Consultar/"+id);
  if(r.StatusCode==HttpStatusCode.NotFound)return NotFound("Tratamiento no encontrado.");
  if(!r.IsSuccessStatusCode)return StatusCode((int)r.StatusCode);
  return View(await r.Content.ReadFromJsonAsync<TratamientoModel>());
 }
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> Editar(TratamientoModel m)
 {
  var a=Acceso();if(a!=null)return a;
  if(m.IdTratamiento<=0 || m.FechaInicio==default || string.IsNullOrWhiteSpace(m.Descripcion) || m.FechaFin<m.FechaInicio)
   ModelState.AddModelError("","Complete los campos obligatorios y revise las fechas.");
  if(!ModelState.IsValid)return View(m);
  using var c=Cliente();var r=await c.PutAsJsonAsync(Base+"Actualizar/"+m.IdTratamiento,m);
  if(r.IsSuccessStatusCode){TempData["Mensaje"]="Tratamiento actualizado.";return RedirectToAction("Index");}
  if(r.StatusCode==HttpStatusCode.NotFound)return NotFound("Tratamiento no disponible.");
  ModelState.AddModelError("",await r.Content.ReadAsStringAsync());return View(m);
 }
 [HttpPost][ValidateAntiForgeryToken]
 public async Task<IActionResult> Desactivar(int id)
 {
  var a=Acceso();if(a!=null)return a;
  using var c=Cliente();var r=await c.PostAsync(Base+"Desactivar/"+id,null);
  TempData["Mensaje"]=r.IsSuccessStatusCode?"Tratamiento desactivado; historial conservado.":await r.Content.ReadAsStringAsync();
  return RedirectToAction("Index");
 }
}
