using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MasterEngine4x4.API.Middlewares;
using MasterEngine4x4.API.SeguridadWeb;
using MasterEngine4x4.Aplicacion.Contratos;
using MasterEngine4x4.Aplicacion.Patrones.EstrategiasCompatibilidad;
using MasterEngine4x4.Aplicacion.Servicios;
using MasterEngine4x4.Infraestructura.AdaptadoresExternos;
using MasterEngine4x4.Infraestructura.Persistencia;
using MasterEngine4x4.Infraestructura.Repositorios;
using MasterEngine4x4.Infraestructura.Seguridad;

var builder = WebApplication.CreateBuilder(args);

// 1. Controladores JSON (conservando PascalCase y evitando ciclos de navegación EF Core)
builder.Services.AddControllers()
    .AddJsonOptions(opciones =>
    {
        opciones.JsonSerializerOptions.PropertyNamingPolicy = null;
        opciones.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });

// 2. Persistencia SQL Server LocalDB (ContextoBaseDatos con Auditoría y Enmascaramiento)
builder.Services.AddDbContext<ContextoBaseDatos>(opciones =>
    opciones.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 3. Autenticación JWT Bearer + Validación en Servidor contra Lista de Revocación (Logout Real)
var claveJwt = builder.Configuration["Jwt:Key"] ?? "4x4MasterEngine_SuperClaveSecreta_JWT_256Bits_2026!#";
var emisorJwt = builder.Configuration["Jwt:Issuer"] ?? "4ME-API";
var audienciaJwt = builder.Configuration["Jwt:Audience"] ?? "4ME-Client";

builder.Services.AddAuthentication(opciones =>
{
    opciones.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    opciones.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(opciones =>
{
    opciones.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        ValidIssuer = emisorJwt,
        ValidAudience = audienciaJwt,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveJwt))
    };

    // Verifica en cada petición si el JTI del token fue revocado (Logout o Cambio de Clave)
    opciones.Events = new JwtBearerEvents
    {
        OnTokenValidated = async contexto =>
        {
            var jti = contexto.Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);
            if (!string.IsNullOrWhiteSpace(jti))
            {
                var servicioAuth = contexto.HttpContext.RequestServices.GetRequiredService<IServicioAutenticacion>();
                if (await servicioAuth.EstaTokenRevocadoAsync(jti))
                {
                    contexto.Fail("Este token de sesión fue revocado. Inicie sesión nuevamente.");
                }
            }
        }
    };
});

// 4. Rate Limiting Nativo .NET 9 (Protección anti fuerza bruta y DoS en Login/Registro)
builder.Services.AddRateLimiter(opciones =>
{
    opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opciones.OnRejected = async (contexto, tokenCancelacion) =>
    {
        contexto.HttpContext.Response.ContentType = "application/json";
        await contexto.HttpContext.Response.WriteAsync(
            "{\"Message\":\"Demasiados intentos desde esta dirección IP. Aguarde un minuto antes de reintentar.\"}",
            tokenCancelacion);
    };

    opciones.AddPolicy("politica_autenticacion", contextoHttp =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: contextoHttp.Connection.RemoteIpAddress?.ToString() ?? "local",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

// 5. Política CORS controlada para entorno local y desarrollo SPA
builder.Services.AddCors(opciones =>
{
    opciones.AddDefaultPolicy(politica =>
    {
        politica.AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod();
    });
});

// 6. Inyección de Dependencias (Patrones Adapter, Strategy, Repository y Módulo de Seguridad)
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient<IServicioCatalogoVehiculos, AdaptadorCatalogoNhtsa>();
builder.Services.AddHttpClient<IServicioTiendaMercadoLibre, AdaptadorMercadoLibre>();

// Seguridad
builder.Services.AddScoped<IUsuarioActual, ServicioUsuarioActual>();
builder.Services.AddScoped<IEncriptadorContrasena, EncriptadorContrasenaPbkdf2>();
builder.Services.AddScoped<IValidadorPoliticaContrasena, ValidadorPoliticaContrasena>();
builder.Services.AddScoped<IGeneradorTokenJwt, GeneradorTokenJwt>();
builder.Services.AddScoped<IServicioAutenticacion, ServicioAutenticacion>();
builder.Services.AddScoped<IServicioGestionSeguridad, ServicioGestionSeguridad>();
builder.Services.AddScoped<IServicioResguardo, ServicioResguardo>();

// Estrategias GoF de Compatibilidad (Patrón Strategy)
builder.Services.AddScoped<IEstrategiaReglaCompatibilidad, EstrategiaRequisito>();
builder.Services.AddScoped<IEstrategiaReglaCompatibilidad, EstrategiaIncompatibilidad>();
builder.Services.AddScoped<IMotorReglasCompatibilidad, MotorReglasCompatibilidad>();

// Servicios de Negocio
builder.Services.AddScoped<IServicioPresupuesto, ServicioPresupuesto>();
builder.Services.AddScoped<IServicioSeguimientoMantenimiento, ServicioSeguimientoMantenimiento>();

// Repositorios (Patrón Repository)
builder.Services.AddScoped(typeof(IRepositorioGenerico<>), typeof(RepositorioGenerico<>));
builder.Services.AddScoped<IRepositorioVehiculos, RepositorioVehiculos>();
builder.Services.AddScoped<IRepositorioAccesorios, RepositorioAccesorios>();
builder.Services.AddScoped<IRepositorioReglasCompatibilidad, RepositorioReglasCompatibilidad>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var app = builder.Build();

// 7. Pipeline HTTP (Patrón Chain of Responsibility de Seguridad y Errores)
app.UseMiddleware<MiddlewareCabecerasSeguridad>();
app.UseMiddleware<MiddlewareManejoErrores>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (ctx.File.Name.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers.Append("Cache-Control", "no-cache, no-store, must-revalidate");
            ctx.Context.Response.Headers.Append("Pragma", "no-cache");
            ctx.Context.Response.Headers.Append("Expires", "0");
        }
    }
});

app.UseHttpsRedirection();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapFallbackToFile("index.html");

// 8. Inicialización Automática de Base de Datos y Datos Semilla (Seguridad Composite + Catálogo)
using (var scope = app.Services.CreateScope())
{
    var servicios = scope.ServiceProvider;
    try
    {
        var contexto = servicios.GetRequiredService<ContextoBaseDatos>();
        contexto.Database.EnsureCreated();
        contexto.Database.ExecuteSqlRaw(@"
            IF COL_LENGTH('Vehiculos', 'UsuarioId') IS NULL
            BEGIN
                ALTER TABLE Vehiculos ADD UsuarioId INT NULL;
            END");

        var encriptador = servicios.GetRequiredService<IEncriptadorContrasena>();
        InicializadorBaseDatos.InicializarDatosSemilla(contexto, encriptador);
    }
    catch (Exception ex)
    {
        var logger = servicios.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Error al inicializar la base de datos y los datos semilla.");
    }
}

app.Run();
