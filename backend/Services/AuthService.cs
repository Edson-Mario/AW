using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using NzolaNet.API.DTOs;
using NzolaNet.API.Interfaces;
using NzolaNet.API.Models;

namespace NzolaNet.API.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUtilizadorRepository _userRepo;
        private readonly IConfiguration _config;
        private readonly IEmailService _emailService;
        private readonly string _frontendBaseUrl;

        public AuthService(IUtilizadorRepository userRepo, IConfiguration config, IEmailService emailService)
        {
            _userRepo = userRepo;
            _config = config;
            _emailService = emailService;
            _frontendBaseUrl = _config["Frontend:BaseUrl"] ?? "http://localhost:4200";
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            if (dto.Senha != dto.ConfirmarSenha)
                throw new InvalidOperationException("As senhas nao coincidem.");

            if (await _userRepo.EmailExistsAsync(dto.Email))
                throw new InvalidOperationException("Este email ja existe no sistema.");

            var user = new Utilizador
            {
                Nome = dto.Nome,
                Email = dto.Email,
                Senha = BCrypt.Net.BCrypt.HashPassword(dto.Senha),
                FotoPerfil = dto.FotoPerfil,
            };

            await _userRepo.CreateAsync(user);

            return new AuthResponseDto
            {
                Id = user.Id,
                Nome = user.Nome,
                Email = user.Email,
                FotoPerfil = user.FotoPerfil,
                Role = user.Role,
                IsActive = user.IsActive,
                Token = GenerateJwtToken(user.Id, user.Email, user.Role)
            };
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var user = await _userRepo.GetByEmailAsync(dto.Email);
            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Senha, user.Senha))
                throw new UnauthorizedAccessException("Email ou senha invalidos.");

            if (!user.IsActive)
                throw new UnauthorizedAccessException("A sua conta foi desativada. Contacte o administrador.");

            return new AuthResponseDto
            {
                Id = user.Id,
                Nome = user.Nome,
                Email = user.Email,
                FotoPerfil = user.FotoPerfil,
                Role = user.Role,
                IsActive = user.IsActive,
                Token = GenerateJwtToken(user.Id, user.Email, user.Role)
            };
        }

        public string GenerateJwtToken(int userId, string email, string role)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Role, role)
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public async Task<DTOs.ForgotPasswordResponseDto> ForgotPasswordAsync(DTOs.ForgotPasswordDto dto)
        {
            var user = await _userRepo.GetByEmailAsync(dto.Email);

            // Do not reveal whether an email exists. If null, return generic message.
            if (user == null)
                return new DTOs.ForgotPasswordResponseDto { Message = "Se o email existir, instrucoes foram enviadas." };

            // generate secure token
            var bytes = new byte[32];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            var token = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(bytes);

            user.PasswordResetToken = token;
            user.PasswordResetExpires = DateTime.UtcNow.AddHours(1);

            await _userRepo.UpdateAsync(user);

            var resetLink = $"{_frontendBaseUrl}/reset-password?email={System.Web.HttpUtility.UrlEncode(user.Email)}&token={System.Web.HttpUtility.UrlEncode(token)}";

            var html = $"<p>Olá {user.Nome},</p><p>Cliquem no link abaixo para redefinir sua senha (válido por 1 hora):</p><p><a href='{resetLink}'>Redefinir senha</a></p>";

            await _emailService.SendEmailAsync(user.Email, "Recuperar senha - NzolaNet", html);

            // In dev mode, return token and link for testing
            var devModeConfig = _config["Email:UseDevMode"];
            Console.WriteLine($"DEBUG: Email:UseDevMode = '{devModeConfig}'");
            var isDevMode = bool.TryParse(devModeConfig, out var dm) && dm;
            Console.WriteLine($"DEBUG: isDevMode = {isDevMode}");
            if (isDevMode)
            {
                return new DTOs.ForgotPasswordResponseDto
                {
                    Message = "(DEV MODE) Se o email existir, instrucoes foram enviadas.",
                    Token = token,
                    ResetLink = resetLink
                };
            }

            return new DTOs.ForgotPasswordResponseDto { Message = "Se o email existir, instrucoes foram enviadas." };
        }

        public async Task ResetPasswordAsync(DTOs.ResetPasswordDto dto)
        {
            if (dto.NovaSenha != dto.ConfirmarSenha)
                throw new InvalidOperationException("As senhas nao coincidem.");

            var user = await _userRepo.GetByEmailAsync(dto.Email);
            if (user == null)
                throw new InvalidOperationException("Token inválido ou expirado.");

            if (string.IsNullOrEmpty(user.PasswordResetToken) || user.PasswordResetToken != dto.Token)
                throw new InvalidOperationException("Token inválido ou expirado.");

            if (!user.PasswordResetExpires.HasValue || user.PasswordResetExpires.Value < DateTime.UtcNow)
                throw new InvalidOperationException("Token expirado.");

            user.Senha = BCrypt.Net.BCrypt.HashPassword(dto.NovaSenha);
            user.PasswordResetToken = null;
            user.PasswordResetExpires = null;

            await _userRepo.UpdateAsync(user);
        }
    }
}
