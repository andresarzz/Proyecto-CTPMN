using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SistemaPermisos.Models
{
    public class OmisionMarca
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "El usuario es requerido")]
        public int UsuarioId { get; set; }

        [Required(ErrorMessage = "La fecha es requerida")]
        public DateTime Fecha { get; set; }

        [Required(ErrorMessage = "El tipo de omisión es requerido")]
        [StringLength(20)]
        public string TipoOmision { get; set; } = string.Empty; // "Entrada" o "Salida"

        [Required(ErrorMessage = "El motivo es requerido")]
        [StringLength(500, ErrorMessage = "El motivo no puede exceder 500 caracteres")]
        public string Motivo { get; set; } = string.Empty;

        [StringLength(20)]
        public string Estado { get; set; } = "Pendiente";

        public DateTime FechaSolicitud { get; set; } = DateTime.Now;

        public DateTime? FechaResolucion { get; set; }

        public int? ResueltoPorId { get; set; }

        [StringLength(500)]
        public string? ComentarioResolucion { get; set; }

        [StringLength(255)]
        public string? ArchivoAdjunto { get; set; }

        // Propiedades de navegación
        [ForeignKey("UsuarioId")]
        public virtual Usuario Usuario { get; set; } = null!;

        [ForeignKey("ResueltoPorId")]
        public virtual Usuario? ResueltoPor { get; set; }
    }
}
