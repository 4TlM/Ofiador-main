using Ofiador.Domain.Entities;

namespace Ofiador.Application.DTOs
{
    public class CompraCupomDTOs
    {
        public string CupomToken { get; set; } = string.Empty;
        public int IdCompra { get; set; }
        public int IdEmpresa { get; set; }
        public DateTime DataCompra { get; set; }
        public string Empresa { get; set; } = string.Empty;
        public string CnpjEmpresa { get; set; } = string.Empty;
        public string? EnderecoEmpresa { get; set; }
        public string? TelefoneEmpresa { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public string? DocumentoCliente { get; set; }
        public string? EnderecoCliente { get; set; }
        public string NomeNoCupom { get; set; } = string.Empty;
        public string Atendente { get; set; } = string.Empty;
        public decimal ValorTotal { get; set; }
        public decimal Entrada { get; set; }
        public decimal Acrescimo { get; set; }
        public int Parcelas { get; set; }
        public decimal Restante { get; set; }
        public bool PagaNaCompra { get; set; }
        public bool Cancelada { get; set; }
        public string? MetodoPagamento { get; set; }
        public List<CompraCupomItemDTOs> Itens { get; set; } = new();

        public static CompraCupomDTOs FromCompra(Compra compra)
        {
            var nomeCliente = compra.Cliente?.Nome ?? "Consumidor final";
            var itens = compra.Itens
                .Select(item => new CompraCupomItemDTOs
                {
                    Descricao = item.NomeProduto,
                    IdProduto = item.IdProduto,
                    Quantidade = item.Quantidade,
                    ValorUnitario = item.PrecoUnitario,
                    Total = item.Subtotal
                })
                .ToList();

            if (itens.Count == 0)
            {
                itens.Add(new CompraCupomItemDTOs
                {
                    Descricao = "Compra a prazo",
                    Quantidade = 1,
                    ValorUnitario = compra.Valor_Total,
                    Total = compra.Valor_Total
                });
            }

            return new CompraCupomDTOs
            {
                CupomToken = compra.CupomToken ?? string.Empty,
                IdCompra = compra.IdCompra,
                IdEmpresa = compra.IdEmpresa,
                DataCompra = compra.Data_Compra,
                Empresa = compra.Empresa?.Nome ?? string.Empty,
                CnpjEmpresa = compra.Empresa?.Cnpj ?? string.Empty,
                EnderecoEmpresa = compra.Empresa?.Endereco,
                TelefoneEmpresa = compra.Empresa?.Telefone,
                Cliente = nomeCliente,
                DocumentoCliente = compra.Cliente?.Cpf_Cnpj,
                EnderecoCliente = compra.Cliente?.Endereco,
                NomeNoCupom = string.IsNullOrWhiteSpace(compra.NomeNoCupom)
                    ? nomeCliente
                    : compra.NomeNoCupom,
                Atendente = compra.Atendente ?? "ADMIN",
                ValorTotal = compra.Valor_Total,
                Entrada = compra.PagaNaCompra ? compra.Valor_Total : 0m,
                Acrescimo = 0m,
                Parcelas = compra.Parcelas,
                Restante = compra.PagaNaCompra ? 0m : compra.Valor_Total,
                PagaNaCompra = compra.PagaNaCompra,
                Cancelada = compra.Cancelada,
                MetodoPagamento = compra.MetodoPagamento,
                Itens = itens
            };
        }
    }

    public class CompraCupomItemDTOs
    {
        public int IdProduto { get; set; }

        public string Descricao { get; set; } = string.Empty;
        public int Quantidade { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal Total { get; set; }
    }
}
