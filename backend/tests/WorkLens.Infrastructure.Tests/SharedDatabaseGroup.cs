namespace WorkLens.Infrastructure.Tests;

/// <summary>All database tests share one database, so it is rebuilt once and the classes never run in parallel.</summary>
[CollectionDefinition(Name)]
public sealed class SharedDatabaseGroup : ICollectionFixture<TestDatabase>
{
    public const string Name = "MySql database";
}
