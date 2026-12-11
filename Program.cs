using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RhynoPerformance.Data;
using RhynoPerformance.Repositories;
using RhynoPerformance.Repositories.Memoria;
using RhynoPerformance.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

// ---- Rhyno: repositorios con datos quemados (en memoria) ----
builder.Services.AddSingleton<MemoriaDb>();
builder.Services.AddScoped(typeof(IRepository<>), typeof(RepositorioMemoria<>));
builder.Services.AddScoped<IPlanRepository, PlanRepositoryMemoria>();
builder.Services.AddScoped<IEntrenamientoRepository, EntrenamientoRepositoryMemoria>();
builder.Services.AddScoped<IMedicionRepository, MedicionRepositoryMemoria>();
builder.Services.AddScoped<ClienteResumenService>();
builder.Services.AddScoped<AlmacenFotos>();
builder.Services.AddScoped<EditorSesiones>();   // armar sesiones de rutinas (biblioteca y clientes)
builder.Services.AddScoped<HistorialClienteService>();   // perfil, historial y reportes de cada cliente   // fotos de entrenadores y galería (wwwroot/uploads)

// ---- Rhyno: login temporal (sin Identity) ----
builder.Services.AddHttpContextAccessor();


var app = builder.Build();

// ---- Rhyno: login temporal ----
UsuarioDemo.Configurar(app.Services.GetRequiredService<IHttpContextAccessor>());

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// ---- Rhyno: punto como separador decimal (70.5) aunque Windows esté en español ----
var cultura = new CultureInfo("es-CR");
cultura.NumberFormat.NumberDecimalSeparator = ".";
cultura.NumberFormat.NumberGroupSeparator = ",";
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultura),
    SupportedCultures = new[] { cultura },
    SupportedUICultures = new[] { cultura }
});

app.UseRouting();

app.UseAuthorization();

// ---- Rhyno: rutas de los módulos (tiene que ir ANTES de la default) ----
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();