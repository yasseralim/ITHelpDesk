-- =============================================================================
-- ITHelpDeskDB - Idempotent Database Creation, Schema, Indexes & Seed Script
-- Target Server: Microsoft SQL Server 2019 / 2022
-- Safe to re-run: Never drops existing databases, tables, or data.
-- =============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

USE [master];
GO

IF DB_ID(N'ITHelpDeskDB') IS NULL
BEGIN
    CREATE DATABASE [ITHelpDeskDB];
END
GO

-- Create dedicated application SQL login (separate from sa)
-- IMPORTANT: Replace <CHANGE_ME_STRONG_PASSWORD> before executing in SQL Server.
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'ithelpdesk_user')
BEGIN
    CREATE LOGIN [ithelpdesk_user]
        WITH PASSWORD = N'<CHANGE_ME_STRONG_PASSWORD>',
             DEFAULT_DATABASE = [ITHelpDeskDB],
             CHECK_EXPIRATION = OFF,
             CHECK_POLICY = ON;
END
GO

USE [ITHelpDeskDB];
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'ithelpdesk_user')
BEGIN
    CREATE USER [ithelpdesk_user] FOR LOGIN [ithelpdesk_user];
END
GO

IF IS_ROLEMEMBER(N'db_owner', N'ithelpdesk_user') = 0
BEGIN
    ALTER ROLE [db_owner] ADD MEMBER [ithelpdesk_user];
END
GO

