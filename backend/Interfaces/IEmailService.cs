using System.Threading.Tasks;

namespace NzolaNet.API.Interfaces
{
    public interface IEmailService
    {
        Task SendEmailAsync(string to, string subject, string htmlBody);
    }
}
