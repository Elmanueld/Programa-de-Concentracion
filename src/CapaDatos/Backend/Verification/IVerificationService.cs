namespace Backend.Verification;

public interface IVerificationService
{
    Task SendAsync(string email, CancellationToken cancellationToken);
    Task<bool> SendRestorationAsync(
        string name, string email, string passwordHash, CancellationToken cancellationToken);
    Task<bool> ConfirmAsync(string email, string code, CancellationToken cancellationToken);
    Task<int?> ConfirmRestorationAsync(
        string email, string code, string name, string passwordHash, CancellationToken cancellationToken);
}
