USE SIGEVA_DB;
GO
IF OBJECT_ID('dbo.HorarioAtencion','U') IS NULL
BEGIN
 CREATE TABLE dbo.HorarioAtencion (
  DiaSemana TINYINT NOT NULL CONSTRAINT PK_HorarioAtencion PRIMARY KEY,
  Habilitado BIT NOT NULL,
  HoraInicio TIME(0) NULL,
  HoraFin TIME(0) NULL,
  CONSTRAINT CK_HorarioDia CHECK(DiaSemana BETWEEN 1 AND 7),
  CONSTRAINT CK_HorarioRango CHECK(Habilitado=0 OR (HoraInicio IS NOT NULL AND HoraFin IS NOT NULL AND HoraInicio<HoraFin))
 );
 INSERT dbo.HorarioAtencion(DiaSemana,Habilitado,HoraInicio,HoraFin) VALUES
 (1,1,'08:00','17:00'),(2,1,'08:00','17:00'),(3,1,'08:00','17:00'),
 (4,1,'08:00','17:00'),(5,1,'08:00','17:00'),(6,0,NULL,NULL),(7,0,NULL,NULL);
END;
GO
