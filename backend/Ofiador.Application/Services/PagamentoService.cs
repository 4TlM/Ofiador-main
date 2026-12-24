using Ofiador.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;
using Ofiador.Infrastructure.Data;
using Ofiador.Domain.Entities;
using Ofiador.Infrastructure.Migrations;
using Ofiador.Application.DTOs;
using Ofiador.Application.Interfaces;
namespace Ofiador.Application.Services
{
    public class PagamentoService : IPagamentoService
    {
        private readonly IPagamentoRepository _repository;

        public PagamentoService(IPagamentoRepository repository)
        {
            _repository = repository;  

        }

        public Pagamento PagarParcela(int idParcela, string metodoPagamento)
        {
            var parcela = _repository.BuscarParcela(idParcela);

            if (parcela == null)
            {
                throw new Exception("Parcela não encontrada");
            }

            if (parcela.Pago) 
            {
                throw new Exception("Parcela já foi Paga");
            }

            if (parcela.Fatura == null)
            {
                throw new Exception("Fatura não encontrada");
            }

            var saldoDevedor = Math.Max(
                0m,
                parcela.Fatura.Total - parcela.Fatura.Pagamentos.Sum(p => p.ValorPago));
            if (parcela.ValorParcela > saldoDevedor)
            {
                throw new Exception("O valor da parcela não pode ser maior que o saldo da fatura");
            }

            //Atualizar Parcela
            parcela.Pago = true;

            parcela.Status = Statusparcela.Pago;

            parcela.Compra.ParcelasPagas += 1;

            parcela.DataPagamento = DateTime.UtcNow;

            _repository.Salvar();

            //Cria Pagamento
            var pagamento = new Pagamento
            {
                Data_Pagamento = DateTime.UtcNow,

                ValorPago = parcela.ValorParcela,


                MetodoPagamento = metodoPagamento,

                IdFatura = parcela.IdFatura
            };

           parcela.Fatura.Pagamentos.Add(pagamento);
           _repository.AdicionarPagamento(pagamento);

            var totalPago = parcela.Fatura.Pagamentos.Sum(p => p.ValorPago);
            if (totalPago == 0m)
            {
                parcela.Fatura.Status = "PENDENTE";
            }
            else if (totalPago < parcela.Fatura.Total)
            {
                parcela.Fatura.Status = "PARCIAL";
            }
            else
            {
                parcela.Fatura.Status = "PAGO";
            }
            _repository.Salvar();

            return pagamento;
        }

        //Buscar Parcelas Pendentes
        public List<ParcelaDTO>BuscarParcelasPendentes(
            int? clienteId,
            int? mes,
            int? ano
            )
        {
            var parcelas = _repository.BuscarParecelaPendente(
                clienteId,
                mes,
                ano
                );

            return parcelas.Select(cp=>
            new ParcelaDTO
            {
                IdCompraParcela = cp.idCompraParcela,

                NumeroParcela = cp.NumeroParcela,

                ValorParcela = cp.ValorParcela,

                Status = cp.Status.ToString(),

                Pago = cp.Pago,

                Datapagamento = cp.DataPagamento,

                DataCompra = cp.Compra.Data_Compra,

                Cliente = cp.Compra.Cliente.Nome
            }).ToList();
        }

        //Pagar Fatura
        public Pagamento PagarFatura(int idFatura, string metodoPagamento, decimal? valorPago = null)
        {
            var fatura = _repository.BuscarFatura(idFatura);

            if(fatura == null)
            {
                throw new Exception("Fatura não encontrada");
            }

            var totalPagoAnterior = fatura.Pagamentos.Sum(p => p.ValorPago);
            var saldoDevedor = Math.Max(0m, fatura.Total - totalPagoAnterior);

            if (saldoDevedor == 0m)
            {
                throw new Exception("Fatura já foi paga");
            }

            var valorPagamento = valorPago ?? saldoDevedor;
            if (valorPagamento <= 0m)
            {
                throw new Exception("O valor do pagamento deve ser maior que zero");
            }

            if (valorPagamento != decimal.Round(valorPagamento, 2))
            {
                throw new Exception("O valor do pagamento deve ter no máximo duas casas decimais");
            }

            if (valorPagamento > saldoDevedor)
            {
                throw new Exception("O valor do pagamento não pode ser maior que o saldo da fatura");
            }

            var quitacaoTotal = valorPagamento == saldoDevedor;

            var pagamento = new Pagamento
            {
                Data_Pagamento = DateTime.UtcNow,

                ValorPago = valorPagamento,

                MetodoPagamento = metodoPagamento,

                IdFatura = fatura.IdFatura,
            };

            fatura.Pagamentos.Add(pagamento);
            fatura.Status = quitacaoTotal ? "PAGO" : "PARCIAL";

            if (quitacaoTotal)
            {
                foreach (var parcela in fatura.CompraParcelas.Where(p => !p.Pago))
                {
                    parcela.Pago = true;
                    parcela.Compra.ParcelasPagas += 1;
                    parcela.Status = Statusparcela.Pago;
                    parcela.DataPagamento = DateTime.UtcNow;
                }
            }

            _repository.AdicionarPagamento(pagamento);

            _repository.Salvar();

            return pagamento;
        }
    }
}
