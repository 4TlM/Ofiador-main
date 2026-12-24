using System.ComponentModel.DataAnnotations;

namespace Ofiador.Domain.Entities
{
    public class Produto
    {
        [Key]
        public int IdProduto { get; set; }

        [Required]
        [MaxLength(80)]
        public string CodigoBarras { get; set; } = string.Empty;

        [Required]
        [MaxLength(160)]
        public string Nome { get; set; } = string.Empty;

        public decimal Preco { get; set; }

        public int Estoque { get; set; }

        public int IdEmpresa { get; set; }

        public Empresa? Empresa { get; set; }

        public bool Ativo { get; set; } = true;
    }
}
