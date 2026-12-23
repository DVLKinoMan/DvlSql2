# DvlSql

DvlSql provides the core interfaces and SQL expressions for a fluent, LINQ-like SQL API. It defines operations for queries, inserts, updates, deletes, stored procedures, transactions, and schema building.

This package contains abstractions, not a database implementation. To execute queries, use a provider such as [DvlSql.SqlServer](https://www.nuget.org/packages/DvlSql.SqlServer/) or [DvlSql.PostgreSql](https://www.nuget.org/packages/DvlSql.PostgreSql/).

## Installation

Requires .NET 8.0 or later.

```powershell
dotnet add package DvlSql --version 4.3.7
```

DvlSql also depends on the external `SystemNET.Exts` NuGet package.

## Example

Given an `IDvlSql` instance supplied by a configured provider, query a table using the core interfaces and expressions:

```csharp
using DvlSql;
using DvlSql.Expressions;

async Task<List<string?>> GetNamesAsync(IDvlSql sql)
{
    return await sql.From("Words")
        .Where(new DvlSqlConstantColumnExpression("Id") == 42)
        .Select("Name")
        .ToListAsync(reader => reader["Name"].ToString());
}
```

See the [repository](https://github.com/DVLKinoMan/DvlSql2) for provider setup and more examples. Report questions or problems in [GitHub Issues](https://github.com/DVLKinoMan/DvlSql2/issues).

## License

See the [license terms](https://github.com/DVLKinoMan/DvlSql2/blob/master/DvlSql/license.txt) included with this package.
