namespace NzolaNet.API.DTOs
{
    public class FollowRequestDto
    {
        public int Id { get; set; }
        public int SolicitanteId { get; set; }
        public string SolicitanteNome { get; set; } = string.Empty;
        public string? SolicitanteFoto { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
