CREATE TABLE [dbo].[Rating] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ReaderId] INT NOT NULL,
    [BookID] INT NOT NULL,
    [Stars] INT NOT NULL,
    [CreatedAt] DATETIME2 NOT NULL
);