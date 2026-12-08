CREATE TABLE [AircraftModels] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(80) NOT NULL,
    CONSTRAINT [PK_AircraftModels] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Airports] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(3) NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [City] nvarchar(80) NOT NULL,
    [Country] nvarchar(80) NOT NULL,
    [TimeZoneId] nvarchar(80) NOT NULL,
    CONSTRAINT [PK_Airports] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Employees] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(120) NOT NULL,
    [Position] nvarchar(80) NOT NULL,
    [Qualification] nvarchar(120) NOT NULL,
    [MedicalValidThrough] date NOT NULL,
    [FlightHours] int NOT NULL,
    CONSTRAINT [PK_Employees] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Aircraft] (
    [Id] int NOT NULL IDENTITY,
    [Registration] nvarchar(20) NOT NULL,
    [ModelId] int NOT NULL,
    [RangeKm] int NOT NULL,
    [BusinessSeats] int NOT NULL,
    [EconomySeats] int NOT NULL,
    [Status] int NOT NULL,
    [LastMaintenance] date NOT NULL,
    CONSTRAINT [PK_Aircraft] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Aircraft_AircraftModels_ModelId] FOREIGN KEY ([ModelId]) REFERENCES [AircraftModels] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Routes] (
    [Id] int NOT NULL IDENTITY,
    [Number] nvarchar(16) NOT NULL,
    [OriginId] int NOT NULL,
    [DestinationId] int NOT NULL,
    [Departure] time NOT NULL,
    [Arrival] time NOT NULL,
    [ArrivalDayOffset] int NOT NULL,
    [BasePrice] int NOT NULL,
    CONSTRAINT [PK_Routes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Routes_Airports_DestinationId] FOREIGN KEY ([DestinationId]) REFERENCES [Airports] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Routes_Airports_OriginId] FOREIGN KEY ([OriginId]) REFERENCES [Airports] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [ModelApprovals] (
    [Id] int NOT NULL IDENTITY,
    [EmployeeId] int NOT NULL,
    [ModelId] int NOT NULL,
    CONSTRAINT [PK_ModelApprovals] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ModelApprovals_AircraftModels_ModelId] FOREIGN KEY ([ModelId]) REFERENCES [AircraftModels] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ModelApprovals_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [Flights] (
    [Id] int NOT NULL IDENTITY,
    [RouteId] int NOT NULL,
    [Date] date NOT NULL,
    [AircraftId] int NOT NULL,
    [Status] int NOT NULL,
    [DepartureUtc] datetime2 NOT NULL,
    [ArrivalUtc] datetime2 NOT NULL,
    [ActualDepartureUtc] datetime2 NULL,
    [ActualArrivalUtc] datetime2 NULL,
    CONSTRAINT [PK_Flights] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Flights_Aircraft_AircraftId] FOREIGN KEY ([AircraftId]) REFERENCES [Aircraft] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Flights_Routes_RouteId] FOREIGN KEY ([RouteId]) REFERENCES [Routes] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [CrewAssignments] (
    [FlightId] int NOT NULL,
    [EmployeeId] int NOT NULL,
    CONSTRAINT [PK_CrewAssignments] PRIMARY KEY ([FlightId], [EmployeeId]),
    CONSTRAINT [FK_CrewAssignments_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CrewAssignments_Flights_FlightId] FOREIGN KEY ([FlightId]) REFERENCES [Flights] ([Id]) ON DELETE CASCADE
);
GO


CREATE TABLE [Tickets] (
    [Id] int NOT NULL IDENTITY,
    [Number] nvarchar(24) NOT NULL,
    [FlightId] int NOT NULL,
    [Passenger] nvarchar(120) NOT NULL,
    [Passport] nvarchar(24) NOT NULL,
    [CabinClass] int NOT NULL,
    [Seat] nvarchar(8) NOT NULL,
    [Price] int NOT NULL,
    [Status] nvarchar(12) NOT NULL,
    [Baggage] bit NOT NULL,
    [Meal] bit NOT NULL,
    CONSTRAINT [PK_Tickets] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Tickets_Flights_FlightId] FOREIGN KEY ([FlightId]) REFERENCES [Flights] ([Id]) ON DELETE NO ACTION
);
GO


CREATE INDEX [IX_Aircraft_ModelId] ON [Aircraft] ([ModelId]);
GO


CREATE UNIQUE INDEX [IX_Aircraft_Registration] ON [Aircraft] ([Registration]);
GO


CREATE UNIQUE INDEX [IX_AircraftModels_Name] ON [AircraftModels] ([Name]);
GO


CREATE UNIQUE INDEX [IX_Airports_Code] ON [Airports] ([Code]);
GO


CREATE INDEX [IX_CrewAssignments_EmployeeId] ON [CrewAssignments] ([EmployeeId]);
GO


CREATE INDEX [IX_Flights_AircraftId_DepartureUtc] ON [Flights] ([AircraftId], [DepartureUtc]);
GO


CREATE INDEX [IX_Flights_ArrivalUtc] ON [Flights] ([ArrivalUtc]);
GO


CREATE INDEX [IX_Flights_DepartureUtc] ON [Flights] ([DepartureUtc]);
GO


CREATE UNIQUE INDEX [IX_Flights_RouteId_Date] ON [Flights] ([RouteId], [Date]);
GO


CREATE UNIQUE INDEX [IX_ModelApprovals_EmployeeId_ModelId] ON [ModelApprovals] ([EmployeeId], [ModelId]);
GO


CREATE INDEX [IX_ModelApprovals_ModelId] ON [ModelApprovals] ([ModelId]);
GO


CREATE INDEX [IX_Routes_DestinationId] ON [Routes] ([DestinationId]);
GO


CREATE UNIQUE INDEX [IX_Routes_Number] ON [Routes] ([Number]);
GO


CREATE INDEX [IX_Routes_OriginId] ON [Routes] ([OriginId]);
GO


CREATE UNIQUE INDEX [IX_Tickets_FlightId_Seat] ON [Tickets] ([FlightId], [Seat]) WHERE [Status] <> 'Cancelled';
GO


CREATE UNIQUE INDEX [IX_Tickets_Number] ON [Tickets] ([Number]);
GO
