-- SIGEVA / HU-AUT-003. Ejecutar en SIGEVA_DB tras respaldar la base.
USE SIGEVA_DB;
GO
CREATE OR ALTER PROCEDURE dbo.GuardarRol
 @IdRol INT = NULL, @NombreRol VARCHAR(50), @Estado BIT = 1
AS
BEGIN
 SET NOCOUNT ON;
 SET @NombreRol = LTRIM(RTRIM(@NombreRol));
 IF @NombreRol IS NULL OR LEN(@NombreRol) = 0 THROW 51001, 'Nombre del rol requerido.', 1;
 IF EXISTS(SELECT 1 FROM dbo.Roles WHERE NombreRol = @NombreRol AND (@IdRol IS NULL OR IdRol <> @IdRol))
  THROW 51002, 'Ya existe un rol con ese nombre.', 1;
 IF @IdRol IS NULL
 BEGIN
  INSERT INTO dbo.Roles(NombreRol,Estado) VALUES(@NombreRol,@Estado);
  SELECT CAST(SCOPE_IDENTITY() AS INT) AS IdRol;
 END
 ELSE
 BEGIN
  UPDATE dbo.Roles SET NombreRol=@NombreRol,Estado=@Estado WHERE IdRol=@IdRol;
  IF @@ROWCOUNT=0 THROW 51003, 'Rol inexistente.', 1;
  SELECT @IdRol AS IdRol;
 END
END;
GO
CREATE OR ALTER PROCEDURE dbo.ListarRolesAdministracion
AS
BEGIN
 SET NOCOUNT ON;
 SELECT IdRol,NombreRol,Estado FROM dbo.Roles ORDER BY NombreRol;
END;
GO
CREATE OR ALTER PROCEDURE dbo.ListarPermisosAdministracion
AS
BEGIN
 SET NOCOUNT ON;
 SELECT IdPermiso,NombrePermiso,Descripcion,Estado FROM dbo.Permisos ORDER BY NombrePermiso;
END;
GO
CREATE OR ALTER PROCEDURE dbo.RevocarPermisoRol
 @IdRol INT,@IdPermiso INT
AS
BEGIN
 SET NOCOUNT ON;
 DELETE FROM dbo.RolesPermisos WHERE IdRol=@IdRol AND IdPermiso=@IdPermiso;
 SELECT @@ROWCOUNT AS FilasAfectadas;
END;
GO
CREATE OR ALTER PROCEDURE dbo.EliminarRolSeguro
 @IdRol INT
AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 BEGIN TRANSACTION;
 IF NOT EXISTS(SELECT 1 FROM dbo.Roles WHERE IdRol=@IdRol)
 BEGIN ROLLBACK; THROW 51004, 'Rol inexistente.', 1; END;
 IF EXISTS(SELECT 1 FROM dbo.Usuarios WHERE IdRol=@IdRol)
 BEGIN ROLLBACK; THROW 51005, 'No se puede eliminar un rol asignado a usuarios.', 1; END;
 DELETE FROM dbo.RolesPermisos WHERE IdRol=@IdRol;
 DELETE FROM dbo.Roles WHERE IdRol=@IdRol;
 COMMIT TRANSACTION;
 SELECT 1 AS Resultado;
END;
GO
