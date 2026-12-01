SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Limpia el esquema de la primera versión de esta migración, que guardaba
-- el nombre y el hash temporalmente junto al código.
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = 'CK_CodigosVerificacion_DatosRestauracion'
             AND parent_object_id = OBJECT_ID('dbo.CodigosVerificacion'))
    ALTER TABLE dbo.CodigosVerificacion DROP CONSTRAINT CK_CodigosVerificacion_DatosRestauracion;
GO
IF COL_LENGTH('dbo.CodigosVerificacion', 'NombreRestauracion') IS NOT NULL
    ALTER TABLE dbo.CodigosVerificacion DROP COLUMN NombreRestauracion;
GO
IF COL_LENGTH('dbo.CodigosVerificacion', 'ContrasenaHashRestauracion') IS NOT NULL
    ALTER TABLE dbo.CodigosVerificacion DROP COLUMN ContrasenaHashRestauracion;
GO
IF COL_LENGTH('dbo.CodigosVerificacion', 'EsRestauracion') IS NULL
    ALTER TABLE dbo.CodigosVerificacion ADD EsRestauracion BIT NOT NULL
        CONSTRAINT DF_CodigosVerificacion_EsRestauracion DEFAULT 0;
GO

CREATE OR ALTER PROCEDURE dbo.sp_PrepararRestauracionCuenta
    @Correo VARCHAR(254), @Sal VARCHAR(24), @CodigoHash CHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

    DECLARE @IdUsuario INT;
    SELECT @IdUsuario = IdUsuario
    FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK)
    WHERE Correo = @Correo AND Eliminado = 1;

    IF @IdUsuario IS NULL
    BEGIN
        COMMIT;
        SELECT CAST(0 AS BIT);
        RETURN;
    END;

    IF EXISTS (SELECT 1 FROM dbo.CodigosVerificacion WITH (UPDLOCK, HOLDLOCK)
               WHERE IdUsuario = @IdUsuario AND Correo = @Correo
                 AND UltimoEnvioUtc > DATEADD(SECOND, -60, SYSUTCDATETIME()))
    BEGIN
        ROLLBACK;
        THROW 50006, 'Espere un minuto antes de solicitar otro código.', 1;
    END;

    DELETE dbo.CodigosVerificacion WHERE IdUsuario = @IdUsuario AND Correo = @Correo;
    INSERT dbo.CodigosVerificacion
        (IdUsuario, Correo, Sal, CodigoHash, ExpiraUtc, UltimoEnvioUtc, Intentos, EsRestauracion)
    VALUES
        (@IdUsuario, @Correo, @Sal, @CodigoHash, DATEADD(MINUTE, 10, SYSUTCDATETIME()),
         SYSUTCDATETIME(), 0, 1);

    COMMIT;
    SELECT CAST(1 AS BIT);
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ConsultarSalRestauracionCuenta
    @Correo VARCHAR(254)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @IdUsuario INT;
    SELECT @IdUsuario = IdUsuario FROM dbo.Usuarios
    WHERE Correo = @Correo AND Eliminado = 1;

    IF @IdUsuario IS NULL RETURN;

    SELECT c.Sal FROM dbo.CodigosVerificacion c
    INNER JOIN dbo.Usuarios u ON u.IdUsuario = c.IdUsuario AND u.Correo = c.Correo
    WHERE c.IdUsuario = @IdUsuario AND c.Correo = @Correo AND u.Eliminado = 1
      AND c.EsRestauracion = 1 AND c.ExpiraUtc > SYSUTCDATETIME() AND c.Intentos < 5;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ConfirmarRestauracionCuenta
    @Correo VARCHAR(254), @CodigoHash CHAR(64),
    @Nombre VARCHAR(50), @ContrasenaHash VARCHAR(255)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

    DECLARE @IdUsuario INT, @Hash CHAR(64), @Expira DATETIME2, @Intentos TINYINT;
    DECLARE @EsRestauracion BIT;
    SELECT @IdUsuario = IdUsuario FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK)
    WHERE Correo = @Correo AND Eliminado = 1;

    SELECT @Hash = CodigoHash, @Expira = ExpiraUtc, @Intentos = Intentos,
           @EsRestauracion = EsRestauracion
    FROM dbo.CodigosVerificacion WITH (UPDLOCK, HOLDLOCK)
    WHERE IdUsuario = @IdUsuario AND Correo = @Correo;

    IF @IdUsuario IS NULL OR @Hash IS NULL OR @EsRestauracion <> 1
       OR @Expira <= SYSUTCDATETIME() OR @Intentos >= 5
    BEGIN
        COMMIT;
        RETURN;
    END;

    IF @Hash <> @CodigoHash
    BEGIN
        UPDATE dbo.CodigosVerificacion SET Intentos = Intentos + 1
        WHERE IdUsuario = @IdUsuario AND Correo = @Correo;
        COMMIT;
        RETURN;
    END;

    UPDATE dbo.Usuarios
    SET Nombre = @Nombre, ContrasenaHash = @ContrasenaHash,
        CorreoVerificado = 1, Eliminado = 0, SyncUpdatedUtc = SYSUTCDATETIME()
    WHERE IdUsuario = @IdUsuario AND Correo = @Correo AND Eliminado = 1;
    IF @@ROWCOUNT <> 1
    BEGIN
        ROLLBACK;
        RETURN;
    END;

    DELETE dbo.CodigosVerificacion WHERE IdUsuario = @IdUsuario AND Correo = @Correo;
    COMMIT;
    SELECT @IdUsuario AS IdUsuario;
END;
GO
