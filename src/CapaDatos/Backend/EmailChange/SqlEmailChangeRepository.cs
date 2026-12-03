using System.Data;
using Backend.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Backend.EmailChange;

public sealed class SqlEmailChangeRepository(VerificationDbContext db) : IEmailChangeRepository
{
    public async Task<bool> PrepareAsync(int idUsuario, string email, string salt, string codeHash,
        CancellationToken cancellationToken)
    {
        await using var command = await CreateCommandAsync("dbo.sp_PrepararCambioCorreo", cancellationToken);
        command.Parameters.Add(new SqlParameter("@IdUsuario", SqlDbType.Int) { Value = idUsuario });
        command.Parameters.Add(new SqlParameter("@CorreoNuevo", SqlDbType.VarChar, 254) { Value = email });
        command.Parameters.Add(new SqlParameter("@Sal", SqlDbType.VarChar, 24) { Value = salt });
        command.Parameters.Add(new SqlParameter("@CodigoHash", SqlDbType.Char, 64) { Value = codeHash });
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null and not DBNull && Convert.ToBoolean(result);
    }

    public async Task<string?> GetSaltAsync(string email, CancellationToken cancellationToken)
    {
        await using var command = await CreateCommandAsync("dbo.sp_ConsultarSalCambioCorreo", cancellationToken);
        command.Parameters.Add(new SqlParameter("@CorreoNuevo", SqlDbType.VarChar, 254) { Value = email });
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is null or DBNull ? null : Convert.ToString(result);
    }

    public async Task<bool> ConfirmAsync(string email, string codeHash, CancellationToken cancellationToken)
    {
        await using var command = await CreateCommandAsync("dbo.sp_ConfirmarCambioCorreo", cancellationToken);
        command.Parameters.Add(new SqlParameter("@CorreoNuevo", SqlDbType.VarChar, 254) { Value = email });
        command.Parameters.Add(new SqlParameter("@CodigoHash", SqlDbType.Char, 64) { Value = codeHash });
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null and not DBNull && Convert.ToBoolean(result);
    }

    public async Task CancelAsync(int idUsuario, string email, CancellationToken cancellationToken)
    {
        await using var command = await CreateCommandAsync("dbo.sp_CancelarCambioCorreo", cancellationToken);
        command.Parameters.Add(new SqlParameter("@IdUsuario", SqlDbType.Int) { Value = idUsuario });
        command.Parameters.Add(new SqlParameter("@CorreoNuevo", SqlDbType.VarChar, 254) { Value = email });
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<SqlCommand> CreateCommandAsync(string procedure, CancellationToken cancellationToken)
    {
        var connection = (SqlConnection)db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);
        var command = connection.CreateCommand();
        command.CommandText = procedure;
        command.CommandType = CommandType.StoredProcedure;
        command.CommandTimeout = 15;
        return command;
    }
}
