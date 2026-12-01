namespace Backend.Data;

public interface IVerificationRepository
{
    Task<bool> PrepareAsync(string email, string salt, string codeHash, CancellationToken cancellationToken);
    Task<bool> PrepareRestorationAsync(string email, string salt, string codeHash, CancellationToken cancellationToken);
    Task<string?> GetSaltAsync(string email, CancellationToken cancellationToken);
    Task<string?> GetRestorationSaltAsync(string email, CancellationToken cancellationToken);
    Task<bool> ConfirmAsync(string email, string codeHash, CancellationToken cancellationToken);
    Task<int?> ConfirmRestorationAsync(
        string email, string codeHash, string name, string passwordHash, CancellationToken cancellationToken);
}
