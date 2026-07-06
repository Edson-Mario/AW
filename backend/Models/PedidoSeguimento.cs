using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NzolaNet.API.Models
{
    public class PedidoSeguimento
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int SolicitanteId { get; set; }

        [ForeignKey("SolicitanteId")]
        public Utilizador Solicitante { get; set; } = null!;

        [Required]
        public int DestinatarioId { get; set; }

        [ForeignKey("DestinatarioId")]
        public Utilizador Destinatario { get; set; } = null!;

        [MaxLength(20)]
        public string Status { get; set; } = "pendente";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
