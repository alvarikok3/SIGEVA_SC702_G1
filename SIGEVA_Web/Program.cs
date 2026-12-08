
using Microsoft.AspNetCore.Authentication.Cookies;
using SIGEVA_Web.Filters;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// Configuración de clientes HTTP
// ==========================================

builder.Services.AddHttpClient();

// ==========================================
// Configuración de sesiones
// ==========================================

builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession();

// ==========================================
// Configuración de autenticación
// ==========================================

// HU-CAT-004:
// Permite manejar correctamente las respuestas
// de acceso denegado de ASP.NET Core.

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login/Index";
        options.AccessDeniedPath = "/Home/AccesoDenegado";
    });

// ==========================================
// Configuración de controladores y filtros
// ==========================================

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AccesoFilter());
});

// ==========================================
// Construcción de la aplicación
// ==========================================

var app = builder.Build();

// ==========================================
// Manejo de errores
// ==========================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// ==========================================
// Configuración HTTP
// ==========================================

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

// ==========================================
// Sesiones y seguridad
// ==========================================

app.UseSession();

app.UseAuthentication();

app.UseAuthorization();

// ==========================================
// Configuración de rutas
// ==========================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}");

// ==========================================
// Ejecutar aplicación
// ==========================================

app.Run();
