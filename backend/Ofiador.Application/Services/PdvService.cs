using System.Data;
using Microsoft.EntityFrameworkCore;
using Ofiador.Application.DTOs;
using Ofiador.Application.Interfaces;
using Ofiador.Domain.Entities;
using Ofiador.Infrastructure.Data;

namespace Ofiador.Application.Services
{
    public class PdvService : IPdvService
    {
        private readonly ApplicationDbContext _context;
        private readonly ICompraService _compraService;

        public PdvService(ApplicationDbContext context, ICompraService compraService)
        {
            _context = context;
            _compraService = compraService;
        }

        public PdvVendaResponseDTOs RegistrarVenda(PdvVendaCreateDTOs dto)
        {
            if (dto.IdCliente.HasValue && dto.IdCliente.Value <= 0)
            {
                throw new Exception("Cliente inválido");
            }

            if (!dto.IdCliente.HasValue && !dto.PagarAgora)
            {
                throw new Exception("Selecione um cliente para adicionar a venda à conta");
            }

            if (dto.Itens.Count == 0 || dto.Itens.Any(i => i.IdProduto <= 0 || i.Quantidade <= 0))
            {
                throw new Exception("Adicione produtos válidos à venda");
            }

            if (!dto.PagarAgora && (dto.Parcelas < 1 || dto.Parcelas > 24))
            {
                throw new Exception("A quantidade de parcelas deve estar entre 1 e 24");
            }

            if (dto.PagarAgora && string.IsNullOrWhiteSpace(dto.MetodoPagamento))
            {
                throw new Exception("Selecione o método de pagamento");
            }

            using var transaction = _context.Database.IsRelational()
                ? _context.Database.BeginTransaction(IsolationLevel.Serializable)
                : null;

            Cliente? cliente = dto.IdCliente.HasValue
                ? _context.Clientes.FirstOrDefault(c => c.IdCliente == dto.IdCliente.Value)
                : null;

            if (dto.IdCliente.HasValue && cliente == null)
            {
                throw new Exception("Cliente não encontrado");
            }

            var quantidades = dto.Itens
                .GroupBy(i => i.IdProduto)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantidade));
            var produtos = _context.Produtos
                .Where(p => quantidades.Keys.Contains(p.IdProduto) &&
                    p.Ativo)
                .ToDictionary(p => p.IdProduto);

            if (produtos.Count != quantidades.Count)
            {
                throw new Exception("Um ou mais produtos não existem ou estão inativos");
            }

            var empresasProdutos = produtos.Values
                .Select(p => p.IdEmpresa)
                .Distinct()
                .ToList();
            if (empresasProdutos.Count != 1)
            {
                throw new Exception("A venda deve conter produtos de uma única empresa");
            }

            var idEmpresa = empresasProdutos[0];
            if (cliente != null && cliente.IdEmpresa != idEmpresa)
            {
                throw new Exception("Os produtos não pertencem à empresa do cliente");
            }

            foreach (var (idProduto, quantidade) in quantidades)
            {
                if (produtos[idProduto].Estoque < quantidade)
                {
                    throw new Exception($"Estoque insuficiente para {produtos[idProduto].Nome}");
                }
            }

            cliente ??= ObterOuCriarConsumidorFinal(idEmpresa);

            decimal dividaAtual = 0m;
            if (!dto.PagarAgora)
            {
                dividaAtual = _context.Faturas
                    .Where(f => f.IdCliente == cliente.IdCliente)
                    .Include(f => f.Pagamentos)
                    .ToList()
                    .Sum(f => Math.Max(0m, f.Total - f.Pagamentos.Sum(p => p.ValorPago)));
            }

            var itens = quantidades.Select(entry =>
            {
                var produto = produtos[entry.Key];
                return new CompraItem
                {
                    IdProduto = produto.IdProduto,
                    CodigoBarras = produto.CodigoBarras,
                    NomeProduto = produto.Nome,
                    Quantidade = entry.Value,
                    PrecoUnitario = produto.Preco
                };
            }).ToList();

            var valorTotal = decimal.Round(
                itens.Sum(i => i.Quantidade * i.PrecoUnitario),
                2,
                MidpointRounding.AwayFromZero);

            if (!dto.PagarAgora)
            {
                if (dividaAtual + valorTotal > cliente.Limite)
                {
                    throw new Exception("Limite do cliente excedido");
                }
            }

