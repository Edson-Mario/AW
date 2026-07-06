using System.Net;
using System.Net.Mail;
using NzolaNet.API.Interfaces;
using System.Net.Http.Headers;
using System.Text.Json;

namespace NzolaNet.API.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendEmailAsync(string to, string subject, string htmlBody)
        {
            var host = _config["Email:SmtpHost"] ?? "localhost";
            var portStr = _config["Email:Port"] ?? "25";
            var user = _config["Email:Username"] ?? string.Empty;
            var pass = _config["Email:Password"] ?? string.Empty;
            var from = _config["Email:From"] ?? "no-reply@nzolanet.com";
            var enableSsl = bool.TryParse(_config["Email:EnableSsl"], out var ssl) && ssl;
            var useDevMode = bool.TryParse(_config["Email:UseDevMode"], out var dm) && dm;

            // If SendGrid API key provided, use SendGrid
            var sendGridKey = _config["Email:SendGridApiKey"] ?? string.Empty;

            if (useDevMode)
            {
                Console.WriteLine("[DEV EMAIL] To: " + to);
                Console.WriteLine("[DEV EMAIL] Subject: " + subject);
                Console.WriteLine("[DEV EMAIL] Body:\n" + htmlBody);
                return;
            }

            if (!string.IsNullOrEmpty(sendGridKey))
            {
                using var httpClient = new HttpClient();
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sendGridKey);
                var payload = new
                {
                    personalizations = new[] { new { to = new[] { new { email = to } } } },
                    from = new { email = from },
                    subject = subject,
                    content = new[] { new { type = "text/html", value = htmlBody } }
                };

                var json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                var res = await httpClient.PostAsync("https://api.sendgrid.com/v3/mail/send", content);
                res.EnsureSuccessStatusCode();
                return;
            }

            if (!int.TryParse(portStr, out var port))
                port = 25;

            using var message = new MailMessage(from, to, subject, htmlBody);
            message.IsBodyHtml = true;

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = enableSsl
            };

            if (!string.IsNullOrEmpty(user))
            {
                client.Credentials = new NetworkCredential(user, pass);
            }

            await client.SendMailAsync(message);
        }
    }
}
