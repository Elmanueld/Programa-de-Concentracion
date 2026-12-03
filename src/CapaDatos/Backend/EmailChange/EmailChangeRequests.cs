using System.ComponentModel.DataAnnotations;

namespace Backend.EmailChange;

public sealed record SendEmailChangeRequest(
    [param: Required, EmailAddress, StringLength(254)] string? Email,
    [param: Required, EmailAddress, StringLength(254)] string? ConfirmationEmail);

public sealed record ConfirmEmailChangeRequest(
    [param: Required, EmailAddress, StringLength(254)] string? Email,
    [param: Required, RegularExpression("^[0-9]{6}$")] string? Code);

public sealed class EmailChangeConflictException(string message) : Exception(message);
