using System.ComponentModel.DataAnnotations;

namespace ImovelJaWeb.Models
{
    /// <summary>
    /// Dados da tela Meu Perfil (Tela_009). Só nome, telefone e data de nascimento são alterados;
    /// o e-mail é o login e o documento identifica a pessoa, então aparecem só para leitura
    /// </summary>
    public class PerfilViewModel
    {
        [Display(Name = "Nome")]
        [Required(ErrorMessage = "O nome é obrigatório.")]
        [StringLength(150, ErrorMessage = "O nome deve ter no máximo {1} caracteres.")]
        public string Nome { get; set; } = null!;

        [Display(Name = "Data de nascimento")]
        [DataType(DataType.Date)]
        public DateTime? DataNascimento { get; set; }

        [Display(Name = "Telefone")]
        [RegularExpression(@"^\(?\d{2}\)?\s?\d{4,5}-?\d{4}$", ErrorMessage = "Informe o telefone com DDD, por exemplo (79) 99999-9999.")]
        public string? Telefone { get; set; }

        public string Tipo { get; set; } = "F";

        [Display(Name = "E-mail")]
        public string? Email { get; set; }

        public string? Documento { get; set; }
    }
}
