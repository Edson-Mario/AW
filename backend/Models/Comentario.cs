using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NzolaNet.API.Models
{
    public class Comentario
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PublicacaoId { get; set; }

        [ForeignKey("PublicacaoId")]
        public Publicacao Publicacao { get; set; } = null!;

        [Required]
        public int UtilizadorId { get; set; }

        [ForeignKey("UtilizadorId")]
        public Utilizador Utilizador { get; set; } = null!;

        [Required]
        public string Texto { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsDeleted { get; set; } = false;

        public int? RemovedByAdminId { get; set; }

        [ForeignKey("RemovedByAdminId")]
        public Utilizador? RemovedByAdmin { get; set; }

        public string? RemovalReason { get; set; }

        public DateTime? RemovedAt { get; set; }
    }
}
