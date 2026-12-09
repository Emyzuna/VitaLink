using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VitaLink.Models;

namespace VitaLink.Controllers.Api
{
    [Authorize]
    [ApiController]
    [Route("api")]
    public class ApoioApiController : ControllerBase
    {
        private readonly VitaLinkContext _context;

        public ApoioApiController(VitaLinkContext context)
        {
            _context = context;
        }

        [HttpGet("unidades")]
        public async Task<IActionResult> Unidades([FromQuery] string? tipo)
        {
            var query = _context.UnidadeSaudes.AsQueryable();
            if (!string.IsNullOrEmpty(tipo))
                query = query.Where(u => u.Tipo == tipo);

            return Ok(await query.ToListAsync());
        }

        [HttpGet("historicos")]
        public async Task<IActionResult> Historicos()
        {
            var logs = await _context.Historicos
                .Include(h => h.IdGestorNavigation)
                .Include(h => h.IdTransferenciaNavigation)
                .OrderByDescending(h => h.DataHora)
                .Select(h => new
                {
                    h.IdHistorico,
                    h.IdTransferencia,
                    Paciente = h.IdTransferenciaNavigation.Iniciais,
                    h.StatusAntigo,
                    h.StatusNovo,
                    h.DataHora,
                    Gestor = h.IdGestorNavigation.NomeGestor
                })
                .ToListAsync();

            return Ok(logs);
        }
    }
}