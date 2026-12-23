# DvlSql.SqlServer

DvlSql.SqlServer is the SQL Server provider for [DvlSql](https://www.nuget.org/packages/DvlSql/). It uses Microsoft.Data.SqlClient and provides a fluent, LINQ-like API for SQL queries and commands, including selects, inserts, updates, deletes, stored procedures, and schema operations.

## Installation

Requires .NET 8.0 or later and access to SQL Server. NuGet installs DvlSql and DvlSql.Extensions as dependencies.

```powershell
dotnet add package DvlSql.SqlServer --version 4.3.6
```

## Example

Set the `SQLSERVER_CONNECTION_STRING` environment variable to a connection string for your database, then query a table:

```csharp
using DvlSql;
using DvlSql.SqlServer;
using static DvlSql.ExpressionHelpers;

var connectionString = Environment.GetEnvironmentVariable("SQLSERVER_CONNECTION_STRING")
    ?? throw new InvalidOperationException("Set SQLSERVER_CONNECTION_STRING first.");
var sql = new DvlSqlMs(new DvlSqlOptions(connectionString));

var names = await sql.From("dbo.Words")
    .Where(ConstantExpCol("Id") == 42)
    .Select("Name")
    .ToListAsync(reader => reader["Name"].ToString());
```

See the [repository](https://github.com/DVLKinoMan/DvlSql2) for more examples. Report questions or problems in [GitHub Issues](https://github.com/DVLKinoMan/DvlSql2/issues).

## License

See the [license terms](https://github.com/DVLKinoMan/DvlSql2/blob/master/DvlSql.SqlServer/license.txt) included with this package.
