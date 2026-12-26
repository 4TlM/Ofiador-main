namespace Ofiador.Application.DTOs{
public class CompraDTOs
{
    public int IdCompra { get; set; }

    public decimal Valor_Total { get; set; }

    public DateTime Data_Compra { get; set; }

    public string Cliente { get; set; } = string.Empty;

    public int Parcelas { get; set; }

    public string Empresa { get; set; }= string.Empty;

    public bool Cancelada { get; set; }

    public List<ParcelaDTO> ParcelasCompra { get; set; }= new();

    public List<CompraItemDTOs> Itens { get; set; } = new();
    }

public class CompraCriadaDTOs : CompraDTOs
{
    public string CupomToken { get; set; } = string.Empty;
}

public class CompraItemDTOs
{
    public int IdProduto { get; set; }

    public string NomeProduto { get; set; } = string.Empty;

    public string CodigoBarras { get; set; } = string.Empty;

    public int Quantidade { get; set; }

    public decimal PrecoUnitario { get; set; }

    public decimal Subtotal { get; set; }
}
}