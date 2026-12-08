USE SIGEVA_DB;
GO
-- Ejecutar una sola vez tras respaldo. No elimina ni modifica registros previos.
IF OBJECT_ID('dbo.ExpedienteArchivos','U') IS NULL
BEGIN
 CREATE TABLE dbo.ExpedienteArchivos (
  IdArchivo INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
  IdPaciente INT NOT NULL,
  IdRegistroClinico INT NULL,
  NombreOriginal NVARCHAR(200) NOT NULL,
  NombreInterno VARCHAR(100) NOT NULL UNIQUE,
  TipoMime VARCHAR(80) NOT NULL,
  TamanoBytes BIGINT NOT NULL,
  Categoria NVARCHAR(80) NULL,
  Descripcion NVARCHAR(300) NULL,
  Version INT NOT NULL CONSTRAINT DF_ExpArchivoVersion DEFAULT 1,
  Eliminado BIT NOT NULL CONSTRAINT DF_ExpArchivoEliminado DEFAULT 0,
  IdUsuarioRegistro INT NOT NULL,
  FechaRegistro DATETIME2 NOT NULL CONSTRAINT DF_ExpArchivoFecha DEFAULT SYSUTCDATETIME(),
  FechaModificacion DATETIME2 NULL,
  CONSTRAINT FK_ExpArchivoPaciente FOREIGN KEY(IdPaciente) REFERENCES dbo.Pacientes(IdPaciente),
  CONSTRAINT FK_ExpArchivoRegistro FOREIGN KEY(IdRegistroClinico) REFERENCES dbo.RegistrosClinicos(IdRegistroClinico),
  CONSTRAINT FK_ExpArchivoUsuario FOREIGN KEY(IdUsuarioRegistro) REFERENCES dbo.Usuarios(IdUsuario),
  CONSTRAINT CK_ExpArchivoTamano CHECK (TamanoBytes > 0 AND TamanoBytes <= 10485760)
 );
 CREATE INDEX IX_ExpArchivoPaciente ON dbo.ExpedienteArchivos(IdPaciente,Eliminado,FechaRegistro);
END
GO
-- No crear pedidos/ventas ficticios ni simular confirmaciones bancarias.
-- Las tablas ZonasEntrega, Entregas y Pagos ya existen en el respaldo.
