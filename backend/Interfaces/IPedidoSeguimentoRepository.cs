using NzolaNet.API.Models;

namespace NzolaNet.API.Interfaces
{
    public interface IPedidoSeguimentoRepository
    {
        Task<PedidoSeguimento?> GetByIdAsync(int id);
        Task<PedidoSeguimento?> GetBySenderAndTargetAsync(int solicitanteId, int destinatarioId);
        Task<IEnumerable<PedidoSeguimento>> GetPendingByDestinatarioAsync(int destinatarioId);
        Task<PedidoSeguimento> CreateAsync(PedidoSeguimento pedido);
        Task UpdateAsync(PedidoSeguimento pedido);
        Task DeleteAsync(int id);
    }
}
