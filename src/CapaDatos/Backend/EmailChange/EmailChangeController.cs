using System.Security.Claims;
using Backend.Verification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Backend.EmailChange;

[ApiController]
[Route("api/accounts/email-change")]
public sealed class EmailChangeController(IEmailChangeService service) : ControllerBase
{
    [Authorize]
    [HttpPost("send")]
    [EnableRateLimiting("email-change-send")]
    public async Task<IActionResult> Send(SendEmailChangeRequest request, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("id_usuario")?.Value, out var idUsuario) || idUsuario <= 0)
            return Unauthorized(new { message = "La sesión no es válida." });
        try
        {
            await service.SendAsync(idUsuario, request.Email!, request.ConfirmationEmail!, cancellationToken);
        }
        catch (EmailChangeConflictException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (VerificationRateLimitException exception)
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new { message = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        return Accepted(new { message = "Si el cambio se pudo preparar, se envió un código al nuevo correo." });
    }

    [AllowAnonymous]
    [HttpPost("confirm")]
    [EnableRateLimiting("email-change-confirm")]
    public async Task<IActionResult> Confirm(ConfirmEmailChangeRequest request, CancellationToken cancellationToken)
    {
        bool confirmed;
        try
        {
            confirmed = await service.ConfirmAsync(request.Email!, request.Code!, cancellationToken);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        return confirmed
            ? NoContent()
            : BadRequest(new { message = "El código es incorrecto, venció o se canceló. El correo anterior sigue activo." });
    }
}
