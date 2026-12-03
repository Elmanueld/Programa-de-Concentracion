SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF OBJECT_ID('dbo.CambiosCorreoPendientes', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CambiosCorreoPendientes(
        IdUsuario INT NOT NULL,
        CorreoNuevo VARCHAR(254) NOT NULL,
        Sal VARCHAR(24) NOT NULL,
        CodigoHash CHAR(64) NOT NULL,
        ExpiraUtc DATETIME2(3) NOT NULL,
        UltimoEnvioUtc DATETIME2(3) NOT NULL,
        Intentos TINYINT NOT NULL CONSTRAINT DF_CambiosCorreoPendientes_Intentos DEFAULT 0,
        CONSTRAINT PK_CambiosCorreoPendientes PRIMARY KEY(IdUsuario),
        CONSTRAINT UQ_CambiosCorreoPendientes_CorreoNuevo UNIQUE(CorreoNuevo),
        CONSTRAINT FK_CambiosCorreoPendientes_Usuario FOREIGN KEY(IdUsuario)
            REFERENCES dbo.Usuarios(IdUsuario) ON DELETE CASCADE,
        CONSTRAINT CK_CambiosCorreoPendientes_Intentos CHECK(Intentos <= 5)
    );
END;
GO

ALTER PROCEDURE dbo.sp_RegistrarUsuario
    @Nombre VARCHAR(50), @Correo VARCHAR(254), @ContrasenaHash VARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @IdUsuario INT, @HashExistente VARCHAR(255), @Eliminado BIT;
    BEGIN TRY
        BEGIN TRANSACTION;
        IF EXISTS (SELECT 1 FROM dbo.CambiosCorreoPendientes WITH (UPDLOCK, HOLDLOCK)
            WHERE CorreoNuevo=@Correo AND ExpiraUtc>SYSUTCDATETIME())
            THROW 50019, 'No se pudo completar el registro.', 1;
        SELECT @IdUsuario=IdUsuario, @HashExistente=ContrasenaHash, @Eliminado=Eliminado
        FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK) WHERE Correo=@Correo;
        IF @IdUsuario IS NULL
        BEGIN
            INSERT dbo.Usuarios (Nombre, Correo, ContrasenaHash) VALUES (@Nombre, @Correo, @ContrasenaHash);
            SET @IdUsuario=CONVERT(INT, SCOPE_IDENTITY());
        END
        ELSE IF @Eliminado=1 OR CONVERT(VARBINARY(255), @HashExistente)<>CONVERT(VARBINARY(255), @ContrasenaHash)
            THROW 50019, 'No se pudo completar el registro.', 1;
        COMMIT TRANSACTION;
        SELECT @IdUsuario AS IdUsuario;
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

