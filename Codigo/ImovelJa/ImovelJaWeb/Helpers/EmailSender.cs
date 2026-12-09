using Microsoft.AspNetCore.Identity.UI.Services;
using System.Net;
using System.Net.Mail;
using System.Net.Mime;

namespace ImovelJaWeb.Helpers
{
    /// <summary>
    /// Envia os e-mails do Identity (confirmação de conta e redefinição de senha)
    /// com o logotipo e o rodapé do ImóvelJá
    /// </summary>
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration configuration;
        private readonly ILogger<EmailSender> logger;
        private readonly string caminhoLogo;

        public EmailSender(IConfiguration configuration, IWebHostEnvironment environment, ILogger<EmailSender> logger)
        {
            this.configuration = configuration;
            this.logger = logger;
            caminhoLogo = Path.Combine(environment.WebRootPath, "img", "logo-imovelja-2x.png");
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var senha = configuration["Smtp:Password"];

            // Sem a senha nos User Secrets, o sistema continua funcionando: o e-mail só vai para o log
            if (string.IsNullOrWhiteSpace(senha))
            {
                logger.LogWarning("E-mail não enviado para {Email}, porque a senha do SMTP não está configurada. Assunto: {Assunto}. Mensagem: {Mensagem}",
                    email, subject, htmlMessage);
                return;
            }

            using var mensagem = new MailMessage
            {
                From = new MailAddress(configuration["Smtp:From"]!, "ImóvelJá"),
                Subject = subject
            };
            mensagem.To.Add(email);

            // O logotipo vai embutido na mensagem e é referenciado no HTML por cid:logo
            var html = AlternateView.CreateAlternateViewFromString(MontarHtml(htmlMessage), null, MediaTypeNames.Text.Html);
            html.LinkedResources.Add(new LinkedResource(caminhoLogo, MediaTypeNames.Image.Png) { ContentId = "logo" });
            mensagem.AlternateViews.Add(html);

            using var cliente = new SmtpClient(configuration["Smtp:Host"], int.Parse(configuration["Smtp:Port"] ?? "587"))
            {
                Credentials = new NetworkCredential(configuration["Smtp:Username"], senha),
                EnableSsl = true
            };
            await cliente.SendMailAsync(mensagem);
        }

        /// <summary>
        /// Coloca o texto gerado pelo Identity entre o cabeçalho com o logotipo e o rodapé do ImóvelJá
        /// </summary>
        private static string MontarHtml(string conteudo)
        {
            return $@"
<html>
<body style='margin: 0; padding: 24px 0; background-color: #F0F4F8; font-family: Arial, sans-serif;'>
    <table role='presentation' width='100%' cellpadding='0' cellspacing='0'>
        <tr>
            <td align='center'>
                <table role='presentation' width='560' cellpadding='0' cellspacing='0' style='max-width: 560px; background-color: #FFFFFF; border-radius: 12px; overflow: hidden;'>
                    <tr>
                        <td align='center' style='padding: 24px; background-color: #1F597C;'>
                            <img src='cid:logo' alt='ImóvelJá' width='200' height='80' />
                        </td>
                    </tr>
                    <tr>
                        <td style='padding: 32px 24px; color: #111827; font-size: 16px; line-height: 1.5;'>
                            {conteudo}
                        </td>
                    </tr>
                    <tr>
                        <td align='center' style='padding: 16px 24px; background-color: #F1F1F1; color: #6B7280; font-size: 13px;'>
                            &copy; {DateTime.Now.Year} - ImóvelJá - Todos os direitos reservados.<br />
                            Este é um e-mail automático, não é preciso respondê-lo.
                        </td>
                    </tr>
                </table>
            </td>
        </tr>
    </table>
</body>
</html>";
        }
    }
}
