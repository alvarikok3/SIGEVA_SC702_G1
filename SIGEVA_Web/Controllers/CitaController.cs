using Microsoft.AspNetCore.Mvc;
using SIGEVA_Web.Models;
using System.Net;
using System.Net.Http.Headers;

namespace SIGEVA_Web.Controllers
{
    public class CitaController(
        IHttpClientFactory _http,
        IConfiguration _config) : Controller
    {
        private HttpClient CrearCliente()
        {
            var client = _http.CreateClient();
            var token = HttpContext.Session.GetString("Token");
            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        private bool EsAdministrador()
        {
            var token = HttpContext.Session.GetString("Token");
            var idRol = HttpContext.Session.GetInt32("IdRol");

            return !string.IsNullOrWhiteSpace(token)
                   && idRol == 1;
        }

        private IActionResult? ValidarAccesoAdministrativo()
        {
            var token = HttpContext.Session.GetString("Token");

            if (string.IsNullOrWhiteSpace(token))
            {
                return RedirectToAction("Index", "Login");
            }

            if (!EsAdministrador())
            {
                return StatusCode(
                    403,
                    "No tiene permisos para programar citas médicas.");
            }

            return null;
        }

        private void CargarListas()
        {
            using var client = CrearCliente();

            var pacientesResp = client.GetAsync(_config["Valores:UrlApi"] + "Paciente/ConsultarPacientes").Result;
            if (pacientesResp.StatusCode == HttpStatusCode.OK)
            {
                var pacientes = pacientesResp.Content.ReadFromJsonAsync<List<PacienteModel>>().Result ?? new();
                ViewBag.Pacientes = pacientes.Where(p => p.Estado).ToList();
            }
            else
            {
                ViewBag.Pacientes = new List<PacienteModel>();
            }

            var usuariosResp = client.GetAsync(_config["Valores:UrlApi"] + "Usuario/ConsultarUsuarios").Result;
            if (usuariosResp.StatusCode == HttpStatusCode.OK)
            {
                var usuarios = usuariosResp.Content.ReadFromJsonAsync<List<UsuarioListaModel>>().Result ?? new();
                ViewBag.Medicos = usuarios.Where(u => u.Estado).ToList();
            }
            else
            {
                ViewBag.Medicos = new List<UsuarioListaModel>();
            }
        }

        #region Consulta


        [HttpGet]
        public IActionResult Index()
        {
            var token = HttpContext.Session.GetString("Token");
            var idRol = HttpContext.Session.GetInt32("IdRol");

            if (string.IsNullOrWhiteSpace(token))
            {
                return RedirectToAction("Index", "Login");
            }

            // Si es médico, dirigirlo a su propia agenda.
            if (idRol == 3)
            {
                return RedirectToAction(
                    nameof(ConsultarCitasFiltradas));
            }

            // Solo el administrador puede consultar
            // el listado general de citas.
            if (idRol != 1)
            {
                return StatusCode(
                    403,
                    "No tiene permisos para consultar las citas.");
            }

            // Código original de Index().
            using var client = CrearCliente();

            var response = client.GetAsync(
                _config["Valores:UrlApi"] +
                "Cita/ConsultarCitas").Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var datos = response.Content
                    .ReadFromJsonAsync<List<CitaModel>>().Result;

                CargarListas();

                return View(datos);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            throw new Exception(
                "Ocurrió un error al consultar las citas.");
        }


        [HttpGet]
        public IActionResult ConsultarCitasFiltradas(
            DateTime? fecha,
            int? idUsuario,
            int? idPaciente)
        {
            // 1. Verificar que exista una sesión administrativa.
            var token = HttpContext.Session.GetString("Token");
            var idRol = HttpContext.Session.GetInt32("IdRol");

            if (string.IsNullOrWhiteSpace(token))
            {
                return RedirectToAction("Index", "Login");
            }


            if (idRol != 1 && idRol != 3)
            {
                return StatusCode(
                    403,
                    "No tiene permisos para consultar esta agenda.");
            }

            // El médico consulta únicamente su agenda.
            // La API determina su IdUsuario desde el JWT.
            if (idRol == 3)
            {
                idUsuario = null;
            }


            // 2. Validar los filtros recibidos.
            if (idUsuario.HasValue && idUsuario.Value <= 0)
            {
                return BadRequest("El médico seleccionado no es válido.");
            }

            if (idPaciente.HasValue && idPaciente.Value <= 0)
            {
                return BadRequest("El paciente seleccionado no es válido.");
            }

            // 3. Construir la dirección de la API.
            var urlApi = _config["Valores:UrlApi"]
                + "Cita/ConsultarCitasFiltradas";

            var filtros = new List<string>();

            if (fecha.HasValue)
            {
                filtros.Add(
                    "fecha=" + fecha.Value.ToString("yyyy-MM-dd"));
            }

            if (idUsuario.HasValue)
            {
                filtros.Add("idUsuario=" + idUsuario.Value);
            }

            if (idPaciente.HasValue)
            {
                filtros.Add("idPaciente=" + idPaciente.Value);
            }

            if (filtros.Count > 0)
            {
                urlApi += "?" + string.Join("&", filtros);
            }

            // 4. Consultar la API utilizando el JWT de la sesión.
            using var client = CrearCliente();

            var response = client.GetAsync(urlApi).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var citas = response.Content
                    .ReadFromJsonAsync<List<CitaModel>>().Result
                    ?? new List<CitaModel>();

                // 5. Cargar pacientes y médicos para los filtros.
                CargarListas();

                // 6. Conservar los filtros seleccionados.
                ViewBag.FechaFiltro = fecha;
                ViewBag.IdUsuarioFiltro = idUsuario;
                ViewBag.IdPacienteFiltro = idPaciente;

                return View("Index", citas);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                return StatusCode(
                    403,
                    "No tiene permisos para consultar las citas.");
            }

            throw new Exception(
                "Ocurrió un error al consultar las citas filtradas.");
        }

        #endregion

        #region Registrar

        [HttpGet]
        public IActionResult Registrar()
        {
            CargarListas();
            return View(new CitaModel { FechaHora = DateTime.Now.AddHours(1), EstadoCita = "Programada" });
        }

        [HttpPost]
        public IActionResult Registrar(CitaModel model)
        {
            if (model.IdPaciente <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.IdPaciente),
                    "Debe seleccionar un paciente.");
            }

