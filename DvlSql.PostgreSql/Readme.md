# DvlSql.PostgreSql

DvlSql.PostgreSql is the PostgreSQL provider for [DvlSql](https://www.nuget.org/packages/DvlSql/). It uses Npgsql and provides a fluent, LINQ-like API for SQL queries and commands, including selects, inserts, updates, deletes, and schema operations.

## Installation

Requires .NET 8.0 or later and access to PostgreSQL. NuGet installs DvlSql and DvlSql.Extensions as dependencies.

```powershell
dotnet add package DvlSql.PostgreSql --version 0.5.2
```

## Example

Set the `POSTGRES_CONNECTION_STRING` environment variable to a connection string for your database, then query a table:

```csharp
using DvlSql;
using DvlSql.PostgreSql;
using static DvlSql.ExpressionHelpers;

var connectionString = Environment.GetEnvironmentVariable("POSTGRES_CONNECTION_STRING")
    ?? throw new InvalidOperationException("Set POSTGRES_CONNECTION_STRING first.");
var sql = new DvlPostgreSql(new DvlSqlOptions(connectionString));

var names = await sql.From("public.words")
    .Where(ConstantExpCol("id") == 42)
    .Select("name")
    .ToListAsync(reader => reader["name"].ToString());
```

See the [repository](https://github.com/DVLKinoMan/DvlSql2) for more examples. Report questions or problems in [GitHub Issues](https://github.com/DVLKinoMan/DvlSql2/issues).

## License

See the [license terms](https://github.com/DVLKinoMan/DvlSql2/blob/master/DvlSql.PostgreSql/license.txt) included with this package.
