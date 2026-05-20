using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace ATS_Formulario.Models
{
    public class CandidatoViewModel
    {
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres")]
        public string Nombre { get; set; }

        [Required(ErrorMessage = "Los apellidos son obligatorios")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Los apellidos deben tener entre 2 y 100 caracteres")]
        public string Apellidos { get; set; }

        [Required(ErrorMessage = "El email es obligatorio")]
        [EmailAddress(ErrorMessage = "El formato del email no es válido")]
        public string Email { get; set; }

        [Required(ErrorMessage = "El teléfono es obligatorio")]
        [RegularExpression(@"^[0-9]{9}$", ErrorMessage = "El teléfono debe tener 9 dígitos")]
        public string Telefono { get; set; }

        [Required(ErrorMessage = "Debes seleccionar una posición")]
        [Range(1, int.MaxValue, ErrorMessage = "Debes seleccionar una posición válida")]
        public int PosicionId { get; set; }

        [Required(ErrorMessage = "Debes adjuntar tu CV en PDF")]
        public IFormFile CV { get; set; }

        public string CloudflareToken { get; set; }

        public List<Posicion> Posiciones { get; set; } = new List<Posicion>();
    }
}