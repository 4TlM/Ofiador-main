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
                    IdCompra = compra.IdCompra,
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

        public void AtualizarVenda(int idCompra, PdvVendaAtualizarDTOs dto)
        {
            if (dto.Itens == null || dto.Itens.Count == 0)
            {
                throw new Exception("A venda deve conter pelo menos um produto");
            }

            if (dto.Itens.Any(i =>
                i.IdProduto <= 0 ||
                i.Quantidade <= 0 ||
                i.PrecoUnitario <= 0m ||
                i.PrecoUnitario != decimal.Round(i.PrecoUnitario, 2)))
            {
                throw new Exception("Informe produtos, quantidades e preços válidos");
            }

            if (dto.Itens.Select(i => i.IdProduto).Distinct().Count() != dto.Itens.Count)
            {
                throw new Exception("Cada produto deve aparecer apenas uma vez na venda");
            }

            using var transaction = _context.Database.IsRelational()
                ? _context.Database.BeginTransaction(IsolationLevel.Serializable)
                : null;

            var compra = _context.Compras
                .Include(c => c.Cliente)
                .Include(c => c.Itens)
                .Include(c => c.CompraParcelas)
                .FirstOrDefault(c => c.IdCompra == idCompra);

            if (compra == null || compra.Itens.Count == 0)
            {
                throw new Exception("Venda do PDV não encontrada");
            }
            if (compra.Cancelada)
            {
                throw new Exception("Não é possível editar uma venda cancelada");
            }

            var parcelas = compra.CompraParcelas
                .OrderBy(p => p.DataVencimento)
                .ThenBy(p => p.NumeroParcela)
                .ToList();
            if (parcelas.Count == 0)
            {
                throw new Exception("A venda não possui parcelas para atualizar");
            }

            var faturaIds = parcelas.Select(p => p.IdFatura).Distinct().ToArray();
            var faturas = _context.Faturas
                .Include(f => f.CompraParcelas)
                .Include(f => f.Pagamentos)
                .Where(f => faturaIds.Contains(f.IdFatura))
                .ToDictionary(f => f.IdFatura);

            if (faturas.Values.Any(f => f.Pagamentos.Any(p => p.IdCompra == null)))
            {
                throw new Exception(
                    "Não é possível editar uma venda enquanto houver pagamentos não vinculados nas mesmas faturas");
            }

            var pagamentosDaVenda = _context.Pagamentos
                .Where(p => p.IdCompra == compra.IdCompra)
                .ToList();
            if (compra.PagaNaCompra && pagamentosDaVenda.Count == 0)
            {
                throw new Exception(
                    "O pagamento desta venda não está vinculado; não é possível ajustar o valor com segurança");
            }
            if (compra.PagaNaCompra && pagamentosDaVenda.Count != 1)
            {
                throw new Exception(
                    "A venda deve possuir um único pagamento vinculado para ser editada");
            }

            var produtoIds = compra.Itens.Select(i => i.IdProduto)
                .Concat(dto.Itens.Select(i => i.IdProduto))
                .Distinct()
                .ToArray();
            var produtos = _context.Produtos
                .Where(p => produtoIds.Contains(p.IdProduto))
                .ToDictionary(p => p.IdProduto);
            if (produtos.Count != produtoIds.Length ||
                dto.Itens.Any(i =>
                    !produtos[i.IdProduto].Ativo ||
                    produtos[i.IdProduto].IdEmpresa != compra.IdEmpresa))
            {
                throw new Exception("Todos os produtos devem estar ativos e pertencer à empresa da venda");
            }

            var estoqueDepoisDeRestaurar = produtos.ToDictionary(
                entry => entry.Key,
                entry => entry.Value.Estoque +
                    compra.Itens.Where(i => i.IdProduto == entry.Key).Sum(i => i.Quantidade));
            foreach (var item in dto.Itens)
            {
                if (estoqueDepoisDeRestaurar[item.IdProduto] < item.Quantidade)
                {
                    throw new Exception($"Estoque insuficiente para {produtos[item.IdProduto].Nome}");
                }
            }

            var novoTotal = decimal.Round(
                dto.Itens.Sum(i => i.Quantidade * i.PrecoUnitario),
                2,
                MidpointRounding.AwayFromZero);
            if (novoTotal <= 0m)
            {
                throw new Exception("O valor total da venda deve ser maior que zero");
            }

            foreach (var entry in produtos)
            {
                var quantidadeAnterior = compra.Itens
                    .Where(i => i.IdProduto == entry.Key)
                    .Sum(i => i.Quantidade);
                var quantidadeNova = dto.Itens
                    .Where(i => i.IdProduto == entry.Key)
                    .Sum(i => i.Quantidade);
                entry.Value.Estoque += quantidadeAnterior - quantidadeNova;
            }

            _context.CompraItens.RemoveRange(compra.Itens);
            compra.Itens.Clear();
            foreach (var item in dto.Itens)
            {
                var produto = produtos[item.IdProduto];
                compra.Itens.Add(new CompraItem
                {
                    IdCompra = compra.IdCompra,
                    IdProduto = produto.IdProduto,
                    CodigoBarras = produto.CodigoBarras,
                    NomeProduto = produto.Nome,
                    Quantidade = item.Quantidade,
                    PrecoUnitario = item.PrecoUnitario
                });
            }

            compra.Valor_Total = novoTotal;
            compra.NomeNoCupom = string.IsNullOrWhiteSpace(dto.NomeNoCupom)
                ? compra.Cliente?.Nome ?? "Consumidor final"
                : dto.NomeNoCupom.Trim();

            var valorParcela = decimal.Round(
                novoTotal / parcelas.Count,
                2,
                MidpointRounding.AwayFromZero);
            for (var index = 0; index < parcelas.Count; index++)
            {
                parcelas[index].ValorParcela = index == parcelas.Count - 1
                    ? novoTotal - (valorParcela * (parcelas.Count - 1))
                    : valorParcela;
            }

            foreach (var pagamento in pagamentosDaVenda)
            {
                pagamento.ValorPago = novoTotal;
            }

            AtualizarTotaisEFaturas(faturas.Values);
            _context.SaveChanges();
            transaction?.Commit();
        }

        public void CancelarVenda(int idCompra)
        {
            using var transaction = _context.Database.IsRelational()
                ? _context.Database.BeginTransaction(IsolationLevel.Serializable)
                : null;

            var compra = _context.Compras
                .Include(c => c.Cliente)
                .Include(c => c.Itens)
                .Include(c => c.CompraParcelas)
                .FirstOrDefault(c => c.IdCompra == idCompra);

            if (compra == null || compra.Itens.Count == 0)
            {
                throw new Exception("Venda do PDV não encontrada");
            }
            if (compra.Cancelada)
            {
                throw new Exception("Esta venda já foi cancelada");
            }

            var parcelas = compra.CompraParcelas.ToList();
            var faturaIds = parcelas.Select(p => p.IdFatura).Distinct().ToArray();
            var faturas = _context.Faturas
                .Include(f => f.CompraParcelas)
                .Include(f => f.Pagamentos)
                .Where(f => faturaIds.Contains(f.IdFatura))
                .ToDictionary(f => f.IdFatura);

            if (faturas.Values.Any(f => f.Pagamentos.Any(p => p.IdCompra == null)))
            {
                throw new Exception(
                    "Não é possível cancelar uma venda enquanto houver pagamentos não vinculados nas mesmas faturas");
            }

            var pagamentosDaVenda = _context.Pagamentos
                .Where(p => p.IdCompra == compra.IdCompra)
                .ToList();
            if (compra.PagaNaCompra && pagamentosDaVenda.Count == 0)
            {
                throw new Exception(
                    "O pagamento desta venda não está vinculado; não é possível estorná-lo com segurança");
            }

            var produtos = _context.Produtos
                .Where(p => compra.Itens.Select(i => i.IdProduto).Contains(p.IdProduto))
                .ToDictionary(p => p.IdProduto);
            foreach (var item in compra.Itens)
            {
                produtos[item.IdProduto].Estoque += item.Quantidade;
            }

            foreach (var fatura in faturas.Values)
            {
                var parcelasRemovidas = parcelas
                    .Where(p => p.IdFatura == fatura.IdFatura)
                    .ToList();
                foreach (var parcela in parcelasRemovidas)
                {
                    fatura.CompraParcelas.Remove(parcela);
                }

                var pagamentosRemovidos = pagamentosDaVenda
                    .Where(p => p.IdFatura == fatura.IdFatura)
                    .ToList();
                foreach (var pagamento in pagamentosRemovidos)
                {
                    fatura.Pagamentos.Remove(pagamento);
                }
            }

            _context.CompraParcelas.RemoveRange(parcelas);
            _context.Pagamentos.RemoveRange(pagamentosDaVenda);
            compra.Cancelada = true;

            AtualizarTotaisEFaturas(faturas.Values);
            foreach (var fatura in faturas.Values.Where(
                f => f.CompraParcelas.Count == 0 && f.Pagamentos.Count == 0).ToList())
            {
                _context.Faturas.Remove(fatura);
            }

            _context.SaveChanges();
            transaction?.Commit();
        }

        private void AtualizarTotaisEFaturas(IEnumerable<Fatura> faturas)
        {
            foreach (var fatura in faturas)
            {
                fatura.Total = fatura.CompraParcelas.Sum(p => p.ValorParcela);
                fatura.Parcelas = fatura.CompraParcelas.Count;
                var totalPago = fatura.Pagamentos.Sum(p => p.ValorPago);
                fatura.Status = totalPago >= fatura.Total && totalPago > 0m
                    ? "PAGO"
                    : totalPago > 0m
                        ? "PARCIAL"
                        : "PENDENTE";
            }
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
