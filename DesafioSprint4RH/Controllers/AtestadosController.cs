using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sprint4RH.Data;
using Sprint4RH.Models;

namespace Sprint4RH.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AtestadosController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public AtestadosController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // POST: api/atestados
        [HttpPost]
        public async Task<IActionResult> Registrar([FromForm] AtestadoUploadDto dto)
        {
            var funcionario = await _context.Funcionarios.FindAsync(dto.FuncionarioId);
            if (funcionario == null)
                return NotFound(new { erro = "Funcionário não encontrado." });

            string? nomeOriginal = null;
            string? caminhoRelativo = null;

            if (dto.Arquivo != null && dto.Arquivo.Length > 0)
            {
                // Aceita foto (JPG/PNG) ou PDF de até 10 MB
                var extensao = Path.GetExtension(dto.Arquivo.FileName).ToLowerInvariant();
                var permitidas = new[] { ".jpg", ".jpeg", ".png", ".pdf" };

                if (!permitidas.Contains(extensao))
                    return BadRequest(new { erro = "Envie o atestado em JPG, PNG ou PDF." });

                if (dto.Arquivo.Length > 10 * 1024 * 1024)
                    return BadRequest(new { erro = "O arquivo do atestado deve ter no máximo 10 MB." });

                var pastaUploads = Path.Combine(_env.ContentRootPath, "Uploads", "Atestados");
                Directory.CreateDirectory(pastaUploads);

                nomeOriginal = Path.GetFileName(dto.Arquivo.FileName);
                var nomeUnico = $"{Guid.NewGuid():N}_{nomeOriginal}";
                var caminhoCompleto = Path.Combine(pastaUploads, nomeUnico);

                using var stream = new FileStream(caminhoCompleto, FileMode.Create);
                await dto.Arquivo.CopyToAsync(stream);

                caminhoRelativo = Path.Combine("Uploads", "Atestados", nomeUnico);
            }

            var dataRetorno = dto.DataInicio.AddDays(dto.DiasAfastamento);
            var exigeExame = dto.DiasAfastamento >= 15;

            var atestado = new Atestado
            {
                FuncionarioId = dto.FuncionarioId,
                DataInicio = dto.DataInicio,
                DiasAfastamento = dto.DiasAfastamento,
                DataRetorno = dataRetorno,
                Cid = string.IsNullOrWhiteSpace(dto.Cid) ? null : dto.Cid.Trim().ToUpper(),
                Status = string.IsNullOrWhiteSpace(dto.Status) ? "Validado" : dto.Status,
                ExigeExameRetorno = exigeExame,
                NomeArquivo = nomeOriginal,
                CaminhoArquivo = caminhoRelativo,
                DataRegistro = DateTime.Now
            };

            _context.Atestados.Add(atestado);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                atestado.Id,
                atestado.DataInicio,
                atestado.DiasAfastamento,
                atestado.DataRetorno,
                atestado.ExigeExameRetorno,
                atestado.Status,
                Mensagem = exigeExame
                    ? "Atestado registrado! Alerta ativado: agendar exame de retorno / acompanhar afastamento."
                    : "Atestado registrado com sucesso!"
            });
        }

        // GET: api/atestados/alertas
        [HttpGet("alertas")]
        public async Task<IActionResult> ObterAlertas()
        {
            var hoje = DateOnly.FromDateTime(DateTime.Today);
            var limite = hoje.AddDays(7);

            var alertas = await _context.Atestados
                .Include(a => a.Funcionario)
                .Where(a => a.Status != "Recusado" &&
                           ((a.DataRetorno >= hoje && a.DataRetorno <= limite) || a.ExigeExameRetorno))
                .OrderBy(a => a.DataRetorno)
                .Select(a => new
                {
                    a.Id,
                    Funcionario = a.Funcionario != null ? a.Funcionario.Nome : "",
                    Area = a.Funcionario != null ? a.Funcionario.Area : "",
                    a.DataInicio,
                    a.DiasAfastamento,
                    a.DataRetorno,
                    DiasParaRetorno = a.DataRetorno.DayNumber - hoje.DayNumber,
                    a.ExigeExameRetorno,
                    a.Status
                })
                .ToListAsync();

            return Ok(alertas);
        }

        // GET: api/atestados/resumo-gerencial
        [HttpGet("resumo-gerencial")]
        public async Task<IActionResult> ObterResumoGerencial()
        {
            var lista = await _context.Atestados
                .Include(a => a.Funcionario)
                .Where(a => a.Status != "Recusado")
                .ToListAsync();

            var porArea = lista
                .GroupBy(a => a.Funcionario?.Area ?? "Não informada")
                .Select(g => new
                {
                    Area = g.Key,
                    QuantidadeAtestados = g.Count(),
                    DiasPerdidos = g.Sum(x => x.DiasAfastamento)
                })
                .OrderByDescending(x => x.DiasPerdidos)
                .ToList();

            return Ok(new
            {
                TotalAtestados = lista.Count,
                TotalDiasAfastamento = lista.Sum(a => a.DiasAfastamento),
                AguardandoExameRetorno = lista.Count(a => a.ExigeExameRetorno),
                PorArea = porArea
            });
        }
    }

    public class AtestadoUploadDto
    {
        public int FuncionarioId { get; set; }
        public DateOnly DataInicio { get; set; }
        public int DiasAfastamento { get; set; }
        public string? Cid { get; set; }
        public string? Status { get; set; }
        public IFormFile? Arquivo { get; set; }
    }
}