using DGII.API.RNC.Application.Import;
using DGII.API.RNC.Application.Metrics;
using DGII.API.RNC.Infrastructure.Database;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ----------------------------------------------------
// 1. Servicios básicos (Controllers, Swagger, etc.)
// ----------------------------------------------------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Servicios propios
builder.Services.AddScoped<MetricsService>();
builder.Services.AddScoped<ImportService>();

// Límite de subida (por si usas import masivo)
builder.Services.Configure<FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = 300_000_000; // 300 MB
});

// ----------------------------------------------------
// 2. EF Core / SQL Server
// ----------------------------------------------------
var cs = builder.Configuration.GetConnectionString("DefaultConnection")
         ?? throw new InvalidOperationException("Missing DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(cs);
});

// ----------------------------------------------------
// 3. CORS (muy importante para que el frontend público pueda llamar tu API)
// ----------------------------------------------------
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy
            .AllowAnyOrigin()   // <- en demo lo dejamos abierto
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

// ----------------------------------------------------
// 4. Middleware pipeline
// ----------------------------------------------------

// Swagger solo en Development (local)
// Si quieres Swagger también en Render, quita el if y deja siempre activo
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS primero, antes de mapear controladores
app.UseCors("AllowAll");

// HTTPS redirect (Render sirve HTTPS así que esto está OK)
app.UseHttpsRedirection();

// Si más adelante metes auth/JWT, esto iría antes de MapControllers
app.UseAuthorization();

// Rutas API
app.MapControllers();

// ¡Al aire!
app.Run();
