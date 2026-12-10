using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VitaLink.Services;

namespace VitaLink.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly DashboardService _dashboardService;

        public HomeController(DashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("/api/Dashboard")]
        public async Task<IActionResult> ObterDashboardApi([FromQuery] string status = null, [FromQuery] string especialidade = null)
        {
            var viewModel = await _dashboardService.ObterDadosHomeAsync(User, status, especialidade);
            return Ok(viewModel);
        }

        public async Task<IActionResult> Index(string status = null, string especialidade = null)
        {
            var viewModel = await _dashboardService.ObterDadosHomeAsync(User, status, especialidade);
            return View(viewModel);
        }
    }
}