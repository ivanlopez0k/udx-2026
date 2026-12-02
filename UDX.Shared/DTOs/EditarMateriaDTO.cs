using System.ComponentModel.DataAnnotations;

namespace UDX.Shared.DTOs
{
    public class EditarMateriaDTO
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Grade { get; set; } = string.Empty;

        [Required]
        public string Category { get; set; } = string.Empty;
    }
}
