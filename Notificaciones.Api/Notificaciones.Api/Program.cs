using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Notificaciones.Api.Data;
using Notificaciones.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Configurar DbContext con SQL Server
builder.Services.AddDbContext<NotificacionesDBContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("NotificacionesConnection")));

// Inyeccion de dependencias del servicio de correo
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Notificaciones.Api", Version = "v1" });
    var apiKeyScheme = new OpenApiSecurityScheme
    {
        Name = "X-Internal-ApiKey",
        Description = "Clave de servicio interno enviada en la cabecera: \"X-Internal-ApiKey: {key}\"",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "ApiKeyScheme"
    };
    c.AddSecurityDefinition("ApiKey", apiKeyScheme);
    c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("ApiKey"), new List<string>() }
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
