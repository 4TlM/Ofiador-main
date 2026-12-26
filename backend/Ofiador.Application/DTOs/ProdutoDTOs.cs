namespace Ofiador.Application.DTOs
{
    public class ProdutoCreateDTOs
    {
        public string CodigoBarras { get; set; } = string.Empty;

        public string Nome { get; set; } = string.Empty;

        public decimal Preco { get; set; }

        public int Estoque { get; set; }

        public int IdEmpresa { get; set; }
    }

    public class ProdutoUpdateDTOs : ProdutoCreateDTOs
    {
        public bool Ativo { get; set; } = true;
    }

    public class ProdutoDTOs
    {
        public int IdProduto { get; set; }

        public string CodigoBarras { get; set; } = string.Empty;

        public string Nome { get; set; } = string.Empty;

        public decimal Preco { get; set; }

        public int Estoque { get; set; }

        public int IdEmpresa { get; set; }

        public bool Ativo { get; set; }
    }

    public class PdvVendaCreateDTOs
    {
        public int? IdCliente { get; set; }

        public List<PdvItemDTOs> Itens { get; set; } = new();

        public bool PagarAgora { get; set; }

        public string MetodoPagamento { get; set; } = string.Empty;

        public string? NomeNoCupom { get; set; }

        public string? Atendente { get; set; }

        public int Parcelas { get; set; } = 1;

        public DateTime? DataPrimeiroVencimento { get; set; }
    }

    public class PdvItemDTOs
    {
        public int IdProduto { get; set; }

        public int Quantidade { get; set; }
    }

    public class PdvVendaAtualizarDTOs
    {
        public string? NomeNoCupom { get; set; }

        public List<PdvItemAtualizarDTOs> Itens { get; set; } = new();
    }

    public class PdvItemAtualizarDTOs
    {
        public int IdProduto { get; set; }

        public int Quantidade { get; set; }

        public decimal PrecoUnitario { get; set; }
    }

    public class PdvVendaResponseDTOs
    {
        public int IdCompra { get; set; }

        public string CupomToken { get; set; } = string.Empty;

        public string Cliente { get; set; } = string.Empty;

        public decimal ValorTotal { get; set; }

        public string Status { get; set; } = string.Empty;

        public List<PdvItemResponseDTOs> Itens { get; set; } = new();
    }

    public class PdvItemResponseDTOs
    {
        public string Nome { get; set; } = string.Empty;

        public int Quantidade { get; set; }

        public decimal PrecoUnitario { get; set; }

        public decimal Subtotal { get; set; }
    }
}
