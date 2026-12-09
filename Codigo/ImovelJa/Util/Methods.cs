using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;

namespace Util
{
    public class Methods
    {
        public static string RemoveSpecialsCaracts(string poluatedString) => Regex.Replace(poluatedString, @"[^0-9a-zA-Z_]", string.Empty);

        public static string RemoverAcentos(string texto)
        {
            return new string(texto
                .Normalize(NormalizationForm.FormD)
                .Where(ch => char.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                .ToArray());
        }


        /// <summary>
        /// retrnar cpf com padrao de caracteres - mask
        /// </summary>
        /// <param name="cpf"></param>
        /// <returns></returns>
        public static string PatternCpf(string cpf)
        {
            cpf = cpf.Substring(0, 3) + "." + cpf.Substring(3, 3) + "." + cpf.Substring(6, 3) + "-" + cpf.Substring(9, 2);
            return cpf;
        }

        /// <summary>
        /// Retorna o CNPJ com a máscara de caracteres (00.000.000/0000-00), numérico ou alfanumérico
        /// </summary>
        /// <param name="cnpj">CNPJ sem pontuação</param>
        /// <returns>CNPJ formatado</returns>
        public static string PatternCnpj(string cnpj)
        {
            cnpj = cnpj.Substring(0, 2) + "." + cnpj.Substring(2, 3) + "." + cnpj.Substring(5, 3) + "/" + cnpj.Substring(8, 4) + "-" + cnpj.Substring(12, 2);
            return cnpj;
        }

        /// <summary>
        /// Remove caracteres não numéricos
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        public static string RemoveNaoNumericos(string text)
        {
            System.Text.RegularExpressions.Regex reg = new System.Text.RegularExpressions.Regex(@"[^0-9]");
            string ret = reg.Replace(text, string.Empty);
            return ret;
        }

        public static bool ValidarCpf(string cpf)
        {
            cpf = RemoveNaoNumericos(cpf);

            if (string.IsNullOrEmpty(cpf))
                return false;

            var multiplicador1 = new int[9] { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
            var multiplicador2 = new int[10] { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };
            string tempCpf;
            string digito;
            int soma;
            int resto;
            cpf = cpf.Trim();
            cpf = cpf.Replace(".", "").Replace("-", "");

            if (cpf.Length != 11)
                return false;

            // sequências como 111.111.111-11 passam no cálculo dos dígitos, mas não são CPFs válidos
            if (TodosDigitosIguais(cpf))
                return false;

            tempCpf = cpf.Substring(0, 9);
            soma = 0;

            for (int i = 0; i < 9; i++)
                soma += int.Parse(tempCpf[i].ToString()) * multiplicador1[i];

            resto = soma % 11;

            if (resto < 2)
                resto = 0;
            else
                resto = 11 - resto;

            digito = resto.ToString();
            tempCpf += digito;
            soma = 0;

            for (int i = 0; i < 10; i++)
                soma += int.Parse(tempCpf[i].ToString()) * multiplicador2[i];
            resto = soma % 11;

            if (resto < 2)
                resto = 0;
            else
                resto = 11 - resto;

            digito += resto.ToString();
            return cpf.EndsWith(digito);
        }

        /// <summary>
        /// Remove somente a pontuação do CNPJ (pontos, barra, hífen e espaços) e passa as letras para maiúsculas,
        /// mantendo as letras do CNPJ alfanumérico
        /// </summary>
        /// <param name="cnpj">CNPJ com ou sem máscara</param>
        /// <returns>CNPJ sem pontuação e com letras maiúsculas</returns>
        public static string NormalizarCnpj(string cnpj)
        {
            return Regex.Replace(cnpj, @"[.\-/\s]", string.Empty).ToUpperInvariant();
        }

        /// <summary>
        /// Valida o CNPJ numérico ou alfanumérico pelos dígitos verificadores, com ou sem máscara.
        /// As 12 primeiras posições aceitam letras maiúsculas e números, e os 2 dígitos verificadores são numéricos.
        /// No cálculo, cada caractere vale o seu código ASCII menos 48, o que mantém o resultado do CNPJ só com números.
        /// Os zeros à esquerda fazem parte do número
        /// </summary>
        /// <param name="cnpj">CNPJ com ou sem máscara</param>
        /// <returns>verdadeiro se o CNPJ for válido</returns>
        public static bool ValidarCnpj(string cnpj)
        {
            int[] multiplicador1 = new int[12] { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
            int[] multiplicador2 = new int[13] { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
            if (string.IsNullOrWhiteSpace(cnpj))
                return false;

            cnpj = NormalizarCnpj(cnpj);
            if (!Regex.IsMatch(cnpj, "^[0-9A-Z]{12}[0-9]{2}$"))
                return false;

            // sequências como 00.000.000/0000-00 passam no cálculo dos dígitos, mas não são CNPJs válidos
            if (TodosDigitosIguais(cnpj))
                return false;

            string baseCnpj = cnpj.Substring(0, 12);
            int digito1 = CalcularDigitoCnpj(baseCnpj, multiplicador1);
            int digito2 = CalcularDigitoCnpj(baseCnpj + digito1, multiplicador2);
            return cnpj.EndsWith($"{digito1}{digito2}");
        }

        /// <summary>
        /// Calcula um dígito verificador do CNPJ pelo módulo 11
        /// </summary>
        /// <param name="baseCnpj">caracteres usados no cálculo</param>
        /// <param name="multiplicadores">pesos de cada posição</param>
        /// <returns>dígito verificador</returns>
        private static int CalcularDigitoCnpj(string baseCnpj, int[] multiplicadores)
        {
            int soma = 0;
            for (int i = 0; i < multiplicadores.Length; i++)
                soma += (baseCnpj[i] - '0') * multiplicadores[i];

            int resto = soma % 11;
            return resto < 2 ? 0 : 11 - resto;
        }

        public static bool SoContemNumeros(string texto)
        {
            texto = texto.Replace(".", "").Replace("-", "");
            var value = Regex.IsMatch(texto, "^[0-9]*$");
            return value;
        }

        public static bool SoContemLetras(string texto)
        {
            texto = texto.Replace(".", "").Replace("-", "");
            var value = Regex.IsMatch(texto, @"^([a-zA-Z ])*$");
            return value;
        }

        /// <summary>
        /// Verifica se o texto é formado por um único dígito repetido
        /// </summary>
        /// <param name="texto">texto sem pontuação</param>
        /// <returns>verdadeiro se todos os caracteres forem iguais</returns>
        private static bool TodosDigitosIguais(string texto)
        {
            return texto.All(c => c == texto[0]);
        }

        /// <summary>
        /// Identifica o tipo do arquivo pela assinatura dos primeiros bytes (magic bytes)
        /// </summary>
        /// <param name="inicio">primeiros bytes do arquivo</param>
        /// <returns>tipo reconhecido ou nulo quando não corresponde a PDF, JPG ou PNG</returns>
        public static TipoArquivo? IdentificarTipoArquivo(ReadOnlySpan<byte> inicio)
        {
            if (inicio.Length >= 4
                && inicio[0] == 0x25 && inicio[1] == 0x50 && inicio[2] == 0x44 && inicio[3] == 0x46)
                return TipoArquivo.Pdf;

            if (inicio.Length >= 3 && inicio[0] == 0xFF && inicio[1] == 0xD8 && inicio[2] == 0xFF)
                return TipoArquivo.Jpg;

            if (inicio.Length >= 4
                && inicio[0] == 0x89 && inicio[1] == 0x50 && inicio[2] == 0x4E && inicio[3] == 0x47)
                return TipoArquivo.Png;

            return null;
        }

        /// <summary>
        /// Retorna o content-type (MIME) do arquivo com base nos primeiros bytes do conteúdo
        /// </summary>
        /// <param name="arquivo">conteúdo completo do arquivo</param>
        /// <returns>MIME type correspondente ou application/octet-stream</returns>
        public static string TipoDoArquivo(byte[]? arquivo)
        {
            if (arquivo == null || arquivo.Length == 0)
                return "application/octet-stream";

            return IdentificarTipoArquivo(arquivo) switch
            {
                TipoArquivo.Pdf => "application/pdf",
                TipoArquivo.Jpg => "image/jpeg",
                TipoArquivo.Png => "image/png",
                _ => "application/octet-stream"
            };
        }

        /// <summary>
        /// Confere se a extensão do nome do arquivo corresponde ao tipo real detectado pelos bytes
        /// </summary>
        /// <param name="nomeArquivo">nome do arquivo enviado</param>
        /// <param name="tipo">tipo identificado pela assinatura</param>
        /// <returns>verdadeiro quando não há extensão ou ela corresponde ao tipo detectado</returns>
        public static bool ExtensaoCorrespondeAoTipo(string? nomeArquivo, TipoArquivo tipo)
        {
            if (string.IsNullOrWhiteSpace(nomeArquivo))
                return true;

            var extensao = Path.GetExtension(nomeArquivo.Trim()).ToLowerInvariant();
            if (string.IsNullOrEmpty(extensao))
                return true;

            return tipo switch
            {
                TipoArquivo.Pdf => extensao == ".pdf",
                TipoArquivo.Jpg => extensao is ".jpg" or ".jpeg",
                TipoArquivo.Png => extensao == ".png",
                _ => false
            };
        }

        /// <summary>
        /// Copia o conteúdo de um arquivo enviado para um vetor de bytes
        /// </summary>
        /// <param name="arquivo">arquivo enviado pelo formulário</param>
        /// <returns>conteúdo do arquivo</returns>
        public static byte[] LerArquivo(IFormFile arquivo)
        {
            using var memoria = new MemoryStream();
            arquivo.CopyTo(memoria);
            return memoria.ToArray();
        }
    }
}