-- EF Core Migrations History Table
IF OBJECT_ID(N'[dbo].[__EFMigrationsHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END
GO

-- 1. AspNetRoles
IF OBJECT_ID(N'[dbo].[AspNetRoles]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'RoleNameIndex' AND object_id = OBJECT_ID(N'[dbo].[AspNetRoles]'))
    CREATE UNIQUE INDEX [RoleNameIndex] ON [dbo].[AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO

-- 2. Departments
IF OBJECT_ID(N'[dbo].[Departments]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Departments] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [DepartmentCode] nvarchar(50) NOT NULL,
        [DepartmentName] nvarchar(200) NOT NULL,
        [IsActive] bit NOT NULL CONSTRAINT [DF_Departments_IsActive] DEFAULT (1),
        [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_Departments_CreatedAt] DEFAULT (GETUTCDATE()),
        CONSTRAINT [PK_Departments] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE INDEX [IX_Departments_DepartmentCode] ON [dbo].[Departments] ([DepartmentCode]);
END
GO

-- 3. AspNetUsers
IF OBJECT_ID(N'[dbo].[AspNetUsers]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [FullName] nvarchar(200) NOT NULL,
        [EmployeeCode] nvarchar(50) NULL,
        [DepartmentId] int NULL,
        [IsActive] bit NOT NULL CONSTRAINT [DF_AspNetUsers_IsActive] DEFAULT (1),
        [PreferredLanguage] nvarchar(10) NOT NULL CONSTRAINT [DF_AspNetUsers_PreferredLanguage] DEFAULT (N'ar-EG'),
        [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_AspNetUsers_CreatedAt] DEFAULT (GETUTCDATE()),
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUsers_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [dbo].[Departments]([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [EmailIndex] ON [dbo].[AspNetUsers] ([NormalizedEmail]);
    CREATE UNIQUE INDEX [UX_AspNetUsers_NormalizedEmail] ON [dbo].[AspNetUsers] ([NormalizedEmail]) WHERE [NormalizedEmail] IS NOT NULL;
    CREATE UNIQUE INDEX [UserNameIndex] ON [dbo].[AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
    CREATE INDEX [IX_AspNetUsers_DepartmentId] ON [dbo].[AspNetUsers] ([DepartmentId]);
    CREATE UNIQUE INDEX [IX_AspNetUsers_EmployeeCode] ON [dbo].[AspNetUsers] ([EmployeeCode]) WHERE [EmployeeCode] IS NOT NULL;
END
GO

-- 4. Identity Supporting Tables
IF OBJECT_ID(N'[dbo].[AspNetRoleClaims]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetRoleClaims] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[AspNetRoles]([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [dbo].[AspNetRoleClaims] ([RoleId]);
END
GO

IF OBJECT_ID(N'[dbo].[AspNetUserClaims]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUserClaims] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [dbo].[AspNetUserClaims] ([UserId]);
END
GO

IF OBJECT_ID(N'[dbo].[AspNetUserLogins]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [dbo].[AspNetUserLogins] ([UserId]);
END
GO

IF OBJECT_ID(N'[dbo].[AspNetUserRoles]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[AspNetRoles]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [dbo].[AspNetUserRoles] ([RoleId]);
END
GO

IF OBJECT_ID(N'[dbo].[AspNetUserTokens]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE CASCADE
    );
END
GO

-- 5. TicketCategories
IF OBJECT_ID(N'[dbo].[TicketCategories]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TicketCategories] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [NameAr] nvarchar(150) NOT NULL,
        [Description] nvarchar(500) NULL,
        [DescriptionAr] nvarchar(500) NULL,
        [IsActive] bit NOT NULL CONSTRAINT [DF_TicketCategories_IsActive] DEFAULT (1),
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_TicketCategories] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE INDEX [IX_TicketCategories_Name] ON [dbo].[TicketCategories] ([Name]);
END
GO

-- 6. TicketPriorities
IF OBJECT_ID(N'[dbo].[TicketPriorities]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TicketPriorities] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [NameAr] nvarchar(100) NOT NULL,
        [Level] int NOT NULL,
        [ResponseTimeHours] int NOT NULL,
        [ResolutionTimeHours] int NOT NULL,
        [IsActive] bit NOT NULL CONSTRAINT [DF_TicketPriorities_IsActive] DEFAULT (1),
        CONSTRAINT [PK_TicketPriorities] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE INDEX [IX_TicketPriorities_Name] ON [dbo].[TicketPriorities] ([Name]);
    CREATE UNIQUE INDEX [IX_TicketPriorities_Level] ON [dbo].[TicketPriorities] ([Level]);
END
GO

-- 7. TicketStatuses
IF OBJECT_ID(N'[dbo].[TicketStatuses]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TicketStatuses] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [NameAr] nvarchar(100) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsFinal] bit NOT NULL,
        CONSTRAINT [PK_TicketStatuses] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE INDEX [IX_TicketStatuses_Code] ON [dbo].[TicketStatuses] ([Code]);
END
GO

-- 8. TicketSequences
IF OBJECT_ID(N'[dbo].[TicketSequences]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TicketSequences] (
        [Year] int NOT NULL,
        [LastNumber] int NOT NULL,
        CONSTRAINT [PK_TicketSequences] PRIMARY KEY ([Year])
    );
END
GO

-- 9. Tickets
IF OBJECT_ID(N'[dbo].[Tickets]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Tickets] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [TicketNumber] nvarchar(50) NOT NULL,
        [Title] nvarchar(250) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [AssignedToUserId] nvarchar(450) NULL,
        [CategoryId] int NOT NULL,
        [PriorityId] int NOT NULL,
        [StatusId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_Tickets_CreatedAt] DEFAULT (GETUTCDATE()),
        [UpdatedAt] datetime2 NOT NULL CONSTRAINT [DF_Tickets_UpdatedAt] DEFAULT (GETUTCDATE()),
        [AssignedAt] datetime2 NULL,
        [FirstResponseAt] datetime2 NULL,
        [ResolvedAt] datetime2 NULL,
        [ClosedAt] datetime2 NULL,
        [ResponseDueAt] datetime2 NULL,
        [ResolutionDueAt] datetime2 NULL,
        [ReopenCount] int NOT NULL CONSTRAINT [DF_Tickets_ReopenCount] DEFAULT (0),
        [IsDeleted] bit NOT NULL CONSTRAINT [DF_Tickets_IsDeleted] DEFAULT (0),
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Tickets] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Tickets_AspNetUsers_CreatedByUserId] FOREIGN KEY ([CreatedByUserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Tickets_AspNetUsers_AssignedToUserId] FOREIGN KEY ([AssignedToUserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Tickets_TicketCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[TicketCategories]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Tickets_TicketPriorities_PriorityId] FOREIGN KEY ([PriorityId]) REFERENCES [dbo].[TicketPriorities]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Tickets_TicketStatuses_StatusId] FOREIGN KEY ([StatusId]) REFERENCES [dbo].[TicketStatuses]([Id]) ON DELETE NO ACTION
    );
    CREATE UNIQUE INDEX [IX_Tickets_TicketNumber] ON [dbo].[Tickets] ([TicketNumber]);
    CREATE INDEX [IX_Tickets_CreatedByUserId] ON [dbo].[Tickets] ([CreatedByUserId]);
    CREATE INDEX [IX_Tickets_AssignedToUserId] ON [dbo].[Tickets] ([AssignedToUserId]);
    CREATE INDEX [IX_Tickets_CategoryId] ON [dbo].[Tickets] ([CategoryId]);
    CREATE INDEX [IX_Tickets_PriorityId] ON [dbo].[Tickets] ([PriorityId]);
    CREATE INDEX [IX_Tickets_StatusId] ON [dbo].[Tickets] ([StatusId]);
    CREATE INDEX [IX_Tickets_CreatedAt] ON [dbo].[Tickets] ([CreatedAt]);
    CREATE INDEX [IX_Tickets_IsDeleted_StatusId_AssignedToUserId] ON [dbo].[Tickets] ([IsDeleted], [StatusId], [AssignedToUserId]);
END
GO

-- 10. TicketComments
IF OBJECT_ID(N'[dbo].[TicketComments]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TicketComments] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [TicketId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [CommentText] nvarchar(max) NOT NULL,
        [IsInternal] bit NOT NULL CONSTRAINT [DF_TicketComments_IsInternal] DEFAULT (0),
        [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_TicketComments_CreatedAt] DEFAULT (GETUTCDATE()),
        CONSTRAINT [PK_TicketComments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TicketComments_Tickets_TicketId] FOREIGN KEY ([TicketId]) REFERENCES [dbo].[Tickets]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TicketComments_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_TicketComments_TicketId] ON [dbo].[TicketComments] ([TicketId]);
    CREATE INDEX [IX_TicketComments_TicketId_IsInternal] ON [dbo].[TicketComments] ([TicketId], [IsInternal]);
    CREATE INDEX [IX_TicketComments_UserId] ON [dbo].[TicketComments] ([UserId]);
END
GO

-- 11. TicketAttachments
IF OBJECT_ID(N'[dbo].[TicketAttachments]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TicketAttachments] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [TicketId] int NOT NULL,
        [CommentId] int NULL,
        [UploadedByUserId] nvarchar(450) NOT NULL,
        [OriginalFileName] nvarchar(260) NOT NULL,
        [StoredFileName] nvarchar(260) NOT NULL,
        [FilePath] nvarchar(500) NOT NULL,
        [ContentType] nvarchar(150) NOT NULL,
        [FileSize] bigint NOT NULL,
        [UploadedAt] datetime2 NOT NULL CONSTRAINT [DF_TicketAttachments_UploadedAt] DEFAULT (GETUTCDATE()),
        CONSTRAINT [PK_TicketAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TicketAttachments_Tickets_TicketId] FOREIGN KEY ([TicketId]) REFERENCES [dbo].[Tickets]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TicketAttachments_TicketComments_CommentId] FOREIGN KEY ([CommentId]) REFERENCES [dbo].[TicketComments]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TicketAttachments_AspNetUsers_UploadedByUserId] FOREIGN KEY ([UploadedByUserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_TicketAttachments_TicketId] ON [dbo].[TicketAttachments] ([TicketId]);
    CREATE INDEX [IX_TicketAttachments_CommentId] ON [dbo].[TicketAttachments] ([CommentId]);
    CREATE UNIQUE INDEX [IX_TicketAttachments_StoredFileName] ON [dbo].[TicketAttachments] ([StoredFileName]);
    CREATE INDEX [IX_TicketAttachments_UploadedByUserId] ON [dbo].[TicketAttachments] ([UploadedByUserId]);
END
GO

-- 12. TicketAssignmentHistory
IF OBJECT_ID(N'[dbo].[TicketAssignmentHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TicketAssignmentHistory] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [TicketId] int NOT NULL,
        [AssignedFromUserId] nvarchar(450) NULL,
        [AssignedToUserId] nvarchar(450) NOT NULL,
        [AssignedByUserId] nvarchar(450) NOT NULL,
        [AssignedAt] datetime2 NOT NULL CONSTRAINT [DF_TicketAssignmentHistory_AssignedAt] DEFAULT (GETUTCDATE()),
        [Notes] nvarchar(1000) NULL,
        CONSTRAINT [PK_TicketAssignmentHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TicketAssignmentHistory_Tickets_TicketId] FOREIGN KEY ([TicketId]) REFERENCES [dbo].[Tickets]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TicketAssignmentHistory_AspNetUsers_AssignedFromUserId] FOREIGN KEY ([AssignedFromUserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TicketAssignmentHistory_AspNetUsers_AssignedToUserId] FOREIGN KEY ([AssignedToUserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TicketAssignmentHistory_AspNetUsers_AssignedByUserId] FOREIGN KEY ([AssignedByUserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_TicketAssignmentHistory_TicketId] ON [dbo].[TicketAssignmentHistory] ([TicketId]);
    CREATE INDEX [IX_TicketAssignmentHistory_AssignedToUserId] ON [dbo].[TicketAssignmentHistory] ([AssignedToUserId]);
    CREATE INDEX [IX_TicketAssignmentHistory_AssignedFromUserId] ON [dbo].[TicketAssignmentHistory] ([AssignedFromUserId]);
    CREATE INDEX [IX_TicketAssignmentHistory_AssignedByUserId] ON [dbo].[TicketAssignmentHistory] ([AssignedByUserId]);
END
GO

-- 13. TicketHistory
IF OBJECT_ID(N'[dbo].[TicketHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TicketHistory] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [TicketId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [ActionType] nvarchar(100) NOT NULL,
        [OldValue] nvarchar(500) NULL,
        [NewValue] nvarchar(500) NULL,
        [Details] nvarchar(1000) NULL,
        [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_TicketHistory_CreatedAt] DEFAULT (GETUTCDATE()),
        CONSTRAINT [PK_TicketHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TicketHistory_Tickets_TicketId] FOREIGN KEY ([TicketId]) REFERENCES [dbo].[Tickets]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TicketHistory_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_TicketHistory_TicketId] ON [dbo].[TicketHistory] ([TicketId]);
    CREATE INDEX [IX_TicketHistory_UserId] ON [dbo].[TicketHistory] ([UserId]);
    CREATE INDEX [IX_TicketHistory_CreatedAt] ON [dbo].[TicketHistory] ([CreatedAt]);
END
GO

-- 14. Notifications
IF OBJECT_ID(N'[dbo].[Notifications]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Notifications] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [TicketId] int NULL,
        [Title] nvarchar(200) NOT NULL,
        [Message] nvarchar(1000) NOT NULL,
        [IsRead] bit NOT NULL CONSTRAINT [DF_Notifications_IsRead] DEFAULT (0),
        [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_Notifications_CreatedAt] DEFAULT (GETUTCDATE()),
        [ReadAt] datetime2 NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Notifications_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers]([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Notifications_Tickets_TicketId] FOREIGN KEY ([TicketId]) REFERENCES [dbo].[Tickets]([Id]) ON DELETE NO ACTION
    );
    CREATE INDEX [IX_Notifications_TicketId] ON [dbo].[Notifications] ([TicketId]);
    CREATE INDEX [IX_Notifications_UserId_IsRead_CreatedAt] ON [dbo].[Notifications] ([UserId], [IsRead], [CreatedAt]);
END
GO

-- 15. SystemSettings
IF OBJECT_ID(N'[dbo].[SystemSettings]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[SystemSettings] (
        [Id] int IDENTITY(1,1) NOT NULL,
        [SettingKey] nvarchar(100) NOT NULL,
        [SettingValue] nvarchar(500) NOT NULL,
        [Description] nvarchar(500) NULL,
        CONSTRAINT [PK_SystemSettings] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE INDEX [IX_SystemSettings_SettingKey] ON [dbo].[SystemSettings] ([SettingKey]);
END
GO

-- Record InitialCreate migration in __EFMigrationsHistory
IF NOT EXISTS (SELECT 1 FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = N'20261207000000_InitialCreate')
BEGIN
    INSERT INTO [dbo].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207000000_InitialCreate', N'10.0.0');
END
GO

-- =============================================================================
-- IDEMPOTENT SEED DATA
-- =============================================================================

-- Roles
IF NOT EXISTS (SELECT 1 FROM [dbo].[AspNetRoles] WHERE [NormalizedName] = N'ADMIN')
    INSERT INTO [dbo].[AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp]) VALUES (NEWID(), N'Admin', N'ADMIN', NEWID());
IF NOT EXISTS (SELECT 1 FROM [dbo].[AspNetRoles] WHERE [NormalizedName] = N'ITSUPERVISOR')
    INSERT INTO [dbo].[AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp]) VALUES (NEWID(), N'ITSupervisor', N'ITSUPERVISOR', NEWID());
IF NOT EXISTS (SELECT 1 FROM [dbo].[AspNetRoles] WHERE [NormalizedName] = N'SUPPORTAGENT')
    INSERT INTO [dbo].[AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp]) VALUES (NEWID(), N'SupportAgent', N'SUPPORTAGENT', NEWID());
IF NOT EXISTS (SELECT 1 FROM [dbo].[AspNetRoles] WHERE [NormalizedName] = N'EMPLOYEE')
    INSERT INTO [dbo].[AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp]) VALUES (NEWID(), N'Employee', N'EMPLOYEE', NEWID());
GO

-- Departments
IF NOT EXISTS (SELECT 1 FROM [dbo].[Departments] WHERE [DepartmentCode] = N'IT')
    INSERT INTO [dbo].[Departments] ([DepartmentCode], [DepartmentName], [IsActive]) VALUES (N'IT', N'Information Technology', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[Departments] WHERE [DepartmentCode] = N'HR')
    INSERT INTO [dbo].[Departments] ([DepartmentCode], [DepartmentName], [IsActive]) VALUES (N'HR', N'Human Resources', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[Departments] WHERE [DepartmentCode] = N'FIN')
    INSERT INTO [dbo].[Departments] ([DepartmentCode], [DepartmentName], [IsActive]) VALUES (N'FIN', N'Finance', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[Departments] WHERE [DepartmentCode] = N'OPS')
    INSERT INTO [dbo].[Departments] ([DepartmentCode], [DepartmentName], [IsActive]) VALUES (N'OPS', N'Operations', 1);
GO

-- Ticket Categories (Arabic + English)
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketCategories] WHERE [Name] = N'Computer & Laptop')
    INSERT INTO [dbo].[TicketCategories] ([Name], [NameAr], [Description], [DescriptionAr], [IsActive], [SortOrder])
    VALUES (N'Computer & Laptop', N'الكمبيوتر واللابتوب', N'Desktop, laptop, and OS issues', N'مشاكل أجهزة الكمبيوتر واللابتوب وأنظمة التشغيل', 1, 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketCategories] WHERE [Name] = N'Printer')
    INSERT INTO [dbo].[TicketCategories] ([Name], [NameAr], [Description], [DescriptionAr], [IsActive], [SortOrder])
    VALUES (N'Printer', N'الطابعات والماسحات', N'Printers, scanners, and toners', N'الطابعات والماسحات الضوئية والأحبار', 1, 2);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketCategories] WHERE [Name] = N'Network & Internet')
    INSERT INTO [dbo].[TicketCategories] ([Name], [NameAr], [Description], [DescriptionAr], [IsActive], [SortOrder])
    VALUES (N'Network & Internet', N'الشبكة والإنترنت', N'Wi-Fi, LAN, VPN, and connectivity', N'مشاكل الشبكة والإنترنت والـ VPN', 1, 3);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketCategories] WHERE [Name] = N'Email')
    INSERT INTO [dbo].[TicketCategories] ([Name], [NameAr], [Description], [DescriptionAr], [IsActive], [SortOrder])
    VALUES (N'Email', N'البريد الإلكتروني', N'Email accounts, Outlook, and delivery issues', N'حسابات البريد الإلكتروني ومشاكل الإرسال والاستقبال', 1, 4);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketCategories] WHERE [Name] = N'Software')
    INSERT INTO [dbo].[TicketCategories] ([Name], [NameAr], [Description], [DescriptionAr], [IsActive], [SortOrder])
    VALUES (N'Software', N'البرامج والتطبيقات', N'Application installation, licenses, and errors', N'تثبيت البرامج والتراخيص والأخطاء', 1, 5);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketCategories] WHERE [Name] = N'User Account')
    INSERT INTO [dbo].[TicketCategories] ([Name], [NameAr], [Description], [DescriptionAr], [IsActive], [SortOrder])
    VALUES (N'User Account', N'حسابات المستخدمين', N'Active Directory, passwords, and permissions', N'حسابات المستخدمين وكلمات المرور والصلاحيات', 1, 6);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketCategories] WHERE [Name] = N'Hardware')
    INSERT INTO [dbo].[TicketCategories] ([Name], [NameAr], [Description], [DescriptionAr], [IsActive], [SortOrder])
    VALUES (N'Hardware', N'الأجهزة والمعدات', N'Monitors, keyboards, peripherals, and devices', N'الشاشات والملحقات والمعدات', 1, 7);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketCategories] WHERE [Name] = N'Other')
    INSERT INTO [dbo].[TicketCategories] ([Name], [NameAr], [Description], [DescriptionAr], [IsActive], [SortOrder])
    VALUES (N'Other', N'أخرى', N'General IT requests', N'طلبات دعم فني عامة', 1, 8);
