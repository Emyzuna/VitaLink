using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VitaLink.Services;

namespace VitaLink.Controllers.Api
{
    [Authorize]
    [ApiController]
    [Route("api/home")]
    public class HomeApiController : ControllerBase
    {
        private readonly DashboardService _dashboardService;

        public HomeApiController(DashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        // GET: api/home?status=Solicitado&especialidade=Cardiologia
        [HttpGet]
        public async Task<IActionResult> Get([FromQuery] string status = null, [FromQuery] string especialidade = null)
        {
            var dados = await _dashboardService.ObterDadosHomeAsync(User, status, especialidade);
            return Ok(dados);
        }
    }
}