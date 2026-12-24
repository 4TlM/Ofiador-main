using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ofiador.Domain.Entities
{
    [Table("CompraItens")]
    public class CompraItem
    {
        [Key]
        public int IdCompraItem { get; set; }

        public int IdCompra { get; set; }

        public Compra? Compra { get; set; }

        public int IdProduto { get; set; }

        public Produto? Produto { get; set; }

        [Required]
        [MaxLength(80)]
        public string CodigoBarras { get; set; } = string.Empty;

        [Required]
        [MaxLength(160)]
        public string NomeProduto { get; set; } = string.Empty;

        public int Quantidade { get; set; }

        [Column(TypeName = "numeric(10,2)")]
        public decimal PrecoUnitario { get; set; }

        [NotMapped]
        public decimal Subtotal => Quantidade * PrecoUnitario;
    }
}