GO

-- Ticket Priorities
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketPriorities] WHERE [Name] = N'Low')
    INSERT INTO [dbo].[TicketPriorities] ([Name], [NameAr], [Level], [ResponseTimeHours], [ResolutionTimeHours], [IsActive])
    VALUES (N'Low', N'منخفضة', 1, 24, 72, 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketPriorities] WHERE [Name] = N'Normal')
    INSERT INTO [dbo].[TicketPriorities] ([Name], [NameAr], [Level], [ResponseTimeHours], [ResolutionTimeHours], [IsActive])
    VALUES (N'Normal', N'عادية', 2, 8, 24, 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketPriorities] WHERE [Name] = N'High')
    INSERT INTO [dbo].[TicketPriorities] ([Name], [NameAr], [Level], [ResponseTimeHours], [ResolutionTimeHours], [IsActive])
    VALUES (N'High', N'عالية', 3, 4, 12, 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketPriorities] WHERE [Name] = N'Critical')
    INSERT INTO [dbo].[TicketPriorities] ([Name], [NameAr], [Level], [ResponseTimeHours], [ResolutionTimeHours], [IsActive])
    VALUES (N'Critical', N'حرجة', 4, 1, 4, 1);
GO

-- Ticket Statuses
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketStatuses] WHERE [Code] = N'New')
    INSERT INTO [dbo].[TicketStatuses] ([Code], [Name], [NameAr], [SortOrder], [IsFinal]) VALUES (N'New', N'New', N'جديد', 1, 0);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketStatuses] WHERE [Code] = N'Assigned')
    INSERT INTO [dbo].[TicketStatuses] ([Code], [Name], [NameAr], [SortOrder], [IsFinal]) VALUES (N'Assigned', N'Assigned', N'تم التعيين', 2, 0);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketStatuses] WHERE [Code] = N'InProgress')
    INSERT INTO [dbo].[TicketStatuses] ([Code], [Name], [NameAr], [SortOrder], [IsFinal]) VALUES (N'InProgress', N'In Progress', N'قيد المعالجة', 3, 0);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketStatuses] WHERE [Code] = N'Pending')
    INSERT INTO [dbo].[TicketStatuses] ([Code], [Name], [NameAr], [SortOrder], [IsFinal]) VALUES (N'Pending', N'Pending', N'معلق', 4, 0);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketStatuses] WHERE [Code] = N'Resolved')
    INSERT INTO [dbo].[TicketStatuses] ([Code], [Name], [NameAr], [SortOrder], [IsFinal]) VALUES (N'Resolved', N'Resolved', N'تم الحل', 5, 0);
