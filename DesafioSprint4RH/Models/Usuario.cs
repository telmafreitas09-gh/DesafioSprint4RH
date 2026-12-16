using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Sprint4RH.Models
{
    public class Usuario
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Nome { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, JsonIgnore]
        public string SenhaHash { get; set; } = string.Empty;

        [Required, MaxLength(20)]
        public string Perfil { get; set; } = "Analista"; // "Analista" ou "Gestor"
    }
}
namespace DesafioSprint4RH.Models
{
    public class Usuario
    {
    }
}
