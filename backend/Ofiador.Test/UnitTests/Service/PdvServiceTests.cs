using Microsoft.EntityFrameworkCore;
using Ofiador.Application.DTOs;
using Ofiador.Application.Services;
using Ofiador.Domain.Entities;
using Ofiador.Infrastructure.Data;
using Ofiador.Infrastructure.Repository;

namespace Ofiador.Test.UnitTests.Service
{
    public class PdvServiceTests
    {
        [Fact]
        public void RegistrarVenda_DeveBaixarEstoqueEAdicionarItensNaConta()
        {
            using var context = CriarContexto();
            var service = CriarService(context);

            var venda = service.RegistrarVenda(new PdvVendaCreateDTOs
            {
                IdCliente = 1,
                Itens = new List<PdvItemDTOs>
                {
                    new() { IdProduto = 1, Quantidade = 2 }
                },
                Parcelas = 2,
                NomeNoCupom = "Nome do cupom",
                Atendente = "Caixa 1"
            });

            Assert.Equal(50m, venda.ValorTotal);
            Assert.Equal("PENDENTE", venda.Status);
            Assert.Equal(64, venda.CupomToken.Length);
            Assert.Equal(2, context.Produtos.Single().Estoque);
            Assert.Equal(1, context.CompraItens.Count());
            Assert.Equal(2, context.CompraParcelas.Count());
            Assert.Equal("Nome do cupom", context.Compras.Single().NomeNoCupom);
            Assert.Equal("Caixa 1", context.Compras.Single().Atendente);
            Assert.False(context.Compras.Single().PagaNaCompra);
        }

        [Fact]
        public void RegistrarVenda_PagamentoImediatoDeveQuitarParcelaESalvarPagamento()
        {
            using var context = CriarContexto(limiteCliente: 0m);
            var service = CriarService(context);

            var venda = service.RegistrarVenda(new PdvVendaCreateDTOs
            {
                IdCliente = 1,
                Itens = new List<PdvItemDTOs>
                {
                    new() { IdProduto = 1, Quantidade = 1 }
                },
                PagarAgora = true,
                MetodoPagamento = "PIX"
            });

            Assert.Equal("PAGO", venda.Status);
            Assert.Equal(1, context.Pagamentos.Count());
            Assert.Equal(25m, context.Pagamentos.Single().ValorPago);
            Assert.True(context.CompraParcelas.Single().Pago);
            Assert.Equal("PAGO", context.Faturas.Single().Status);
            Assert.True(context.Compras.Single().PagaNaCompra);
            Assert.Equal("PIX", context.Compras.Single().MetodoPagamento);
        }

        [Fact]
        public void RegistrarVenda_PagamentoImediatoSemClienteDeveUsarConsumidorFinal()
        {
            using var context = CriarContexto();
            var service = CriarService(context);

            var venda = service.RegistrarVenda(new PdvVendaCreateDTOs
            {
                Itens = new List<PdvItemDTOs>
                {
                    new() { IdProduto = 1, Quantidade = 1 }
                },
                PagarAgora = true,
                MetodoPagamento = "dinheiro"
            });

            var consumidorFinal = context.Clientes.Single(c => c.IsConsumidorFinal);
            Assert.Equal("Consumidor final", venda.Cliente);
            Assert.Equal(1, consumidorFinal.IdEmpresa);
            Assert.Equal("PAGO", venda.Status);
            Assert.Equal(25m, context.Pagamentos.Single().ValorPago);
            Assert.True(context.CompraParcelas.Single().Pago);
            Assert.Equal(3, context.Produtos.Single().Estoque);
            Assert.DoesNotContain(
                new ClienteRepository(context).ListarClientes(),
                cliente => cliente.IsConsumidorFinal);
        }

        [Fact]
        public async Task ClienteDivida_DeveSubtrairPagamentoParcialDaFatura()
        {
            using var context = CriarContexto();
            var fatura = new Fatura
            {
                IdCliente = 1,
                Total = 100m,
                Cliente = context.Clientes.Single()
            };
            fatura.Pagamentos.Add(new Pagamento { ValorPago = 35m });
            context.Faturas.Add(fatura);
            await context.SaveChangesAsync();

            var repository = new ClienteRepository(context);

            Assert.Equal(65m, await repository.GetDivida(1));
            Assert.Equal(65m, repository.GetDividaSync(1));
        }