IF NOT EXISTS (SELECT 1 FROM [dbo].[TicketStatuses] WHERE [Code] = N'Closed')
    INSERT INTO [dbo].[TicketStatuses] ([Code], [Name], [NameAr], [SortOrder], [IsFinal]) VALUES (N'Closed', N'Closed', N'مغلق', 6, 1);
GO

-- System Settings
DECLARE @NormalPriorityId nvarchar(20) = CAST((SELECT TOP 1 Id FROM [dbo].[TicketPriorities] WHERE [Name] = N'Normal') AS nvarchar(20));

IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'TicketPrefix')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'TicketPrefix', N'IT', N'Prefix used for generated ticket numbers (e.g., IT-2026-000001)');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'MaxAttachmentSizeMB')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'MaxAttachmentSizeMB', N'10', N'Maximum allowed attachment upload size in megabytes');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'DefaultPriorityId')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'DefaultPriorityId', ISNULL(@NormalPriorityId, N'2'), N'Default priority ID for new tickets');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'AllowEmployeeReopen')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'AllowEmployeeReopen', N'true', N'Whether employees are allowed to reopen resolved tickets');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'DefaultLanguage')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'DefaultLanguage', N'ar-EG', N'Default system language (ar-EG or en-US)');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'SlaLowResponseHours')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'SlaLowResponseHours', N'24', N'SLA response time target (hours) for Low priority');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'SlaLowResolutionHours')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'SlaLowResolutionHours', N'72', N'SLA resolution time target (hours) for Low priority');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'SlaNormalResponseHours')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'SlaNormalResponseHours', N'8', N'SLA response time target (hours) for Normal priority');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'SlaNormalResolutionHours')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'SlaNormalResolutionHours', N'24', N'SLA resolution time target (hours) for Normal priority');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'SlaHighResponseHours')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'SlaHighResponseHours', N'4', N'SLA response time target (hours) for High priority');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'SlaHighResolutionHours')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'SlaHighResolutionHours', N'12', N'SLA resolution time target (hours) for High priority');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'SlaCriticalResponseHours')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'SlaCriticalResponseHours', N'1', N'SLA response time target (hours) for Critical priority');
IF NOT EXISTS (SELECT 1 FROM [dbo].[SystemSettings] WHERE [SettingKey] = N'SlaCriticalResolutionHours')
    INSERT INTO [dbo].[SystemSettings] ([SettingKey], [SettingValue], [Description]) VALUES (N'SlaCriticalResolutionHours', N'4', N'SLA resolution time target (hours) for Critical priority');
GO
