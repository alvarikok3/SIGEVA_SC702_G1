using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
namespace SIGEVA_Web.Controllers;
public class ConfiguracionGeneralController(IHttpClientFactory factory,IConfiguration config):Controller {
 private string Url=>(config["Valores:UrlApi"]??"https://localhost:7273/api/").TrimEnd('/')+"/ConfiguracionGeneral/";
 private HttpClient Cliente(){var c=factory.CreateClient();c.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",HttpContext.Session.GetString("Token"));return c;}
 [HttpGet]
 public async Task<IActionResult> Index(){
  if(string.IsNullOrWhiteSpace(HttpContext.Session.GetString("Token")))return RedirectToAction("Index","Login");
  if(HttpContext.Session.GetInt32("IdRol")!=1)return StatusCode(403);
  using var c=Cliente();using var r=await c.GetAsync(Url+"Consultar");
  if(r.StatusCode==HttpStatusCode.Unauthorized)return RedirectToAction("Index","Login");
  if(r.StatusCode==HttpStatusCode.Forbidden)return StatusCode(403);
  if(!r.IsSuccessStatusCode)return StatusCode(502,"No se pudo consultar configuración.");
  return View(await r.Content.ReadFromJsonAsync<List<ParametroSistemaViewModel>>()??new());
 }
 [HttpPost,ValidateAntiForgeryToken]
 public async Task<IActionResult> Guardar(ParametroSistemaViewModel m){
  if(HttpContext.Session.GetInt32("IdRol")!=1)return StatusCode(403);
  using var c=Cliente();using var r=await c.PutAsJsonAsync(Url+"Guardar",m);
  TempData["Mensaje"]=r.IsSuccessStatusCode?"Configuración actualizada.":await r.Content.ReadAsStringAsync();
  TempData["Tipo"]=r.IsSuccessStatusCode?"success":"danger";
  return RedirectToAction("Index");
 }
}
