using System.ComponentModel.DataAnnotations;
using Ofiador.Domain.Entities;
namespace Ofiador.Application.DTOs
{
    public class ClienteDTOs
    {
        public int IdCliente{get; set;}

        [Required]
        public string Nome {get; set;} = string.Empty;

        public string? Cpf_Cnpj {get; set;}

        public string? Email {get; set;}

        public string? Endereco {get; set;}

        public decimal Limite {get; set;}

        public string? Telefone {get; set;}

        public int IdEmpresa {get; set;}

       
        public string? Empresa { get; set; } 

        public decimal Divida { get; set; }
    }
}