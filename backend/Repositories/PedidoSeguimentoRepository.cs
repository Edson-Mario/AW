using Microsoft.EntityFrameworkCore;
using NzolaNet.API.Data;
using NzolaNet.API.Interfaces;
using NzolaNet.API.Models;

namespace NzolaNet.API.Repositories
{
    public class PedidoSeguimentoRepository : IPedidoSeguimentoRepository
    {
        private readonly NzolaNetDbContext _context;

        public PedidoSeguimentoRepository(NzolaNetDbContext context)
        {
            _context = context;
        }

        public async Task<PedidoSeguimento?> GetByIdAsync(int id)
        {
            return await _context.PedidosSeguimento
                .Include(p => p.Solicitante)
                .Include(p => p.Destinatario)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<PedidoSeguimento?> GetBySenderAndTargetAsync(int solicitanteId, int destinatarioId)
        {
            return await _context.PedidosSeguimento
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.SolicitanteId == solicitanteId && p.DestinatarioId == destinatarioId);
        }

        public async Task<IEnumerable<PedidoSeguimento>> GetPendingByDestinatarioAsync(int destinatarioId)
        {
            return await _context.PedidosSeguimento
                .Include(p => p.Solicitante)
                .AsNoTracking()
                .Where(p => p.DestinatarioId == destinatarioId && p.Status == "pendente")
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
        }

        public async Task<PedidoSeguimento> CreateAsync(PedidoSeguimento pedido)
        {
            _context.PedidosSeguimento.Add(pedido);
            await _context.SaveChangesAsync();
            return pedido;
        }

        public async Task UpdateAsync(PedidoSeguimento pedido)
        {
            _context.PedidosSeguimento.Update(pedido);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var pedido = await _context.PedidosSeguimento.FindAsync(id);
            if (pedido != null)
            {
                _context.PedidosSeguimento.Remove(pedido);
                await _context.SaveChangesAsync();
            }
        }
    }
}
