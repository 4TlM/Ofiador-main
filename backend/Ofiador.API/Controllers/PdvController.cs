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

        [HttpPut("vendas/{idCompra:int}")]
        public IActionResult AtualizarVenda(
            int idCompra,
            [FromBody] PdvVendaAtualizarDTOs dto)
        {
            try
            {
                _pdvService.AtualizarVenda(idCompra, dto);
                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
        }

        [HttpPost("vendas/{idCompra:int}/cancelamento")]
        public IActionResult CancelarVenda(int idCompra)
        {
            try
            {
                _pdvService.CancelarVenda(idCompra);
                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(new { erro = ex.Message });
            }
        }
    }
}
