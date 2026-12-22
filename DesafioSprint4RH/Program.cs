using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Sprint4RH.Data;
using Sprint4RH.Repositories;
using Sprint4RH.Services;

var builder = WebApplication.CreateBuilder(args);

// Senha do banco e chave do token NÃO ficam no appsettings.json:
// - no PC de desenvolvimento: Segredos do Usuário (dotnet user-secrets)
// - na nuvem: variáveis de ambiente ConnectionStrings__DefaultConnection e Jwt__Key
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "Connection string não configurada. Defina 'ConnectionStrings:DefaultConnection' nos Segredos do Usuário ou na variável de ambiente ConnectionStrings__DefaultConnection.");

var jwtKeyTexto = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKeyTexto) || jwtKeyTexto.Length < 32)
    throw new InvalidOperationException(
        "Chave do JWT não configurada (mínimo 32 caracteres). Defina 'Jwt:Key' nos Segredos do Usuário ou na variável de ambiente Jwt__Key.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

// Repositories
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IFuncionarioRepository, FuncionarioRepository>();
builder.Services.AddScoped<IEscalaRepository, EscalaRepository>();
builder.Services.AddScoped<IEndomarketingRepository, EndomarketingRepository>();
builder.Services.AddScoped<IVagaRepository, VagaRepository>();
builder.Services.AddScoped<IAtestadoRepository, AtestadoRepository>();

// Services
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<FuncionarioService>();
builder.Services.AddScoped<EscalaService>();
builder.Services.AddScoped<EndomarketingService>();
builder.Services.AddScoped<VagaService>();
builder.Services.AddScoped<AtestadoService>();

var jwtKey = Encoding.UTF8.GetBytes(jwtKeyTexto);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(jwtKey)
        };
    });

builder.Services.AddControllers();

// Swagger: documentação interativa da API, com botão "Authorize" para colar o token JWT
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GestãoRH Pro API",
        Version = "v1",
        Description = "API de gestão de pessoas: colaboradores, escala 5x2, vagas, endomarketing e afastamentos. " +
                      "Faça login em POST /api/auth/login, copie o token e clique em Authorize."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Cole aqui apenas o token (sem a palavra Bearer)."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Swagger disponível em /swagger (também online, para validar a API com a banca)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "GestãoRH Pro API v1");
    c.DocumentTitle = "GestãoRH Pro - Swagger";
});

app.UseHttpsRedirection();
app.UseDefaultFiles();
// Páginas, scripts e estilos sempre conferem a versão mais nova (evita tela antiga em cache)
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbInitializer.InicializarAsync(db);
}

app.Run();