using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Util
{
    /// <summary>
    /// Validação reaproveitável de arquivo opcional: verifica tamanho, assinatura dos primeiros bytes e correspondência com a extensão
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
    public class ArquivoPermitidoAttribute : ValidationAttribute
    {
        public TipoArquivo TiposAceitos { get; }
        public long TamanhoMaximo { get; }
        public string NomeArquivo { get; set; } = "arquivo";

        public ArquivoPermitidoAttribute(TipoArquivo tiposAceitos, long tamanhoMaximo)
        {
            if (tiposAceitos == 0)
                throw new ArgumentException("Informe pelo menos um tipo de arquivo aceito.", nameof(tiposAceitos));

            if (tamanhoMaximo <= 0)
                throw new ArgumentOutOfRangeException(nameof(tamanhoMaximo), "O tamanho máximo deve ser maior que zero.");

            TiposAceitos = tiposAceitos;
            TamanhoMaximo = tamanhoMaximo;
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value is not IFormFile arquivo)
                return ValidationResult.Success;

            var membros = validationContext.MemberName is null
                ? null
                : new[] { validationContext.MemberName };

            if (arquivo.Length == 0)
                return Erro($"O {NomeArquivo} não pode estar vazio.", validationContext, membros);

            if (arquivo.Length > TamanhoMaximo)
                return Erro($"O {NomeArquivo} deve ter no máximo {FormatarTamanho(TamanhoMaximo)}.", validationContext, membros);

            var inicio = new byte[4];
            int lidos = 0;
            using (var stream = arquivo.OpenReadStream())
            {
                if (stream != null)
                {
                    while (lidos < inicio.Length)
                    {
                        int lidoAgora = stream.Read(inicio, lidos, inicio.Length - lidos);
                        if (lidoAgora == 0)
                            break;
                        lidos += lidoAgora;
                    }
                }
            }

            var tipoDetectado = Methods.IdentificarTipoArquivo(inicio.AsSpan(0, lidos));
            if (tipoDetectado == null || !TiposAceitos.HasFlag(tipoDetectado.Value))
                return Erro($"O {NomeArquivo} deve ser um arquivo {FormatarTiposAceitos()}.", validationContext, membros);

            if (!Methods.ExtensaoCorrespondeAoTipo(arquivo.FileName, tipoDetectado.Value))
                return Erro($"A extensão do {NomeArquivo} não corresponde ao conteúdo do arquivo.", validationContext, membros);

            return ValidationResult.Success;
        }

        private ValidationResult Erro(string mensagemPadrao, ValidationContext validationContext, string[]? membros)
        {
            var mensagem = string.IsNullOrWhiteSpace(ErrorMessage)
                ? mensagemPadrao
                : FormatErrorMessage(validationContext.DisplayName);

            return new ValidationResult(mensagem, membros);
        }

        private string FormatarTiposAceitos()
        {
            var nomes = new List<string>(3);
            if (TiposAceitos.HasFlag(TipoArquivo.Pdf))
                nomes.Add("PDF");
            if (TiposAceitos.HasFlag(TipoArquivo.Jpg))
                nomes.Add("JPG");
            if (TiposAceitos.HasFlag(TipoArquivo.Png))
                nomes.Add("PNG");

            return nomes.Count switch
            {
                1 => nomes[0],
                2 => $"{nomes[0]} ou {nomes[1]}",
                _ => $"{string.Join(", ", nomes.Take(nomes.Count - 1))} ou {nomes[^1]}"
            };
        }

        private static string FormatarTamanho(long bytes)
        {
            const long megabyte = 1024 * 1024;
            const long kilobyte = 1024;

            if (bytes >= megabyte && bytes % megabyte == 0)
                return $"{bytes / megabyte} MB";

            if (bytes >= kilobyte && bytes % kilobyte == 0)
                return $"{bytes / kilobyte} KB";

            return $"{bytes} bytes";
        }
    }
}
