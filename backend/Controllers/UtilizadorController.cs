using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NzolaNet.API.DTOs;
using NzolaNet.API.Interfaces;
using NzolaNet.API.Models;
using NzolaNet.API.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace NzolaNet.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UtilizadorController : ControllerBase
    {
        private readonly IUtilizadorRepository _userRepo;
        private readonly ISeguidorRepository _seguidorRepo;
        private readonly IPublicacaoRepository _pubRepo;
        private readonly INotificacaoRepository _notifRepo;
        private readonly IPedidoSeguimentoRepository _pedidoRepo;
        private readonly IHubContext<NzolaNetHub> _hub;
        private readonly IFileService _fileService;

        public UtilizadorController(
            IUtilizadorRepository userRepo,
            ISeguidorRepository seguidorRepo,
            IPublicacaoRepository pubRepo,
            INotificacaoRepository notifRepo,
            IPedidoSeguimentoRepository pedidoRepo,
            IHubContext<NzolaNetHub> hub,
            IFileService fileService)
        {
            _userRepo = userRepo;
            _seguidorRepo = seguidorRepo;
            _pubRepo = pubRepo;
            _notifRepo = notifRepo;
            _pedidoRepo = pedidoRepo;
            _hub = hub;
            _fileService = fileService;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<UserDto>> GetById(int id)
        {
            var user = await _userRepo.GetByIdAsync(id);
            if (user == null) return NotFound();

            var currentUserId = GetCurrentUserId();
            var isOwner = currentUserId == id;

            if (!isOwner && user.Privacidade == "privado")
            {
                var isFollowing = await _seguidorRepo.GetAsync(currentUserId, id) != null;
                if (!isFollowing)
                {
                    var pendingRequest = await _pedidoRepo.GetBySenderAndTargetAsync(currentUserId, id);
                    return Ok(new UserDto
                    {
                        Id = user.Id,
                        Nome = user.Nome,
                        FotoPerfil = user.FotoPerfil,
                        Privacidade = user.Privacidade,
                        Role = user.Role,
                        IsActive = user.IsActive,
                        IsFollowing = false,
                        IsRequestPending = pendingRequest?.Status == "pendente"
                    });
                }
            }

            var isFollowingUser = !isOwner
                ? await _seguidorRepo.GetAsync(currentUserId, id) != null
                : false;

            return Ok(new UserDto
            {
                Id = user.Id,
                Nome = user.Nome,
                Email = user.Email,
                FotoPerfil = user.FotoPerfil,
                Privacidade = user.Privacidade,
                Role = user.Role,
                IsActive = user.IsActive,
                PublicacoesCount = await _pubRepo.CountByUtilizadorAsync(id),
                SeguidoresCount = await _seguidorRepo.CountSeguidoresAsync(id),
                SeguindoCount = await _seguidorRepo.CountSeguindoAsync(id),
                IsFollowing = isFollowingUser
            });
        }

        [HttpPut("profile")]
        public async Task<ActionResult<UserDto>> UpdateProfile(UpdateProfileDto dto)
        {
            var userId = GetCurrentUserId();
            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null) return NotFound();

            if (dto.Nome != null) user.Nome = dto.Nome;
            if (dto.FotoPerfil != null) user.FotoPerfil = dto.FotoPerfil;
            if (dto.Privacidade != null) user.Privacidade = dto.Privacidade;

            await _userRepo.UpdateAsync(user);

            return Ok(new UserDto
            {
                Id = user.Id,
                Nome = user.Nome,
                Email = user.Email,
                FotoPerfil = user.FotoPerfil,
                Privacidade = user.Privacidade,
                Role = user.Role,
                IsActive = user.IsActive
            });
        }

        [HttpPost("{id}/follow")]
        public async Task<IActionResult> Follow(int id)
        {
            var userId = GetCurrentUserId();
            if (userId == id) return BadRequest(new { message = "Não pode seguir a si mesmo." });

            var targetUser = await _userRepo.GetByIdAsync(id);
            if (targetUser == null) return NotFound(new { message = "Utilizador não encontrado." });

            var existing = await _seguidorRepo.GetAsync(userId, id);
            if (existing != null)
                return BadRequest(new { message = "Já está a seguir este utilizador." });

            if (targetUser.Privacidade == "privado")
            {
                var existingRequest = await _pedidoRepo.GetBySenderAndTargetAsync(userId, id);
                if (existingRequest != null)
                {
                    if (existingRequest.Status == "pendente")
                        return BadRequest(new { message = "Já solicitou seguir este utilizador. Aguarde aprovação." });
                    if (existingRequest.Status == "rejeitado")
                        return BadRequest(new { message = "O seu pedido de seguimento foi rejeitado." });
                }

                await _pedidoRepo.CreateAsync(new PedidoSeguimento
                {
                    SolicitanteId = userId,
                    DestinatarioId = id,
                    Status = "pendente"
                });

                var currentUser = await _userRepo.GetByIdAsync(userId);
                var notif = await _notifRepo.CreateAsync(new Notificacao
                {
                    UtilizadorId = id,
                    Tipo = "seguidor",
                    Mensagem = $"{currentUser?.Nome} quer seguir-te"
                });

                var unreadCount = await _notifRepo.CountUnreadAsync(id);
                await _hub.Clients.All.SendAsync("NewNotification", new NotificationDto
                {
                    Id = notif.Id,
                    UtilizadorId = notif.UtilizadorId,
                    Tipo = notif.Tipo,
                    Mensagem = notif.Mensagem,
                    Lida = notif.Lida,
                    CreatedAt = notif.CreatedAt
                }, unreadCount);

                return Ok(new { message = "Pedido de seguimento enviado." });
            }

            await _seguidorRepo.CreateAsync(new Seguidor
            {
                SeguidorId = userId,
                SeguidoId = id
            });

            var currentUser2 = await _userRepo.GetByIdAsync(userId);
            var notif2 = await _notifRepo.CreateAsync(new Notificacao
            {
                UtilizadorId = id,
                Tipo = "seguidor",
                Mensagem = $"{currentUser2?.Nome} começou a seguir-te"
            });

            var unreadCount2 = await _notifRepo.CountUnreadAsync(id);
            await _hub.Clients.All.SendAsync("NewNotification", new NotificationDto
            {
                Id = notif2.Id,
                UtilizadorId = notif2.UtilizadorId,
                Tipo = notif2.Tipo,
                Mensagem = notif2.Mensagem,
                Lida = notif2.Lida,
                CreatedAt = notif2.CreatedAt
            }, unreadCount2);

            return Ok(new { message = "Agora está a seguir este utilizador." });
        }

        [HttpDelete("{id}/unfollow")]
        public async Task<IActionResult> Unfollow(int id)
        {
            var userId = GetCurrentUserId();

            await _seguidorRepo.DeleteAsync(userId, id);

            var pendingRequest = await _pedidoRepo.GetBySenderAndTargetAsync(userId, id);
            if (pendingRequest != null)
            {
                await _pedidoRepo.DeleteAsync(pendingRequest.Id);
            }

            return Ok(new { message = "Deixou de seguir este utilizador." });
        }

        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<UserDto>>> Search(
            [FromQuery] string q,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
                return Ok(Enumerable.Empty<UserDto>());

            var users = await _userRepo.SearchAsync(q, page, pageSize);
            var seguindoIds = await _seguidorRepo.GetSeguindoIdsAsync(userId);

            var result = new List<UserDto>();
            foreach (var u in users)
            {
                result.Add(new UserDto
                {
                    Id = u.Id,
                    Nome = u.Nome,
                    FotoPerfil = u.FotoPerfil,
                    Privacidade = u.Privacidade,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    IsFollowing = seguindoIds.Contains(u.Id),
                    SeguidoresCount = await _seguidorRepo.CountSeguidoresAsync(u.Id)
                });
            }

            return Ok(result);
        }

        [HttpGet("explore")]
        public async Task<ActionResult<IEnumerable<UserDto>>> Explore(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var userId = GetCurrentUserId();
            var users = await _userRepo.GetExploreAsync(userId, page, pageSize);
            var seguindoIds = await _seguidorRepo.GetSeguindoIdsAsync(userId);

            var result = new List<UserDto>();
            foreach (var u in users)
            {
                result.Add(new UserDto
                {
                    Id = u.Id,
                    Nome = u.Nome,
                    FotoPerfil = u.FotoPerfil,
                    Privacidade = u.Privacidade,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    IsFollowing = seguindoIds.Contains(u.Id),
                    SeguidoresCount = await _seguidorRepo.CountSeguidoresAsync(u.Id),
                    SeguindoCount = await _seguidorRepo.CountSeguindoAsync(u.Id)
                });
            }

            return Ok(result);
        }

        [HttpGet("follow-requests")]
        public async Task<ActionResult<IEnumerable<FollowRequestDto>>> GetFollowRequests()
        {
            var userId = GetCurrentUserId();
            var pedidos = await _pedidoRepo.GetPendingByDestinatarioAsync(userId);

            var result = pedidos.Select(p => new FollowRequestDto
            {
                Id = p.Id,
                SolicitanteId = p.SolicitanteId,
                SolicitanteNome = p.Solicitante.Nome,
                SolicitanteFoto = p.Solicitante.FotoPerfil,
                Status = p.Status,
                CreatedAt = p.CreatedAt
            });

            return Ok(result);
        }

        [HttpPut("follow-requests/{requestId}/approve")]
        public async Task<IActionResult> ApproveFollowRequest(int requestId)
        {
            var userId = GetCurrentUserId();
            var pedido = await _pedidoRepo.GetByIdAsync(requestId);
            if (pedido == null) return NotFound(new { message = "Pedido não encontrado." });

            if (pedido.DestinatarioId != userId)
                return Forbid();

            if (pedido.Status != "pendente")
                return BadRequest(new { message = "Este pedido já foi processado." });

            pedido.Status = "aceite";
            await _pedidoRepo.UpdateAsync(pedido);

            await _seguidorRepo.CreateAsync(new Seguidor
            {
                SeguidorId = pedido.SolicitanteId,
                SeguidoId = pedido.DestinatarioId
            });

            var currentUser = await _userRepo.GetByIdAsync(userId);
            var notif = await _notifRepo.CreateAsync(new Notificacao
            {
                UtilizadorId = pedido.SolicitanteId,
                Tipo = "seguidor",
                Mensagem = $"{currentUser?.Nome} aceitou o teu pedido de seguimento"
            });

            var unreadCount = await _notifRepo.CountUnreadAsync(pedido.SolicitanteId);
            await _hub.Clients.All.SendAsync("NewNotification", new NotificationDto
            {
                Id = notif.Id,
                UtilizadorId = notif.UtilizadorId,
                Tipo = notif.Tipo,
                Mensagem = notif.Mensagem,
                Lida = notif.Lida,
                CreatedAt = notif.CreatedAt
            }, unreadCount);

            return Ok(new { message = "Pedido de seguimento aprovado." });
        }

        [HttpPut("follow-requests/{requestId}/reject")]
        public async Task<IActionResult> RejectFollowRequest(int requestId)
        {
            var userId = GetCurrentUserId();
            var pedido = await _pedidoRepo.GetByIdAsync(requestId);
            if (pedido == null) return NotFound(new { message = "Pedido não encontrado." });

            if (pedido.DestinatarioId != userId)
                return Forbid();

            if (pedido.Status != "pendente")
                return BadRequest(new { message = "Este pedido já foi processado." });

            pedido.Status = "rejeitado";
            await _pedidoRepo.UpdateAsync(pedido);

            return Ok(new { message = "Pedido de seguimento rejeitado." });
        }

        [HttpGet("{id}/seguidores")]
        public async Task<ActionResult<IEnumerable<UserDto>>> GetSeguidores(int id)
        {
            var currentUserId = GetCurrentUserId();
            if (!await CanViewProfile(currentUserId, id))
                return Forbid();

            var seguidores = await _seguidorRepo.GetSeguidoresAsync(id);
            var seguindoIds = await _seguidorRepo.GetSeguindoIdsAsync(currentUserId);

            var result = seguidores.Select(s => new UserDto
            {
                Id = s.Id,
                Nome = s.Nome,
                FotoPerfil = s.FotoPerfil,
                IsFollowing = seguindoIds.Contains(s.Id)
            }).ToList();

            return Ok(result);
        }

        [HttpGet("{id}/seguindo")]
        public async Task<ActionResult<IEnumerable<UserDto>>> GetSeguindo(int id)
        {
            var currentUserId = GetCurrentUserId();
            if (!await CanViewProfile(currentUserId, id))
                return Forbid();

            var seguindo = await _seguidorRepo.GetSeguindoAsync(id);
            var seguindoIds = await _seguidorRepo.GetSeguindoIdsAsync(currentUserId);

            var result = seguindo.Select(s => new UserDto
            {
                Id = s.Id,
                Nome = s.Nome,
                FotoPerfil = s.FotoPerfil,
                IsFollowing = seguindoIds.Contains(s.Id)
            }).ToList();

            return Ok(result);
        }

        [HttpGet("me")]
        public async Task<ActionResult<UserDto>> GetMe()
        {
            return await GetById(GetCurrentUserId());
        }

        [HttpDelete("profile/photo")]
        public async Task<ActionResult<UserDto>> RemoveProfilePhoto()
        {
            var userId = GetCurrentUserId();
            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null) return NotFound();

            if (user.FotoPerfil != null)
            {
                _fileService.Delete(user.FotoPerfil);
                user.FotoPerfil = null;
                await _userRepo.UpdateAsync(user);
            }

            return Ok(new UserDto
            {
                Id = user.Id,
                Nome = user.Nome,
                Email = user.Email,
                FotoPerfil = user.FotoPerfil,
                Privacidade = user.Privacidade,
                Role = user.Role,
                IsActive = user.IsActive
            });
        }

        [HttpPut("deactivate")]
        public async Task<IActionResult> Deactivate()
        {
            var userId = GetCurrentUserId();
            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null) return NotFound();

            user.IsActive = false;
            await _userRepo.UpdateAsync(user);
            return Ok(new { message = "Conta desativada com sucesso." });
        }

        [HttpPut("activate")]
        public async Task<IActionResult> Activate()
        {
            var userId = GetCurrentUserId();
            var user = await _userRepo.GetByIdAsync(userId);
            if (user == null) return NotFound();

            user.IsActive = true;
            await _userRepo.UpdateAsync(user);
            return Ok(new { message = "Conta ativada com sucesso." });
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        }

        private async Task<bool> CanViewProfile(int currentUserId, int targetUserId)
        {
            if (currentUserId == targetUserId) return true;
            var targetUser = await _userRepo.GetByIdAsync(targetUserId);
            if (targetUser == null) return false;
            if (targetUser.Privacidade != "privado") return true;
            var isFollowing = await _seguidorRepo.GetAsync(currentUserId, targetUserId) != null;
            return isFollowing;
        }
    }
}