        [Fact]
        public void AtualizarVenda_DeveAtualizarItensTotalPagamentoEEstoque()
        {
            using var context = CriarContexto();
            var service = CriarService(context);
            var venda = service.RegistrarVenda(new PdvVendaCreateDTOs
            {
                IdCliente = 1,
                Itens = [new() { IdProduto = 1, Quantidade = 1 }],
                PagarAgora = true,
                MetodoPagamento = "dinheiro"
            });

            service.AtualizarVenda(venda.IdCompra, new PdvVendaAtualizarDTOs
            {
                NomeNoCupom = "Cliente corrigido",
                Itens = [new() { IdProduto = 1, Quantidade = 2, PrecoUnitario = 30m }]
            });

            Assert.Equal(2, context.Produtos.Single().Estoque);
            Assert.Equal(60m, context.Compras.Single().Valor_Total);
            Assert.Equal("Cliente corrigido", context.Compras.Single().NomeNoCupom);
            Assert.Equal(60m, context.Pagamentos.Single().ValorPago);
            Assert.Equal(60m, context.Faturas.Single().Total);
            Assert.Equal(2, context.CompraItens.Single().Quantidade);
            Assert.Equal(30m, context.CompraItens.Single().PrecoUnitario);
        }

        [Fact]
        public void CancelarVenda_DeveEstornarPagamentoExcluirFaturaEReporEstoque()
        {
            using var context = CriarContexto();
            var service = CriarService(context);
            var venda = service.RegistrarVenda(new PdvVendaCreateDTOs
            {
                IdCliente = 1,
                Itens = [new() { IdProduto = 1, Quantidade = 1 }],
                PagarAgora = true,
                MetodoPagamento = "dinheiro"
            });

            service.CancelarVenda(venda.IdCompra);

            Assert.Equal(4, context.Produtos.Single().Estoque);
            Assert.True(context.Compras.Single().Cancelada);
            Assert.Empty(context.Pagamentos);
            Assert.Empty(context.CompraParcelas);
            Assert.Empty(context.Faturas);
        }

        [Fact]
        public void CancelarVenda_DeveBloquearQuandoExistemPagamentosNaoVinculados()
        {
            using var context = CriarContexto();
            var service = CriarService(context);
            var venda = service.RegistrarVenda(new PdvVendaCreateDTOs
            {
                IdCliente = 1,
                Itens = [new() { IdProduto = 1, Quantidade = 1 }],
                PagarAgora = true,
                MetodoPagamento = "dinheiro"
            });
            context.Pagamentos.Add(new Pagamento
            {
                IdFatura = context.Faturas.Single().IdFatura,
                ValorPago = 5m,
                MetodoPagamento = "PIX",
                Data_Pagamento = DateTime.UtcNow
            });
            context.SaveChanges();

            var erro = Assert.Throws<Exception>(() => service.CancelarVenda(venda.IdCompra));

            Assert.Contains("pagamentos não vinculados", erro.Message);
            Assert.Equal(3, context.Produtos.Single().Estoque);
            Assert.False(context.Compras.Single().Cancelada);
            Assert.Equal(2, context.Pagamentos.Count());
            Assert.Single(context.CompraParcelas);
        }

        [Fact]
        public void RegistrarVenda_SemClienteNaoPodeAdicionarVendaAConta()
        {
            using var context = CriarContexto();
            var service = CriarService(context);

            var erro = Assert.Throws<Exception>(() => service.RegistrarVenda(
                new PdvVendaCreateDTOs
                {
                    Itens = new List<PdvItemDTOs>
                    {
                        new() { IdProduto = 1, Quantidade = 1 }
                    }
                }));

            Assert.Contains("Selecione um cliente", erro.Message);
            Assert.Empty(context.Compras);
        }

        [Fact]
        public void RegistrarVenda_DeveRecusarVendaAcimaDoEstoqueSemAlterarDados()
        {
            using var context = CriarContexto();
            var service = CriarService(context);

            var erro = Assert.Throws<Exception>(() => service.RegistrarVenda(
                new PdvVendaCreateDTOs
                {
                    IdCliente = 1,
                    Itens = new List<PdvItemDTOs>
                    {
                        new() { IdProduto = 1, Quantidade = 5 }
                    }
                }));

            Assert.Contains("Estoque insuficiente", erro.Message);
            Assert.Equal(4, context.Produtos.Single().Estoque);
            Assert.Empty(context.Compras);
        }

        private static ApplicationDbContext CriarContexto(decimal limiteCliente = 100m)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var context = new ApplicationDbContext(options);
            var empresa = new Empresa
            {
                IdEmpresa = 1,
                Nome = "Empresa de teste",
                Cnpj = "12345678000199"
            };
            context.Empresas.Add(empresa);
            context.Clientes.Add(new Cliente
            {
                IdCliente = 1,
                Nome = "Cliente de teste",
                Cpf_Cnpj = "12345678901",
                IdEmpresa = 1,
                Empresa = empresa,
                Limite = limiteCliente
            });
            context.Produtos.Add(new Produto
            {
                IdProduto = 1,
                CodigoBarras = "7890000000001",
                Nome = "Produto de teste",
                Preco = 25m,
                Estoque = 4,
                IdEmpresa = 1,
                Empresa = empresa
            });
            context.SaveChanges();
            return context;
        }

        private static PdvService CriarService(ApplicationDbContext context)
        {
            var repository = new CompraRepository(context);
            var compraService = new CompraService(repository);
            return new PdvService(context, compraService);
        }
    }
}
