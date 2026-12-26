using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ofiador.Application.DTOs;
using Ofiador.Application.Services;
using Ofiador.Domain.Entities;
using Ofiador.Infrastructure.Data;
using Ofiador.Application.Interfaces;
using System.Linq.Expressions;
namespace Ofiador.API.Controllers
{
     
    [ApiController]
    [Route("api/[controller]")]
    public class ComprasController : ControllerBase
    {
        private readonly ICompraService _compraService;

        private readonly ApplicationDbContext _context;

        public ComprasController(ICompraService compraservice, ApplicationDbContext context)
        {
            _compraService = compraservice;
            _context = context;
        }

        [Authorize]
        [HttpPost]
        public IActionResult CriarCompra([FromBody] CompraCreateDTOs dtos)
        {
            try
            {
                var compra = new Compra
                {
                    Valor_Total = dtos.Valor_Total,

                    Data_Compra= dtos.Data_Compra ?? DateTime.UtcNow,

                    Parcelas = dtos.Parcelas,

                    IdCliente = dtos.IdCliente,

                    IdEmpresa = dtos.IdEmpresa,

                    DataPrimeiroVencimento = dtos.DataPrimeiroVencimento,

                    NomeNoCupom = dtos.NomeNoCupom,

                    Atendente = ControllerContext.HttpContext?.User.Identity?.Name
                };
          
                var compraCriada = _compraService.CriarCompra(compra);

                var response = new CompraCriadaDTOs
                {
                    IdCompra = compraCriada.IdCompra,
                    Valor_Total = compraCriada.Valor_Total,
                    Data_Compra = compraCriada.Data_Compra,
                    Parcelas = compraCriada.Parcelas,
                    Cliente = compraCriada.Cliente?.Nome ?? string.Empty,
                    Empresa = compraCriada.Empresa?.Nome ?? string.Empty,
                    CupomToken = compraCriada.CupomToken ?? string.Empty,
                    ParcelasCompra = compraCriada.CompraParcelas.Select(cp =>
                        new ParcelaDTO
                        {
                            NumeroParcela = cp.NumeroParcela,
                            ValorParcela = cp.ValorParcela,
                            Pago = cp.Pago,
                            Status = cp.Status.ToString(),
                            Datapagamento = cp.DataPagamento
                        }).ToList()
                };
                return CreatedAtAction(nameof(BuscarCompra), new { id = compraCriada.IdCompra }, response);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    erro = ex.Message,
                });
            }

        }

        [AllowAnonymous]
        [HttpGet("cupom/{token}")]
        public IActionResult BuscarCupom(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return BadRequest(new { erro = "Token do cupom inválido" });
            }

            var compra = _context.Compras
                .AsNoTracking()
                .Include(c => c.Cliente)
                .Include(c => c.Empresa)
                .Include(c => c.Itens)
                .FirstOrDefault(c => c.CupomToken == token);

            if (compra == null)
            {
                return NotFound(new { erro = "Cupom não encontrado" });
            }

            return Ok(CompraCupomDTOs.FromCompra(compra));
        }

        [HttpGet]
        public IActionResult ListarCompras()
        {
            var compras = _context.Compras
                .Include(c => c.Cliente)
                .Include(c => c.Empresa)
                .Include(c => c.CompraParcelas)
                .Include(c => c.Itens)
                .Select(c => new CompraDTOs
                {
                    IdCompra = c.IdCompra,

                    Valor_Total = c.Valor_Total,

                    Data_Compra = c.Data_Compra,

                    Parcelas = c.Parcelas,

                    Cliente = c.Cliente != null
                        ? c.Cliente.Nome
                        : string.Empty,
                    Empresa = c.Cliente != null && c.Cliente.Empresa != null
                        ? c.Cliente.Empresa.Nome
                        : string.Empty,
                    Cancelada = c.Cancelada,

                    ParcelasCompra = c.CompraParcelas.Select(cp => new ParcelaDTO
                    {
                        NumeroParcela = cp.NumeroParcela,

                        ValorParcela = cp.ValorParcela,

                        Pago = cp.Pago,

                        Status = cp.Status.ToString(),

                        Datapagamento = cp.DataPagamento
                    }).ToList(),

                    Itens = c.Itens.Select(i => new CompraItemDTOs
                    {
                        IdProduto = i.IdProduto,
                        NomeProduto = i.NomeProduto,
                        CodigoBarras = i.CodigoBarras,
                        Quantidade = i.Quantidade,
                        PrecoUnitario = i.PrecoUnitario,
                        Subtotal = i.Subtotal
                    }).ToList()
                }).ToList();

            return Ok(compras);
        }

        [HttpGet("{id}")]
        public IActionResult BuscarCompra(int id)
        {
            var compra = _context.Compras
                .Include(c => c.Cliente)
                .Include(c => c.Empresa)
                .Include(c => c.CompraParcelas)
                .Include(c => c.Itens)
                .FirstOrDefault(c => c.IdCompra == id);

            if (compra == null)
            {
                return NotFound();
            }

            var response = new CompraDTOs
            {
                IdCompra = compra.IdCompra,

                Valor_Total = compra.Valor_Total,

                Data_Compra = compra.Data_Compra,

                Parcelas = compra.Parcelas,

                Cliente = compra.Cliente?.Nome ?? "",

                Empresa = compra.Empresa?.Nome ?? "",
                Cancelada = compra.Cancelada,

                ParcelasCompra = compra.CompraParcelas.Select(cp => new ParcelaDTO
                {
                    NumeroParcela = cp.NumeroParcela,
                    ValorParcela = cp.ValorParcela,

                    Pago = cp.Pago,

                    Status = cp.Status.ToString(),

                    Datapagamento = cp.DataPagamento
                }).ToList(),

                Itens = compra.Itens.Select(i => new CompraItemDTOs
                {
                    IdProduto = i.IdProduto,
                    NomeProduto = i.NomeProduto,
                    CodigoBarras = i.CodigoBarras,
                    Quantidade = i.Quantidade,
                    PrecoUnitario = i.PrecoUnitario,
                    Subtotal = i.Subtotal
                }).ToList()
            };

            return Ok(response);
        }

        [HttpGet("cliente/{clienteId}")]
        public IActionResult BuscarComprasPorCliente(int clienteId)
        {
            //verificar cliente
            var clienteExiste = _context.Clientes.Any(c => c.IdCliente == clienteId);

            if (!clienteExiste)
            {
                return NotFound(new
                {
                    erro = "Cliente não encontrado"
                });
            }

            var compra = _context.Compras
                .Where(c => c.IdCliente == clienteId)

                .Include(c => c.Cliente)

                .Include(c => c.Empresa)

                .Include(c => c.CompraParcelas)
                .Include(c => c.Itens)

                .Select(c => new CompraDTOs
                {
                    IdCompra = c.IdCompra,

                    Valor_Total = c.Valor_Total,

                    Data_Compra = c.Data_Compra,

                    Parcelas = c.Parcelas,

                    Cliente = c.Cliente != null
                        ? c.Cliente.Nome
                        : string.Empty,

                    Empresa = c.Empresa != null
                        ? c.Empresa.Nome
                        : string.Empty,
                    Cancelada = c.Cancelada,

                    ParcelasCompra = c.CompraParcelas
                        .Select(cp => new ParcelaDTO
                        {
                            NumeroParcela = cp.NumeroParcela,

                            ValorParcela = cp.ValorParcela,

                            Pago = cp.Pago,

                            Status = cp.Status.ToString(),

                            Datapagamento = cp.DataPagamento
                        }).ToList(),

                    Itens = c.Itens.Select(i => new CompraItemDTOs
                    {
                        IdProduto = i.IdProduto,
                        NomeProduto = i.NomeProduto,
                        CodigoBarras = i.CodigoBarras,
                        Quantidade = i.Quantidade,
                        PrecoUnitario = i.PrecoUnitario,
                        Subtotal = i.Subtotal
                    }).ToList()
                }).ToList();

            return Ok(compra);
        }
    }
}
