using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ofiador.Application.DTOs;
using Ofiador.Application.Interfaces;

namespace Ofiador.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/pdv")]
    public class PdvController : ControllerBase
    {
        private readonly IPdvService _pdvService;

        public PdvController(IPdvService pdvService)
        {
            _pdvService = pdvService;
        }

        [HttpPost("vendas")]
        [ProducesResponseType(typeof(PdvVendaResponseDTOs), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public IActionResult RegistrarVenda([FromBody] PdvVendaCreateDTOs dto)
        {
            try
            {
                dto.Atendente = ControllerContext.HttpContext?.User.Identity?.Name;
                var venda = _pdvService.RegistrarVenda(dto);
                return Created($"/api/compras/{venda.IdCompra}", venda);
            }
            catch (Exception ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
        }
    }
}
