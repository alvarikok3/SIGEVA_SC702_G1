using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
namespace SIGEVA_Web.Controllers;
public class HorarioAtencionController(IHttpClientFactory factory,IConfiguration config):Controller {
 private string Url=>(config["Valores:UrlApi"]??"https://localhost:7273/api/").TrimEnd('/')+"/HorarioAtencion/";
 private HttpClient Client(){var c=factory.CreateClient();c.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",HttpContext.Session.GetString("Token"));return c;}
 private IActionResult? Validar(){if(string.IsNullOrWhiteSpace(HttpContext.Session.GetString("Token")))return RedirectToAction("Index","Login");if(HttpContext.Session.GetInt32("IdRol")!=1)return StatusCode(403);return null;}
 [HttpGet]
 public async Task<IActionResult> Index(){var r=Validar();if(r!=null)return r;using var c=Client();try{using var response=await c.GetAsync(Url+"Consultar");if(response.StatusCode==HttpStatusCode.Unauthorized)return RedirectToAction("Index","Login");if(response.StatusCode==HttpStatusCode.Forbidden)return StatusCode(403);if(!response.IsSuccessStatusCode)return StatusCode(502,"No fue posible consultar horarios. Verifique que ejecutó HorarioAtencion.sql.");return View(new HorarioAtencionVistaModel{Dias=await response.Content.ReadFromJsonAsync<List<HorarioAtencionModel>>()??new()});}catch(HttpRequestException){return StatusCode(502,"No fue posible conectar con la API.");}}
 [HttpPost,ValidateAntiForgeryToken]
 public async Task<IActionResult> Index(HorarioAtencionVistaModel model){var r=Validar();if(r!=null)return r;
  if(model.Dias.Count!=7){ModelState.AddModelError("","Debe configurar los siete días.");return View(model);}
  using var c=Client();try{using var response=await c.PutAsJsonAsync(Url+"Guardar",model.Dias);if(response.IsSuccessStatusCode){TempData["Mensaje"]="Horario actualizado correctamente.";return RedirectToAction(nameof(Index));}if(response.StatusCode==HttpStatusCode.Unauthorized)return RedirectToAction("Index","Login");if(response.StatusCode==HttpStatusCode.Forbidden)return StatusCode(403);ModelState.AddModelError("","No se pudieron guardar los horarios. Verifique las horas de inicio y fin.");return View(model);}catch(HttpRequestException){ModelState.AddModelError("","No fue posible conectar con la API.");return View(model);}}
}
