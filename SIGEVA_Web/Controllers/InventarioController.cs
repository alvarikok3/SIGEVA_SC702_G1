using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
namespace SIGEVA_Web.Controllers;
public class InventarioController(IHttpClientFactory factory,IConfiguration config):Controller {
 private string Url => (config["Valores:UrlApi"] ?? "https://localhost:7273/api/").TrimEnd('/')+"/Inventario/";
 private HttpClient Cliente(){var c=factory.CreateClient();c.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",HttpContext.Session.GetString("Token"));return c;}
 [HttpGet]
 public async Task<IActionResult> Index(string? buscar){
  if(string.IsNullOrWhiteSpace(HttpContext.Session.GetString("Token")))return RedirectToAction("Index","Login");
  if(HttpContext.Session.GetInt32("IdRol") is not (1 or 3))return StatusCode(403);
  ViewBag.Buscar=buscar;ViewBag.EsAdministrador=HttpContext.Session.GetInt32("IdRol")==1;
  using var c=Cliente();using var r=await c.GetAsync(Url+"Consultar"+(string.IsNullOrWhiteSpace(buscar)?"":"?buscar="+Uri.EscapeDataString(buscar)));
  if(r.StatusCode==HttpStatusCode.Unauthorized)return RedirectToAction("Index","Login");
  if(r.StatusCode==HttpStatusCode.Forbidden)return StatusCode(403);
  if(!r.IsSuccessStatusCode)return StatusCode(502,"No se pudo consultar inventario; revise la migración SQL.");
  return View(await r.Content.ReadFromJsonAsync<List<InventarioViewModel>>()??new());
 }
 [HttpPost,ValidateAntiForgeryToken]
 public async Task<IActionResult> Movimiento(MovimientoInventarioInput m){
  if(HttpContext.Session.GetInt32("IdRol")!=1)return StatusCode(403);
  using var c=Cliente();using var r=await c.PostAsJsonAsync(Url+"Movimiento",m);
  TempData["Mensaje"]=r.IsSuccessStatusCode?"Movimiento registrado correctamente.":await r.Content.ReadAsStringAsync();
  TempData["Tipo"]=r.IsSuccessStatusCode?"success":"danger";
  return RedirectToAction("Index");
 }
 [HttpPost,ValidateAntiForgeryToken]
 public async Task<IActionResult> Minimo(MinimoInventarioInput m){
  if(HttpContext.Session.GetInt32("IdRol")!=1)return StatusCode(403);
  using var c=Cliente();using var r=await c.PutAsJsonAsync(Url+"Minimo",m);
  TempData["Mensaje"]=r.IsSuccessStatusCode?"Nivel mínimo actualizado.":await r.Content.ReadAsStringAsync();
  TempData["Tipo"]=r.IsSuccessStatusCode?"success":"danger";
  return RedirectToAction("Index");
 }
}