            foreach (var (idProduto, quantidade) in quantidades)
            {
                produtos[idProduto].Estoque -= quantidade;
            }

            var dataCompra = DateTime.UtcNow;
            DateTime? primeiroVencimento = null;
            if (!dto.PagarAgora && dto.DataPrimeiroVencimento.HasValue)
            {
                var dataInformada = DateTime.SpecifyKind(
                    dto.DataPrimeiroVencimento.Value.Date,
                    DateTimeKind.Utc);
                primeiroVencimento = dataInformada.Date == dataCompra.Date && dataInformada < dataCompra
                    ? dataCompra
                    : dataInformada;
            }

            var compra = _compraService.CriarCompra(new Compra
            {
                IdCliente = cliente.IdCliente,
                IdEmpresa = cliente.IdEmpresa,
                Valor_Total = valorTotal,
                Data_Compra = dataCompra,
                Parcelas = dto.PagarAgora ? 1 : dto.Parcelas,
                NomeNoCupom = string.IsNullOrWhiteSpace(dto.NomeNoCupom)
                    ? cliente.Nome
                    : dto.NomeNoCupom.Trim(),
                Atendente = string.IsNullOrWhiteSpace(dto.Atendente)
                    ? "ADMIN"
                    : dto.Atendente.Trim(),
                PagaNaCompra = dto.PagarAgora,
                MetodoPagamento = dto.PagarAgora
                    ? dto.MetodoPagamento.Trim()
                    : null,
                DataPrimeiroVencimento = dto.PagarAgora
                    ? dataCompra
                    : primeiroVencimento
            }, validarLimiteCredito: !dto.PagarAgora);

            foreach (var item in itens)
            {
                item.IdCompra = compra.IdCompra;
                _context.CompraItens.Add(item);
            }

            if (dto.PagarAgora)
            {
                var parcela = compra.CompraParcelas.Single(p => p.NumeroParcela == 1);
                parcela.Pago = true;
                parcela.Status = Statusparcela.Pago;
                parcela.DataPagamento = DateTime.UtcNow;
                compra.ParcelasPagas = 1;

                _context.Pagamentos.Add(new Pagamento
                {
                    IdFatura = parcela.IdFatura,
                    Data_Pagamento = DateTime.UtcNow,
                    ValorPago = valorTotal,
                    MetodoPagamento = dto.MetodoPagamento.Trim()
                });
            }

            _context.SaveChanges();

            if (dto.PagarAgora)
            {
                var parcela = compra.CompraParcelas.Single(p => p.NumeroParcela == 1);
                var fatura = _context.Faturas.Single(f => f.IdFatura == parcela.IdFatura);
                var existemParcelasPendentes = _context.CompraParcelas
                    .Any(p => p.IdFatura == fatura.IdFatura && !p.Pago);
                var totalPago = _context.Pagamentos
                    .Where(p => p.IdFatura == fatura.IdFatura)
                    .Sum(p => (decimal?)p.ValorPago) ?? 0m;

                fatura.Status = !existemParcelasPendentes
                    ? "PAGO"
                    : totalPago > 0m ? "PARCIAL" : "PENDENTE";
                _context.SaveChanges();
            }

            transaction?.Commit();

            return new PdvVendaResponseDTOs
            {
                IdCompra = compra.IdCompra,
                CupomToken = compra.CupomToken ?? string.Empty,
                Cliente = cliente.Nome,
                ValorTotal = valorTotal,
                Status = dto.PagarAgora ? "PAGO" : "PENDENTE",
                Itens = itens.Select(i => new PdvItemResponseDTOs
                {
                    Nome = i.NomeProduto,
                    Quantidade = i.Quantidade,
                    PrecoUnitario = i.PrecoUnitario,
                    Subtotal = i.Subtotal
                }).ToList()
            };
        }

        private Cliente ObterOuCriarConsumidorFinal(int idEmpresa)
        {
            var cliente = _context.Clientes.FirstOrDefault(c =>
                c.IdEmpresa == idEmpresa && c.IsConsumidorFinal);
            if (cliente != null)
            {
                return cliente;
            }

            cliente = new Cliente
            {
                Nome = "Consumidor final",
                Cpf_Cnpj = $"PDV-CONSUMIDOR-{idEmpresa}",
                Limite = 0m,
                IdEmpresa = idEmpresa,
                IsConsumidorFinal = true
            };

            _context.Clientes.Add(cliente);
            _context.SaveChanges();
            return cliente;
        }
    }
}
