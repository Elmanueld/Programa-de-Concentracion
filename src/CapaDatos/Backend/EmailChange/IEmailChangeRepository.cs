namespace Backend.EmailChange;

public interface IEmailChangeRepository
{
    Task<bool> PrepareAsync(int idUsuario, string email, string salt, string codeHash,
        CancellationToken cancellationToken);
    Task<string?> GetSaltAsync(string email, CancellationToken cancellationToken);
    Task<bool> ConfirmAsync(string email, string codeHash, CancellationToken cancellationToken);
    Task CancelAsync(int idUsuario, string email, CancellationToken cancellationToken);
}

public interface IEmailChangeService
{
    Task SendAsync(int idUsuario, string email, string confirmationEmail, CancellationToken cancellationToken);
    Task<bool> ConfirmAsync(string email, string code, CancellationToken cancellationToken);
}
