using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ofiador.Application.DTOs;
using Ofiador.Domain.Entities;
using Ofiador.Infrastructure.Data;

namespace Ofiador.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ProdutosController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ProdutosController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Listar([FromQuery] int? idEmpresa, [FromQuery] string? busca)
        {
            var query = _context.Produtos.AsNoTracking().Where(p => p.Ativo);

            if (idEmpresa.HasValue)
            {
                query = query.Where(p => p.IdEmpresa == idEmpresa.Value);
            }

            if (!string.IsNullOrWhiteSpace(busca))
            {
                var termo = busca.Trim();
                query = query.Where(p =>
                    p.CodigoBarras.Contains(termo) ||
                    EF.Functions.ILike(p.Nome, $"%{termo}%"));
            }

            return Ok(query.OrderBy(p => p.Nome).ToList().Select(Mapear));
        }

        [HttpGet("{id:int}")]
        public IActionResult Buscar(int id)
        {
            var produto = _context.Produtos.AsNoTracking()
                .FirstOrDefault(p => p.IdProduto == id);
            return produto == null ? NotFound(new { erro = "Produto não encontrado" }) : Ok(Mapear(produto));
        }

        [HttpPost]
        public IActionResult Criar([FromBody] ProdutoCreateDTOs dto)
        {
            var erro = Validar(dto.CodigoBarras, dto.Nome, dto.Preco, dto.Estoque, dto.IdEmpresa);
            if (erro != null)
            {
                return BadRequest(new { erro });
            }

            var codigoBarras = dto.CodigoBarras.Trim();
            if (!_context.Empresas.Any(e => e.IdEmpresa == dto.IdEmpresa))
            {
                return BadRequest(new { erro = "Empresa não encontrada" });
            }

            if (_context.Produtos.Any(p =>
                p.IdEmpresa == dto.IdEmpresa && p.CodigoBarras == codigoBarras))
            {
                return Conflict(new { erro = "Já existe um produto com este código de barras nesta empresa" });
            }

            var produto = new Produto
            {
                CodigoBarras = codigoBarras,
                Nome = dto.Nome.Trim(),
                Preco = dto.Preco,
                Estoque = dto.Estoque,
                IdEmpresa = dto.IdEmpresa
            };

            _context.Produtos.Add(produto);
            _context.SaveChanges();
            return CreatedAtAction(nameof(Buscar), new { id = produto.IdProduto }, Mapear(produto));
        }

        [HttpPut("{id:int}")]
        public IActionResult Atualizar(int id, [FromBody] ProdutoUpdateDTOs dto)
        {
            var erro = Validar(dto.CodigoBarras, dto.Nome, dto.Preco, dto.Estoque, dto.IdEmpresa);
            if (erro != null)
            {
                return BadRequest(new { erro });
            }

            var produto = _context.Produtos.Find(id);
            if (produto == null)
            {
                return NotFound(new { erro = "Produto não encontrado" });
            }

            var codigoBarras = dto.CodigoBarras.Trim();
            if (!_context.Empresas.Any(e => e.IdEmpresa == dto.IdEmpresa))
            {
                return BadRequest(new { erro = "Empresa não encontrada" });
            }

            if (_context.Produtos.Any(p =>
                p.IdProduto != id &&
                p.IdEmpresa == dto.IdEmpresa &&
                p.CodigoBarras == codigoBarras))
            {
                return Conflict(new { erro = "Já existe um produto com este código de barras nesta empresa" });
            }

            produto.CodigoBarras = codigoBarras;
            produto.Nome = dto.Nome.Trim();
            produto.Preco = dto.Preco;
            produto.Estoque = dto.Estoque;
            produto.IdEmpresa = dto.IdEmpresa;
            produto.Ativo = dto.Ativo;
            _context.SaveChanges();

            return Ok(Mapear(produto));
        }

        private static string? Validar(
            string codigoBarras,
            string nome,
            decimal preco,
            int estoque,
            int idEmpresa)
        {
            if (string.IsNullOrWhiteSpace(codigoBarras) || codigoBarras.Trim().Length > 80)
            {
                return "Informe um código de barras com até 80 caracteres";
            }

            if (string.IsNullOrWhiteSpace(nome) || nome.Trim().Length > 160)
            {
                return "Informe um nome com até 160 caracteres";
            }

            if (preco <= 0m || preco != decimal.Round(preco, 2))
            {
                return "O preço deve ser maior que zero e ter no máximo duas casas decimais";
            }

            if (estoque < 0)
            {
                return "O estoque não pode ser negativo";
            }

            return idEmpresa <= 0 ? "Selecione uma empresa" : null;
        }

        private static ProdutoDTOs Mapear(Produto produto) => new()
        {
            IdProduto = produto.IdProduto,
            CodigoBarras = produto.CodigoBarras,
            Nome = produto.Nome,
            Preco = produto.Preco,
            Estoque = produto.Estoque,
            IdEmpresa = produto.IdEmpresa,
            Ativo = produto.Ativo
        };
    }
}
