using System.Text;
using Auth.Api.Data;
using Auth.Api.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Configurar DbContext con SQL Server
builder.Services.AddDbContext<AuthDBContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("AuthConnection")));

// Configurar Autenticacion JWT Bearer
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException("No se ha configurado 'Jwt:Key'. Configurela en User Secrets o variables de entorno.");
}
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Configurar IHttpClientFactory para comunicacion entre microservicios
builder.Services.AddHttpClient("UsuariosApi", client =>
{
    var direccion = builder.Configuration["Servicios:UsuariosApi"]
        ?? throw new InvalidOperationException("No se ha configurado la direccion de UsuariosApi");

    client.BaseAddress = new Uri(direccion);
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddHttpClient("NotificacionesApi", client =>
{
    var direccion = builder.Configuration["Servicios:NotificacionesApi"]
        ?? throw new InvalidOperationException("No se ha configurado la direccion de NotificacionesApi");

    client.BaseAddress = new Uri(direccion);
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Auth.Api", Version = "v1" });
    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Autenticacion JWT usando el esquema Bearer. Ejemplo: \"Bearer {token}\"",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    };
    c.AddSecurityDefinition("Bearer", securityScheme);
    c.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer"), new List<string>() }
    });
});

var app = builder.Build();

// Seeding seguro del Administrador Inicial si no existe
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AuthDBContext>();
    try
    {
        // Asegurar que la base de datos y esquema esten listos
        if (!context.UsuariosCredenciales.Any(u => u.Rol == "Administrador"))
        {
            var adminEmail = builder.Configuration["AdminInicial:Email"] ?? "admin@distribuida.com";
            var adminPass = builder.Configuration["AdminInicial:Password"];

            if (string.IsNullOrWhiteSpace(adminPass))
            {
                Console.WriteLine("[SEEDING WARNING] AdminInicial:Password no configurado en User Secrets. Omitiendo creacion automatica del administrador.");
            }
            else
            {
                var hasher = new PasswordHasher<UsuarioCredencial>();
                var admin = new UsuarioCredencial
                {
                    UsuarioId = Guid.NewGuid(),
                    Email = adminEmail,
                    Rol = "Administrador",
                    EsCuentaActiva = true,
                    FechaCreacion = DateTime.UtcNow
                };
                admin.PasswordHash = hasher.HashPassword(admin, adminPass);

                context.UsuariosCredenciales.Add(admin);
                context.SaveChanges();

                Console.WriteLine($"[SEEDING] Administrador inicial creado con exito: {adminEmail}");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[SEEDING WARNING] No se pudo ejecutar el seeding inicial: {ex.Message}");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
