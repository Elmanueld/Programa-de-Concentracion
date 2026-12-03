using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MailKit.Net.Smtp;

namespace Backend.Email;

public sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    public async Task SendVerificationCodeAsync(string recipient, string code, CancellationToken cancellationToken)
    {
        await SendCodeAsync(
            recipient,
            "Verifica tu correo - Programa de Concentración",
            $"Tu código de verificación es {code}. Vence en 10 minutos y solo se puede usar una vez.",
            cancellationToken);
    }

    public async Task SendRestorationCodeAsync(string recipient, string code, CancellationToken cancellationToken)
    {
        await SendCodeAsync(
            recipient,
            "Recupera tu cuenta - Programa de Concentración",
            $"Se solicitó recuperar una cuenta eliminada. Tu código es {code}. Vence en 10 minutos y solo se puede usar una vez. Al confirmarlo, se aplicarán el nombre y la contraseña que ingresaste al registrarte. Si no solicitaste esta recuperación, ignora este mensaje.",
            cancellationToken);
    }

    public async Task SendPasswordRecoveryCodeAsync(string recipient, string code, CancellationToken cancellationToken)
    {
        await SendCodeAsync(
            recipient,
            "Recupera tu contraseña - Programa de Concentración",
            $"Tu código para restablecer la contraseña es {code}. Vence en 10 minutos y solo se puede usar una vez. Si no solicitaste este cambio, ignora este mensaje.",
            cancellationToken);
    }

    public async Task SendEmailChangeCodeAsync(string recipient, string code, CancellationToken cancellationToken)
    {
        await SendCodeAsync(
            recipient,
            "Confirma el cambio de correo - Programa de Concentración",
            $"Se solicitó cambiar el correo de una cuenta a esta dirección. Tu código es {code} y vence en 5 minutos. El cambio solo se aplicará al confirmar el código. Si no se confirma dentro de esos 5 minutos, se cancela la solicitud y el correo anterior seguirá activo. Si no solicitaste este cambio, ignora este mensaje.",
            cancellationToken);
    }

    private async Task SendCodeAsync(
        string recipient,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Host) || settings.Port != 465 ||
            string.IsNullOrWhiteSpace(settings.FromEmail) ||
            string.IsNullOrWhiteSpace(settings.Username) || string.IsNullOrWhiteSpace(settings.Password))
            throw new InvalidOperationException("La configuración SMTP está incompleta.");

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(settings.FromName, settings.FromEmail));
        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var client = new SmtpClient();
        client.Timeout = 15000;
        await client.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.SslOnConnect, cancellationToken);
        await client.AuthenticateAsync(settings.Username, settings.Password, cancellationToken);
        await client.SendAsync(FormatOptions.Default, new MailKit.SendRequest(message), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