            if (model.IdUsuario <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.IdUsuario),
                    "Debe seleccionar un médico o responsable.");
            }

            if (model.FechaHora <= DateTime.Now)
            {
                ModelState.AddModelError(
                    nameof(model.FechaHora),
                    "Seleccione una fecha y hora futuras.");
            }

            if (!ModelState.IsValid)
            {
                CargarListas();
                return View(model);
            }
            using var client = CrearCliente();
            var urlApi = _config["Valores:UrlApi"] + "Cita/RegistrarCita";
            var response = client.PostAsJsonAsync(urlApi, model).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                return RedirectToAction("Index");
            }
            else if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                ViewBag.Mensaje = response.Content.ReadAsStringAsync().Result;
                ViewBag.Tipo = "danger";
                CargarListas();
                return View(model);
            }
            else if (response.StatusCode == HttpStatusCode.Conflict)
            {
                ViewBag.Mensaje =
                    "El horario seleccionado no está disponible. " +
                    "Seleccione otra fecha u hora.";

                ViewBag.Tipo = "warning";
                CargarListas();
                return View(model);
            }
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            throw new Exception("Ocurrió un error al registrar la cita.");
        }

        #endregion

        #region Editar

        [HttpGet]
        public IActionResult Editar(int id)
        {
            using var client = CrearCliente();
            var urlApi = _config["Valores:UrlApi"] + "Cita/ConsultarCitaPorId/" + id;
            var response = client.GetAsync(urlApi).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var datos = response.Content.ReadFromJsonAsync<CitaModel>().Result;
                CargarListas();
                return View(datos);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            throw new Exception("Ocurrió un error al consultar la cita.");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Editar(CitaModel model)
        {
            using var client = CrearCliente();

            var urlApi = _config["Valores:UrlApi"]
                + "Cita/ActualizarCita";

            var response = client.PutAsJsonAsync(urlApi, model).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                TempData["Mensaje"] =
                    "Cita médica actualizada correctamente.";

                TempData["Tipo"] = "success";

                return RedirectToAction("Index");
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                return StatusCode(
                    403,
                    "No tiene permisos para editar citas médicas.");
            }

            // Obtener el mensaje real devuelto por la API.
            var detalleError = response.Content
                .ReadAsStringAsync().Result;

            ViewBag.Mensaje =
                $"Error HTTP {(int)response.StatusCode} " +
                $"({response.StatusCode}). " +
                $"Detalle: {detalleError}";

            ViewBag.Tipo = "danger";

            CargarListas();

            return View(model);
        }


        #endregion

        #region Estado


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CambiarEstado(int id, string estado)
        {
            // 1. Verificar permisos administrativos.
            var acceso = ValidarAccesoAdministrativo();

            if (acceso != null)
            {
                return acceso;
            }

            // 2. Validar los datos recibidos.
            if (id <= 0)
            {
                TempData["Mensaje"] = "La cita seleccionada no es válida.";
                TempData["Tipo"] = "danger";

                return RedirectToAction("Index");
            }

            if (estado != "Confirmada" && estado != "Cancelada")
            {
                TempData["Mensaje"] =
                    "Estado inválido. Solo se permite confirmar o cancelar citas.";

                TempData["Tipo"] = "danger";

                return RedirectToAction("Index");
            }

            // 3. Preparar la petición a la API.
            using var client = CrearCliente();

            var urlApi = _config["Valores:UrlApi"]
                + $"Cita/ActualizarEstadoCitaAdministrativa/{id}/{estado}";

            var response = client.PutAsync(urlApi, null).Result;

            // 4. Interpretar la respuesta.
            if (response.StatusCode == HttpStatusCode.OK)
            {
                TempData["Mensaje"] = estado == "Cancelada"
                    ? "Cita cancelada correctamente. El horario quedó disponible y la acción fue auditada."
                    : "Cita confirmada correctamente y registrada en auditoría.";

                TempData["Tipo"] = "success";
            }
            else if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                TempData["Mensaje"] =
                    response.Content.ReadAsStringAsync().Result;

                TempData["Tipo"] = "danger";
            }
            else if (response.StatusCode == HttpStatusCode.Conflict)
            {
                TempData["Mensaje"] =
                    "No se permite realizar este cambio de estado.";

                TempData["Tipo"] = "warning";
            }
            else if (response.StatusCode == HttpStatusCode.NotFound)
            {
                TempData["Mensaje"] =
                    "La cita médica no existe.";

                TempData["Tipo"] = "danger";
            }
            else if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                return StatusCode(
                    403,
                    "No tiene permisos para modificar citas médicas.");
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }
            else
            {
                TempData["Mensaje"] =
                    "Ocurrió un error al actualizar el estado de la cita.";

                TempData["Tipo"] = "danger";
            }

            // 5. Volver al listado actualizado.
            return RedirectToAction("Index");
        }

        #endregion

        #region Reporte

        [HttpGet]
        public IActionResult Reporte()
        {
            var filtro = new ReporteCitasFiltroModel
            {
                FechaInicio = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1),
                FechaFin = DateTime.Today
            };
            return View(filtro);
        }

        [HttpPost]
        public IActionResult Reporte(ReporteCitasFiltroModel filtro)
        {
            using var client = CrearCliente();
            var urlApi = _config["Valores:UrlApi"] + "Cita/ReporteCitas";
            var response = client.PostAsJsonAsync(urlApi, new
            {
                filtro.FechaInicio,
                filtro.FechaFin,
                filtro.EstadoCita
            }).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                filtro.Resultados = response.Content.ReadFromJsonAsync<List<CitaModel>>().Result ?? new();
                return View(filtro);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            throw new Exception("Ocurrió un error al generar el reporte de citas.");
        }

        #endregion

        #region Calendario

        [HttpGet]
        public IActionResult Calendario(DateTime? fecha)
        {
            var dia = (fecha ?? DateTime.Today).Date;

            using var client = CrearCliente();
            var urlApi = _config["Valores:UrlApi"] + "Cita/ConsultarCitasPorFecha?fecha=" + dia.ToString("yyyy-MM-dd");
            var response = client.GetAsync(urlApi).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var datos = response.Content.ReadFromJsonAsync<List<CitaModel>>().Result;
                ViewBag.Fecha = dia;
                return View(datos);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            throw new Exception("Ocurrió un error al consultar el calendario de citas.");
        }



        [HttpGet]
        public IActionResult ProgramarCitaAdministrativa()
        {
            var acceso = ValidarAccesoAdministrativo();

            if (acceso != null)
            {
                return acceso;
            }

            CargarListas();

            return View("Registrar", new CitaModel
            {
                FechaHora = DateTime.Now.AddHours(1),
                EstadoCita = "Programada"
            });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ProgramarCitaAdministrativa(CitaModel model)
        {

            var acceso = ValidarAccesoAdministrativo();

            if (acceso != null)
            {
                return acceso;
            }

            if (model.IdPaciente <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.IdPaciente),
                    "Debe seleccionar un paciente.");
            }

            if (model.IdUsuario <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.IdUsuario),
                    "Debe seleccionar un médico.");
            }

            if (model.FechaHora <= DateTime.Now)
            {
                ModelState.AddModelError(
                    nameof(model.FechaHora),
                    "Seleccione una fecha y hora futuras.");
            }

            if (!ModelState.IsValid)
            {
                CargarListas();
                return View("Registrar", model);
            }

            using var client = CrearCliente();

            var urlApi = _config["Valores:UrlApi"]
                + "Cita/ProgramarCitaAdministrativa";

            var response = client.PostAsJsonAsync(urlApi, model).Result;

            if (response.StatusCode == HttpStatusCode.OK)
            {
                TempData["Mensaje"] =
                    "Cita programada y registrada en auditoría correctamente.";
                TempData["Tipo"] = "success";

                return RedirectToAction("Calendario",
                    new { fecha = model.FechaHora.ToString("yyyy-MM-dd") });
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                ViewBag.Mensaje =
                    "El médico ya tiene una cita en ese horario.";
                ViewBag.Tipo = "warning";

                CargarListas();
                return View("Registrar", model);
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                ViewBag.Mensaje =
                    response.Content.ReadAsStringAsync().Result;
                ViewBag.Tipo = "danger";

                CargarListas();
                return View("Registrar", model);
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                return StatusCode(403,
                    "No tiene permisos para programar citas.");
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToAction("Index", "Login");
            }

            throw new Exception(
                "Ocurrió un error al programar la cita.");
        }

        #endregion

        // HU-CIT-001: Solicitud de citas por pacientes.

        [HttpGet]
        public IActionResult SolicitarCita()
        {
            var token = HttpContext.Session.GetString("Token");

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Index", "Login");

            if (HttpContext.Session.GetInt32("IdRol") != 2)
                return StatusCode(403,
                    "Esta función es exclusiva de pacientes.");

            using var client = CrearCliente();

            var response = client.GetAsync(
                _config["Valores:UrlApi"] +
                "Cita/MedicosDisponiblesSolicitud").Result;

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return RedirectToAction("Index", "Login");

            if (!response.IsSuccessStatusCode)
                return StatusCode((int)response.StatusCode,
                    "No se pudo consultar la lista de médicos.");

            ViewBag.MedicosSolicitud = response.Content
                .ReadFromJsonAsync<List<MedicoSolicitudModel>>().Result
                ?? new List<MedicoSolicitudModel>();

            return View(new SolicitudCitaPacienteModel
            {
                FechaHora = DateTime.Now.AddDays(1).Date.AddHours(9)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SolicitarCita(SolicitudCitaPacienteModel model)
        {
            var token = HttpContext.Session.GetString("Token");

            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Index", "Login");

            if (HttpContext.Session.GetInt32("IdRol") != 2)
                return StatusCode(403,
                    "Esta función es exclusiva de pacientes.");

            // Validar médico y fecha
            if (model.IdMedico <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.IdMedico),
                    "Debe seleccionar un médico.");
            }

            if (model.FechaHora <= DateTime.Now)
            {
                ModelState.AddModelError(
                    nameof(model.FechaHora),
                    "Debe seleccionar una fecha y hora futuras.");
            }

            if (ModelState.IsValid)
            {
                using var client = CrearCliente();

                var response = client.PostAsJsonAsync(
                    _config["Valores:UrlApi"] +
                    "Cita/SolicitarCitaPaciente", model).Result;

                // Cita registrada correctamente
                if (response.IsSuccessStatusCode)
                {
                    TempData["MensajeSolicitud"] =
                        "Cita solicitada correctamente.";

                    return RedirectToAction(nameof(SolicitarCita));
                }

                // Sesión no autorizada
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return RedirectToAction("Index", "Login");
                }

                // Horario ocupado
                if (response.StatusCode == HttpStatusCode.Conflict)
                {
                    var contenido = response.Content
                        .ReadAsStringAsync().Result;

                    try
                    {
                        var conflicto = System.Text.Json.JsonSerializer
                            .Deserialize<ConflictoCitaModel>(
                                contenido,
                                new System.Text.Json.JsonSerializerOptions
                                {
                                    PropertyNameCaseInsensitive = true
                                });

                        ViewBag.ErrorSolicitud = conflicto?.Mensaje
                            ?? "El horario seleccionado no está disponible.";

                        ViewBag.Alternativas = conflicto?.Alternativas
                            ?? new List<DateTime>();
                    }
                    catch (System.Text.Json.JsonException)
                    {
                        ViewBag.ErrorSolicitud =
                            $"Error HTTP {(int)response.StatusCode}: " +
                            (string.IsNullOrWhiteSpace(contenido)
                                ? "El horario no está disponible."
                                : contenido);
                    }
                }
                else
                {
                    // Mostrar el error real de la API
                    var detalle = response.Content
                        .ReadAsStringAsync().Result;

                    ViewBag.ErrorSolicitud =
                        $"Error HTTP {(int)response.StatusCode} " +
                        $"({response.ReasonPhrase}). " +
                        (string.IsNullOrWhiteSpace(detalle)
                            ? "La API no devolvió detalles del error."
                            : detalle);
                }
            }

            // Volver a cargar los médicos para mostrar el formulario
            using var clientMedicos = CrearCliente();

            var medicosResponse = clientMedicos.GetAsync(
                _config["Valores:UrlApi"] +
                "Cita/MedicosDisponiblesSolicitud").Result;

            ViewBag.MedicosSolicitud = medicosResponse.IsSuccessStatusCode
                ? medicosResponse.Content
                    .ReadFromJsonAsync<List<MedicoSolicitudModel>>().Result
                    ?? new List<MedicoSolicitudModel>()
                : new List<MedicoSolicitudModel>();

            return View(model);
        }

    }
}
