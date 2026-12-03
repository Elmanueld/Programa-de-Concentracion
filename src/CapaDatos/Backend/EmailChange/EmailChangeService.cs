using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Backend.Email;
using Backend.Verification;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace Backend.EmailChange;

public sealed class EmailChangeService(
    IEmailChangeRepository repository,
    IEmailSender emailSender,
    IOptions<VerificationOptions> options) : IEmailChangeService
{
    public async Task SendAsync(int idUsuario, string email, string confirmationEmail,
        CancellationToken cancellationToken)
    {
        if (idUsuario <= 0) throw new ArgumentException("La sesión no es válida.");
        email = NormalizeEmail(email);
        confirmationEmail = NormalizeEmail(confirmationEmail);
        if (!string.Equals(email, confirmationEmail, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Los dos correos no coinciden. Revísalos para evitar errores de escritura.");

        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.HashKey))
            throw new InvalidOperationException("Falta configuración obligatoria: Verification__HashKey.");

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        var hash = HashCode(settings.HashKey, salt, code);
        bool prepared;
        try
        {
            prepared = await repository.PrepareAsync(idUsuario, email, salt, hash, cancellationToken);
        }
        catch (SqlException ex) when (ex.Number == 50006)
        {
            throw new VerificationRateLimitException();
        }
        catch (SqlException ex) when (ex.Number == 50022)
        {
            throw new EmailChangeConflictException("Ese correo ya está asociado a una cuenta o reservado para otro cambio.");
        }
        catch (SqlException ex) when (ex.Number == 50021)
        {
            throw new ArgumentException("El correo nuevo debe ser distinto al correo actual.");
        }

        if (!prepared) throw new InvalidOperationException("No se pudo iniciar el cambio de correo.");
        try
        {
            await emailSender.SendEmailChangeCodeAsync(email, code, cancellationToken);
        }
        catch (Exception ex)
        {
            try { await repository.CancelAsync(idUsuario, email, CancellationToken.None); }
            catch (Exception cancelException) when (cancelException is not OperationCanceledException) { }
            if (ex is OperationCanceledException) throw;
            throw new EmailDeliveryException(ex);
        }
    }

    public async Task<bool> ConfirmAsync(string email, string code, CancellationToken cancellationToken)
    {
        email = NormalizeEmail(email);
        if (code.Length != 6 || code.Any(character => character is < '0' or > '9')) return false;
        var hashKey = options.Value.HashKey;
        if (string.IsNullOrWhiteSpace(hashKey))
            throw new InvalidOperationException("Falta configuración obligatoria: Verification__HashKey.");

        var salt = await repository.GetSaltAsync(email, cancellationToken);
        if (string.IsNullOrEmpty(salt)) return false;
        return await repository.ConfirmAsync(email, HashCode(hashKey, salt, code), cancellationToken);
    }

    private static string NormalizeEmail(string? email)
    {
        email = (email ?? string.Empty).Trim();
        if (email.Length is 0 or > 254) throw new ArgumentException("El correo no tiene un formato válido.");
        try
        {
            var address = new MailAddress(email);
            if (!string.Equals(address.Address, email, StringComparison.Ordinal) || email.Contains(' '))
                throw new ArgumentException("El correo no tiene un formato válido.");
        }
        catch (FormatException)
        {
            throw new ArgumentException("El correo no tiene un formato válido.");
        }
        return email;
    }

    private static string HashCode(string secret, string salt, string code)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{salt}:{code}")));
    }
}