ALTER PROCEDURE dbo.sp_ModificarUsuario
    @IdUsuario INT, @Nombre VARCHAR(50), @Correo VARCHAR(254)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.Usuarios WHERE IdUsuario=@IdUsuario AND Correo<>@Correo)
        THROW 50020, 'El correo debe cambiarse mediante el flujo de verificación.', 1;
    UPDATE dbo.Usuarios SET Nombre=@Nombre
    WHERE IdUsuario=@IdUsuario AND Eliminado=0;
    IF @@ROWCOUNT=0 THROW 50010, 'La cuenta no existe o está eliminada.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PrepararCambioCorreo
    @IdUsuario INT, @CorreoNuevo VARCHAR(254), @Sal VARCHAR(24), @CodigoHash CHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @CorreoActual VARCHAR(254), @UltimoEnvioUtc DATETIME2(3);
    BEGIN TRY
        BEGIN TRANSACTION;
        DELETE FROM dbo.CambiosCorreoPendientes WHERE ExpiraUtc<=SYSUTCDATETIME();
        SELECT @CorreoActual=Correo FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK)
        WHERE IdUsuario=@IdUsuario AND Eliminado=0 AND CorreoVerificado=1;
        IF @CorreoActual IS NULL THROW 50010, 'La cuenta no está disponible.', 1;
        IF @CorreoActual=@CorreoNuevo THROW 50021, 'El correo nuevo debe ser distinto al actual.', 1;
        IF EXISTS (SELECT 1 FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK)
            WHERE Correo=@CorreoNuevo AND IdUsuario<>@IdUsuario)
            THROW 50022, 'El correo ya está asociado a otra cuenta.', 1;
        IF EXISTS (SELECT 1 FROM dbo.CambiosCorreoPendientes WITH (UPDLOCK, HOLDLOCK)
            WHERE CorreoNuevo=@CorreoNuevo AND IdUsuario<>@IdUsuario AND ExpiraUtc>SYSUTCDATETIME())
            THROW 50022, 'El correo ya está reservado para otro cambio.', 1;
        SELECT @UltimoEnvioUtc=UltimoEnvioUtc FROM dbo.CambiosCorreoPendientes WITH (UPDLOCK, HOLDLOCK)
        WHERE IdUsuario=@IdUsuario;
        IF @UltimoEnvioUtc>DATEADD(SECOND, -60, SYSUTCDATETIME())
            THROW 50006, 'Espera un minuto antes de solicitar otro código.', 1;
        DELETE FROM dbo.CambiosCorreoPendientes WHERE IdUsuario=@IdUsuario;
        INSERT dbo.CambiosCorreoPendientes
            (IdUsuario, CorreoNuevo, Sal, CodigoHash, ExpiraUtc, UltimoEnvioUtc, Intentos)
        VALUES (@IdUsuario, @CorreoNuevo, @Sal, @CodigoHash,
            DATEADD(MINUTE, 5, SYSUTCDATETIME()), SYSUTCDATETIME(), 0);
        COMMIT TRANSACTION;
        SELECT CAST(1 AS BIT);
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ConsultarSalCambioCorreo @CorreoNuevo VARCHAR(254)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Sal FROM dbo.CambiosCorreoPendientes
    WHERE CorreoNuevo=@CorreoNuevo AND ExpiraUtc>SYSUTCDATETIME() AND Intentos<5;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ConfirmarCambioCorreo
    @CorreoNuevo VARCHAR(254), @CodigoHash CHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @IdUsuario INT, @HashGuardado CHAR(64), @ExpiraUtc DATETIME2(3), @Intentos TINYINT;
    BEGIN TRY
        BEGIN TRANSACTION;
        SELECT @IdUsuario=IdUsuario, @HashGuardado=CodigoHash,
               @ExpiraUtc=ExpiraUtc, @Intentos=Intentos
        FROM dbo.CambiosCorreoPendientes WITH (UPDLOCK, HOLDLOCK)
        WHERE CorreoNuevo=@CorreoNuevo;
        IF @IdUsuario IS NULL
        BEGIN
            COMMIT TRANSACTION;
            SELECT CAST(0 AS BIT);
            RETURN;
        END;
        IF @ExpiraUtc<=SYSUTCDATETIME() OR @Intentos>=5
        BEGIN
            DELETE FROM dbo.CambiosCorreoPendientes WHERE IdUsuario=@IdUsuario;
            COMMIT TRANSACTION;
            SELECT CAST(0 AS BIT);
            RETURN;
        END;
        IF @HashGuardado<>@CodigoHash
        BEGIN
            UPDATE dbo.CambiosCorreoPendientes SET Intentos=Intentos+1
            WHERE IdUsuario=@IdUsuario AND Intentos<5;
            COMMIT TRANSACTION;
            SELECT CAST(0 AS BIT);
            RETURN;
        END;
        UPDATE dbo.Usuarios
        SET Correo=@CorreoNuevo, CorreoVerificado=1, SyncUpdatedUtc=SYSUTCDATETIME()
        WHERE IdUsuario=@IdUsuario AND Eliminado=0 AND CorreoVerificado=1
          AND NOT EXISTS (SELECT 1 FROM dbo.Usuarios otra WHERE otra.Correo=@CorreoNuevo
                          AND otra.IdUsuario<>@IdUsuario);
        IF @@ROWCOUNT=0
        BEGIN
            DELETE FROM dbo.CambiosCorreoPendientes WHERE IdUsuario=@IdUsuario;
            COMMIT TRANSACTION;
            SELECT CAST(0 AS BIT);
            RETURN;
        END;
        DELETE FROM dbo.CambiosCorreoPendientes WHERE IdUsuario=@IdUsuario;
        COMMIT TRANSACTION;
        SELECT CAST(1 AS BIT);
    END TRY
    BEGIN CATCH
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_CancelarCambioCorreo
    @IdUsuario INT, @CorreoNuevo VARCHAR(254)
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.CambiosCorreoPendientes
    WHERE IdUsuario=@IdUsuario AND CorreoNuevo=@CorreoNuevo;
END;
GO
