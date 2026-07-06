using NzolaNet.API.Models;

namespace NzolaNet.API.Interfaces
{
    public interface IUtilizadorRepository
    {
        Task<Utilizador?> GetByIdAsync(int id);
        Task<Utilizador?> GetByEmailAsync(string email);
        Task<IEnumerable<Utilizador>> GetAllAsync();
        Task<Utilizador> CreateAsync(Utilizador utilizador);
        Task UpdateAsync(Utilizador utilizador);
        Task DeleteAsync(int id);
        Task<bool> EmailExistsAsync(string email);
        Task<IEnumerable<Utilizador>> SearchAsync(string query, int page, int pageSize);
        Task<IEnumerable<Utilizador>> GetExploreAsync(int currentUserId, int page, int pageSize);
    }
}
