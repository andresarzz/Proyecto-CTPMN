using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SistemaPermisos.Models
{
    public class ReporteDano
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "El usuario es requerido")]
        public int UsuarioId { get; set; }

        [Required(ErrorMessage = "El tipo de daño es requerido")]
        [StringLength(100)]
        public string TipoDano { get; set; } = string.Empty;

        [Required(ErrorMessage = "La descripción es requerida")]
        [StringLength(1000, ErrorMessage = "La descripción no puede exceder 1000 caracteres")]
        public string Descripcion { get; set; } = string.Empty;

        [Required(ErrorMessage = "La ubicación es requerida")]
        [StringLength(200, ErrorMessage = "La ubicación no puede exceder 200 caracteres")]
        public string Ubicacion { get; set; } = string.Empty;

        [StringLength(20)]
        public string Prioridad { get; set; } = "Media";

        [StringLength(20)]
        public string Estado { get; set; } = "Reportado";

        public DateTime FechaReporte { get; set; } = DateTime.Now;

        public DateTime? FechaResolucion { get; set; }

        public int? ResueltoPorId { get; set; }

        [StringLength(500)]
        public string? ComentarioResolucion { get; set; }

        [StringLength(255)]
        public string? ArchivoAdjunto { get; set; }

        public decimal? CostoEstimado { get; set; }

        // Propiedades de navegación
        [ForeignKey("UsuarioId")]
        public virtual Usuario Usuario { get; set; } = null!;

        [ForeignKey("ResueltoPorId")]
        public virtual Usuario? ResueltoPor { get; set; }
    }
}
