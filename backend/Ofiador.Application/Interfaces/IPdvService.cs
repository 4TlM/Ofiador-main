using Ofiador.Application.DTOs;

namespace Ofiador.Application.Interfaces
{
    public interface IPdvService
    {
        PdvVendaResponseDTOs RegistrarVenda(PdvVendaCreateDTOs dto);
    }
}
