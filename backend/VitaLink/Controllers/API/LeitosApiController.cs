using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VitaLink.Models;

namespace VitaLink.Controllers.Api
{
    [Authorize]
    [ApiController]
    [Route("api/leitos")]
    public class LeitosApiController : ControllerBase
    {
        private readonly VitaLinkContext _context;

        public LeitosApiController(VitaLinkContext context)
        {
            _context = context;
        }

        public record LeitoRequest(int IdHospital, string Especialidade, int Total, int Disponiveis);

        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] int? idHospital)
        {
            var query = _context.Leitos.Include(l => l.IdHospitalNavigation).AsQueryable();

            if (idHospital.HasValue)
                query = query.Where(l => l.IdHospital == idHospital.Value);

            var leitos = await query.Select(l => new
            {
                l.IdLeito,
                l.IdHospital,
                NomeHospital = l.IdHospitalNavigation.NomeUnidade,
                l.Especialidade,
                l.Total,
                l.Disponiveis
            }).ToListAsync();

            return Ok(leitos);
        }

        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] LeitoRequest req)
        {
            if (req.Total < 1 || req.Disponiveis < 0 || req.Disponiveis > req.Total)
                return BadRequest(new { mensagem = "Quantidade de vagas inválida em relação ao total." });

            var leito = new Leito
            {
                IdHospital = req.IdHospital,
                Especialidade = req.Especialidade,
                Total = req.Total,
                Disponiveis = req.Disponiveis
            };

            _context.Leitos.Add(leito);
            await _context.SaveChangesAsync();
            return Ok(leito);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Atualizar(int id, [FromBody] LeitoRequest req)
        {
            if (req.Total < 1 || req.Disponiveis < 0 || req.Disponiveis > req.Total)
                return BadRequest(new { mensagem = "Vagas disponíveis não podem exceder o total." });

            var leito = await _context.Leitos.FindAsync(id);
            if (leito == null)
                return NotFound();

            leito.Especialidade = req.Especialidade;
            leito.Total = req.Total;
            leito.Disponiveis = req.Disponiveis;

            await _context.SaveChangesAsync();
            return Ok(leito);
        }
    }
}