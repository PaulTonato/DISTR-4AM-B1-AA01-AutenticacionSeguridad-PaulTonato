-- =====================================================================================
-- SCRIPT DE CREACION Y CONFIGURACION DE BASES DE DATOS - ACTIVIDAD AA01
-- Materia: Aplicaciones Distribuidas
-- =====================================================================================

-- -------------------------------------------------------------------------------------
-- 1. BASE DE DATOS: AuthDB (Autenticación y Credenciales)
-- -------------------------------------------------------------------------------------
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'AuthDB')
BEGIN
    CREATE DATABASE AuthDB;
END
GO

USE AuthDB;
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'UsuariosCredenciales')
BEGIN
    CREATE TABLE UsuariosCredenciales (
        UsuarioId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
        Email NVARCHAR(150) NOT NULL UNIQUE,
        PasswordHash NVARCHAR(MAX) NULL,
        Rol NVARCHAR(20) NOT NULL DEFAULT 'Cliente',
        EsCuentaActiva BIT NOT NULL DEFAULT 1,
        GoogleSubId NVARCHAR(255) NULL,
        ResetPasswordToken NVARCHAR(255) NULL,
        ResetPasswordTokenExpiracion DATETIME2 NULL,
        AccessFailedCount INT NOT NULL DEFAULT 0,
        LockoutEnd DATETIME2 NULL,
        FechaCreacion DATETIME2 NOT NULL DEFAULT GETUTCDATE()
    );
END
GO

-- -------------------------------------------------------------------------------------
-- 2. BASE DE DATOS: UsuariosDB (Perfiles y Datos de Usuario)
-- -------------------------------------------------------------------------------------
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'UsuariosDB')
BEGIN
    CREATE DATABASE UsuariosDB;
END
GO

USE UsuariosDB;
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'PerfilesUsuarios')
BEGIN
    CREATE TABLE PerfilesUsuarios (
        PerfilId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
        UsuarioId UNIQUEIDENTIFIER NOT NULL UNIQUE,
        Nombre NVARCHAR(100) NOT NULL,
        Apellido NVARCHAR(100) NOT NULL,
        Email NVARCHAR(150) NOT NULL,
        Telefono NVARCHAR(20) NULL,
        FechaRegistro DATETIME2 NOT NULL DEFAULT GETUTCDATE()
    );
END
GO

-- -------------------------------------------------------------------------------------
-- 3. BASE DE DATOS: NotificacionesDB (Bitácora de Envíos de Correo)
-- -------------------------------------------------------------------------------------
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'NotificacionesDB')
BEGIN
    CREATE DATABASE NotificacionesDB;
END
GO

USE NotificacionesDB;
GO

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'HistorialNotificaciones')
BEGIN
    CREATE TABLE HistorialNotificaciones (
        NotificacionId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY DEFAULT NEWID(),
        Destinatario NVARCHAR(150) NOT NULL,
        Asunto NVARCHAR(200) NOT NULL,
        Contenido NVARCHAR(MAX) NOT NULL,
        EstadoEnvio NVARCHAR(250) NOT NULL DEFAULT 'Enviado',
        FechaEnvio DATETIME2 NOT NULL DEFAULT GETUTCDATE()
    );
END
GO
