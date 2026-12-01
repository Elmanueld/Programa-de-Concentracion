using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Backend.Verification;

namespace Backend.Registration;

[ApiController]
[Route("api/accounts")]
public sealed class AccountRegistrationController(
    IAccountRegistrationService service,
    IVerificationService verification) : ControllerBase
{
    [HttpPost("register")]
    [EnableRateLimiting("register-account")]
    [ProducesResponseType(typeof(RegisterAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Register(
        RegisterAccountRequest request,
        CancellationToken cancellationToken)
    {
        int idUsuario;
        try
        {
            idUsuario = await service.RegisterAsync(
                request.Name!, request.Email!, request.PasswordHash!, cancellationToken);
        }
        catch (AccountRegistrationConflictException)
        {
            return Conflict(new
            {
                message = "Ya existe una cuenta con ese correo, o el registro anterior no coincide. Inicia sesión o recupera la contraseña."
            });
        }
        catch (InvalidUsernameException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (ArgumentException)
        {
            return BadRequest(new { message = "Los datos de registro no son válidos." });
        }

        return Ok(new RegisterAccountResponse(idUsuario));
    }

    [HttpPost("restore/send")]
    [EnableRateLimiting("send-code")]
    [ProducesResponseType(typeof(RestoreAccountStartedResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> SendRestorationCode(
        RegisterAccountRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var started = await verification.SendRestorationAsync(
                request.Name!, request.Email!, request.PasswordHash!, cancellationToken);
            if (!started)
                return Conflict(new { message = "No se encontró una cuenta eliminada que se pueda recuperar con ese correo." });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }

        return Accepted(new RestoreAccountStartedResponse(true));
    }

    [HttpPost("restore/confirm")]
    [EnableRateLimiting("confirm-code")]
    [ProducesResponseType(typeof(RestoreAccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ConfirmRestoration(
        ConfirmAccountRestorationRequest request,
        CancellationToken cancellationToken)
    {
        int? idUsuario;
        try
        {
            idUsuario = await verification.ConfirmRestorationAsync(
                request.Email!, request.Code!, request.Name!, request.PasswordHash!, cancellationToken);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        return idUsuario.HasValue
            ? Ok(new RestoreAccountResponse(idUsuario.Value))
            : BadRequest(new { message = "El código es incorrecto, venció o ya no puede usarse." });
    }
}

public sealed record RegisterAccountResponse(int IdUsuario);
public sealed record RestoreAccountStartedResponse(bool RestorationStarted);
public sealed record RestoreAccountResponse(int IdUsuario);

public sealed record ConfirmAccountRestorationRequest(
    [param: System.ComponentModel.DataAnnotations.Required,
     System.ComponentModel.DataAnnotations.EmailAddress,
     System.ComponentModel.DataAnnotations.StringLength(254)] string? Email,
    [param: System.ComponentModel.DataAnnotations.Required,
     System.ComponentModel.DataAnnotations.StringLength(6, MinimumLength = 6)] string? Code,
    [param: System.ComponentModel.DataAnnotations.Required,
     System.ComponentModel.DataAnnotations.StringLength(50)] string? Name,
    [param: System.ComponentModel.DataAnnotations.Required,
     System.ComponentModel.DataAnnotations.StringLength(255)] string? PasswordHash);
