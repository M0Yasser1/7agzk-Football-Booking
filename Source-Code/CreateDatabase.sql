IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE TABLE [Coaches] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [Phone] nvarchar(20) NOT NULL,
        [Experience] nvarchar(1000) NOT NULL,
        [CoachImage] nvarchar(300) NULL,
        CONSTRAINT [PK_Coaches] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE TABLE [Fields] (
        [Id] int NOT NULL IDENTITY,
        [Type] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [FieldImage] nvarchar(300) NULL,
        CONSTRAINT [PK_Fields] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Email] nvarchar(150) NOT NULL,
        [Phone] nvarchar(20) NOT NULL,
        [Role] nvarchar(20) NOT NULL,
        [CreatedAt] date NOT NULL,
        [PasswordHash] nvarchar(500) NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE TABLE [TrainingSessions] (
        [Id] int NOT NULL IDENTITY,
        [StartTime] datetime2 NOT NULL,
        [EndTime] datetime2 NOT NULL,
        [price] float NOT NULL,
        [MaxPlayer] int NOT NULL,
        [FieldId] int NOT NULL,
        [CoachId] int NOT NULL,
        CONSTRAINT [PK_TrainingSessions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TrainingSessions_Coaches_CoachId] FOREIGN KEY ([CoachId]) REFERENCES [Coaches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TrainingSessions_Fields_FieldId] FOREIGN KEY ([FieldId]) REFERENCES [Fields] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE TABLE [Bookings] (
        [Id] int NOT NULL IDENTITY,
        [CreatedAt] datetime2 NOT NULL,
        [DeleteDate] datetime2 NULL,
        [Status] nvarchar(20) NOT NULL,
        [UserId] int NOT NULL,
        CONSTRAINT [PK_Bookings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Bookings_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE TABLE [TrainingBookings] (
        [Id] int NOT NULL IDENTITY,
        [CreatedAt] datetime2 NOT NULL,
        [DeleteDate] datetime2 NULL,
        [Status] nvarchar(20) NOT NULL,
        [UserId] int NOT NULL,
        [TrainingSessionId] int NOT NULL,
        CONSTRAINT [PK_TrainingBookings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TrainingBookings_TrainingSessions_TrainingSessionId] FOREIGN KEY ([TrainingSessionId]) REFERENCES [TrainingSessions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TrainingBookings_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE TABLE [Payments] (
        [Id] int NOT NULL IDENTITY,
        [PaiedAt] datetime2 NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Amount] float NOT NULL,
        [Method] nvarchar(50) NOT NULL,
        [TransactionRef] nvarchar(50) NOT NULL,
        [BookingId] int NOT NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Payments_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [Bookings] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE TABLE [TimeSlots] (
        [Id] int NOT NULL IDENTITY,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [Date] date NOT NULL,
        [price] float NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [BookingId] int NULL,
        [FieldId] int NOT NULL,
        CONSTRAINT [PK_TimeSlots] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TimeSlots_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [Bookings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TimeSlots_Fields_FieldId] FOREIGN KEY ([FieldId]) REFERENCES [Fields] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE TABLE [PaymentTrainings] (
        [Id] int NOT NULL IDENTITY,
        [PaiedAt] datetime2 NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Amount] float NOT NULL,
        [Method] nvarchar(50) NOT NULL,
        [TransactionRef] nvarchar(50) NOT NULL,
        [TrainingBookingId] int NOT NULL,
        CONSTRAINT [PK_PaymentTrainings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentTrainings_TrainingBookings_TrainingBookingId] FOREIGN KEY ([TrainingBookingId]) REFERENCES [TrainingBookings] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_Status_CreatedAt] ON [Bookings] ([Status], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_UserId] ON [Bookings] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Payments_BookingId] ON [Payments] ([BookingId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Payments_TransactionRef] ON [Payments] ([TransactionRef]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PaymentTrainings_TrainingBookingId] ON [PaymentTrainings] ([TrainingBookingId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PaymentTrainings_TransactionRef] ON [PaymentTrainings] ([TransactionRef]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TimeSlots_BookingId] ON [TimeSlots] ([BookingId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TimeSlots_FieldId_Date_StartTime] ON [TimeSlots] ([FieldId], [Date], [StartTime]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TrainingBookings_TrainingSessionId] ON [TrainingBookings] ([TrainingSessionId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TrainingBookings_UserId] ON [TrainingBookings] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TrainingSessions_CoachId] ON [TrainingSessions] ([CoachId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TrainingSessions_FieldId] ON [TrainingSessions] ([FieldId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201065829_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201065829_InitialCreate', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204110443_AddFieldAndCoachPrices'
)
BEGIN
    ALTER TABLE [Fields] ADD [Price] float NOT NULL DEFAULT 0.0E0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204110443_AddFieldAndCoachPrices'
)
BEGIN
    ALTER TABLE [Coaches] ADD [Price] float NOT NULL DEFAULT 0.0E0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204110443_AddFieldAndCoachPrices'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204110443_AddFieldAndCoachPrices', N'8.0.11');
END;
GO

COMMIT;
GO

