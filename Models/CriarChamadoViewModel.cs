using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace GestaoChamados.Web.Models
{
    public class CriarChamadoViewModel
    {
        [Required(ErrorMessage = "Informe seu nome.")]
        [StringLength(120)]
        public string? Nome { get; set; }

        [Required(ErrorMessage = "Informe seu e-mail.")]
        [EmailAddress(ErrorMessage = "E-mail inválido.")]
        [StringLength(150)]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Selecione a urgência.")]
        [RegularExpression("Baixa|Média|Media|Alta", ErrorMessage = "Urgência inválida.")]
        public string? Urgencia { get; set; }

        [Required(ErrorMessage = "Informe o assunto.")]
        [StringLength(150, ErrorMessage = "Máximo de 150 caracteres.")]
        public string? Assunto { get; set; }

        [Required(ErrorMessage = "Descreva o problema.")]
        public string? Descricao { get; set; }

        public IFormFile? Anexo { get; set; }  // imagem opcional
    }
}
