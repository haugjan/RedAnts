using NPoco;

namespace RedAnts.Show.Infrastructure;

public static class ShowSchema
{
    public const string SchemaName = "show";

    public const string Ddl = """
        IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'show')
            EXEC('CREATE SCHEMA [show]');
        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'SchemaInfo' AND schema_id = SCHEMA_ID('show'))
        BEGIN
            CREATE TABLE [show].[SchemaInfo](
                [Version] int NOT NULL,
                [CreatedAt] datetime2(0) NOT NULL,
                CONSTRAINT [PK_show_SchemaInfo] PRIMARY KEY CLUSTERED ([Version] ASC)
            );
            INSERT INTO [show].[SchemaInfo] ([Version], [CreatedAt]) VALUES (1, SYSUTCDATETIME());
        END
        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Profiles' AND schema_id = SCHEMA_ID('show'))
        BEGIN
            CREATE TABLE [show].[Profiles](
                [Id] nvarchar(60) NOT NULL,
                [SortOrder] int NOT NULL,
                [Json] nvarchar(max) NOT NULL,
                [UpdatedAt] datetime2(0) NOT NULL,
                CONSTRAINT [PK_show_Profiles] PRIMARY KEY CLUSTERED ([Id] ASC)
            );
        END
        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Settings' AND schema_id = SCHEMA_ID('show'))
        BEGIN
            CREATE TABLE [show].[Settings](
                [Key] nvarchar(100) NOT NULL,
                [Value] nvarchar(max) NULL,
                [UpdatedAt] datetime2(0) NOT NULL,
                [Version] int NOT NULL CONSTRAINT [DF_show_Settings_Version] DEFAULT 0,
                CONSTRAINT [PK_show_Settings] PRIMARY KEY CLUSTERED ([Key] ASC)
            );
        END
        IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('[show].[Settings]') AND name = 'Version')
            EXEC('ALTER TABLE [show].[Settings] ADD [Version] int NOT NULL CONSTRAINT [DF_show_Settings_Version] DEFAULT 0');
        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Halls' AND schema_id = SCHEMA_ID('show'))
        BEGIN
            CREATE TABLE [show].[Halls](
                [Id] nvarchar(40) NOT NULL,
                [Json] nvarchar(max) NOT NULL,
                [UpdatedAt] datetime2(0) NOT NULL,
                CONSTRAINT [PK_show_Halls] PRIMARY KEY CLUSTERED ([Id] ASC)
            );
        END
        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'Games' AND schema_id = SCHEMA_ID('show'))
        BEGIN
            CREATE TABLE [show].[Games](
                [Id] nvarchar(60) NOT NULL,
                [Json] nvarchar(max) NOT NULL,
                [UpdatedAt] datetime2(0) NOT NULL,
                CONSTRAINT [PK_show_Games] PRIMARY KEY CLUSTERED ([Id] ASC)
            );
        END
        IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AgentReports' AND schema_id = SCHEMA_ID('show'))
        BEGIN
            CREATE TABLE [show].[AgentReports](
                [HallId] nvarchar(40) NOT NULL,
                [Kind] nvarchar(40) NOT NULL,
                [Json] nvarchar(max) NOT NULL,
                [At] datetimeoffset(0) NOT NULL,
                CONSTRAINT [PK_show_AgentReports] PRIMARY KEY CLUSTERED ([HallId] ASC, [Kind] ASC)
            );
        END
        """;

    public static Task EnsureAsync(ShowDatabase database) => database.RunAsync(db => db.ExecuteAsync(Ddl));
}
