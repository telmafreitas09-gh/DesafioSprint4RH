using System.Security.Cryptography;
using System.Text;
using DesafioSprint4RH.Data;
using DesafioSprint4RH.Entities;
using DesafioSprint4RH.Repositories;
using DesafioSprint4RH.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IPlanejamentoRepository, PlanejamentoRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddHttpClient<IPlanejamentoService, PlanejamentoService>();

var jwtKey = Encoding.ASCII.GetBytes(builder.Configuration["Jwt:Key"] ?? "ChaveSecretaSuperSeguraRHPlanner2026!");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(jwtKey),
            ValidateIssuer = false,
            ValidateAudience = false
        };
    });

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "RH Planner API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Cole apenas o token JWT gerado no login."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes("123456")));

    if (!db.Usuarios.Any(u => u.Email == "analista@empresa.com"))
    {
        db.Usuarios.Add(new Usuario
        {
            Nome = "Analista RH",
            Email = "analista@empresa.com",
            SenhaHash = hash,
            Perfil = "Analista"
        });
    }

    if (!db.Usuarios.Any(u => u.Email == "gestor@empresa.com"))
    {
        db.Usuarios.Add(new Usuario
        {
            Nome = "Gestor Executivo RH",
            Email = "gestor@empresa.com",
            SenhaHash = hash,
            Perfil = "Admin"
        });
    }

    db.SaveChanges();
}

app.Run();