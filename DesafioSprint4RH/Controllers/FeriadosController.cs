using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sprint4RH.Services;

namespace Sprint4RH.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FeriadosController : BaseApiController
    {
        private readonly BrasilApiService _brasilApi;

        public FeriadosController(BrasilApiService brasilApi)
        {
            _brasilApi = brasilApi;
        }

        // Integração com API Externa (BrasilAPI) para consulta de feriados nacionais
        [HttpGet("{ano:int}")]
        public async Task<IActionResult> ObterFeriados(int ano)
        {
            var feriados = await _brasilApi.ObterFeriadosNacionaisAsync(ano);
            return Ok(feriados);
        }
    }
}