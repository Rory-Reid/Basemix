using System.Data;
using Basemix.Db;
using Basemix.Lib;
using Basemix.Lib.Owners.Persistence;
using Basemix.Lib.Rats.Persistence;
using Basemix.Lib.Settings.Persistence;
using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;

namespace Basemix.Tests.sdk;

[Collection("sqlite-integration")]
public class SqliteIntegration
{
    private readonly SqliteFixture fixture;
    public SqliteIntegration(SqliteFixture fixture) => this.fixture = fixture;
}

[CollectionDefinition("sqlite-integration")]
public class SqliteCollection : ICollectionFixture<SqliteFixture>
{
}

public interface ISqliteFixture
{
    public SqliteRatsRepository RatsRepository { get; }
    public SqliteOwnersRepository OwnersRepository { get; }
}

public class SqliteFixture : ISqliteFixture, IAsyncLifetime
{
    public string Database => "test-db.sqlite";
    public string MediaDatabase => "test-media-db.sqlite";

    public IDbConnection GetConnection() => new SqliteConnection($"Data Source={this.Database};Pooling=false");
    public IDbConnection GetMediaConnection() => new SqliteConnection($"Data Source={this.MediaDatabase};Pooling=false");

    public SqliteFixture()
    {
        if (File.Exists(this.Database))
        {
            File.Delete(this.Database);
        }

        if (File.Exists(this.MediaDatabase))
        {
            File.Delete(this.MediaDatabase);
        }

        this.ProvisionDatabase();
        DapperSetup.Configure();

        this.RatsRepository = new SqliteRatsRepository(this.GetConnection);
        this.OwnersRepository = new SqliteOwnersRepository(this.GetConnection);
    }

    public SqliteRatsRepository RatsRepository { get; }
    public SqliteOwnersRepository OwnersRepository { get; }
    
    public List<DeathReason> DeathReasons { get; private set; } = new();
    
    private void ProvisionDatabase()
    {
        var db = new Migrator(this.Database, this.Database, NullLogger<Migrator>.Instance);
        db.Start();
        
        var mediaDb = new MediaMigrator(this.MediaDatabase, NullLogger<MediaMigrator>.Instance);
        mediaDb.Start();
    }

    public async Task InitializeAsync()
    {
        using var db = this.GetConnection();
        this.DeathReasons = (await db.QueryAsync<DeathReason>(
            "SELECT id, code, reason, is_builtin, hidden FROM death_reason")).ToList();
    }

    public Task DisposeAsync() => Task.CompletedTask;
}
