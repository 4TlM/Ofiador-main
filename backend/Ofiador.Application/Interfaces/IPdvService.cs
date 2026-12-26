using Ofiador.Application.DTOs;

namespace Ofiador.Application.Interfaces
{
    public interface IPdvService
    {
        PdvVendaResponseDTOs RegistrarVenda(PdvVendaCreateDTOs dto);

        void AtualizarVenda(int idCompra, PdvVendaAtualizarDTOs dto);

        void CancelarVenda(int idCompra);
    }
}
