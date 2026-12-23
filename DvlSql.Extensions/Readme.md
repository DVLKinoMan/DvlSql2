# DvlSql.Extensions

DvlSql.Extensions provides helpers for [DvlSql](https://www.nuget.org/packages/DvlSql/):

- Factories for SQL expressions and typed SQL values.
- Data reader mapping helpers.
- Schema and migration expression helpers.

This package does not provide a database implementation. Use a provider such as [DvlSql.SqlServer](https://www.nuget.org/packages/DvlSql.SqlServer/) or [DvlSql.PostgreSql](https://www.nuget.org/packages/DvlSql.PostgreSql/) to execute queries.

## Installation

Requires .NET 8.0 or later. NuGet installs DvlSql as a dependency.

```powershell
dotnet add package DvlSql.Extensions --version 4.3.7
```

## Example

Given an `IDvlSql` instance supplied by a configured provider, use an expression helper to filter a query:

```csharp
using DvlSql;
using static DvlSql.ExpressionHelpers;

async Task<List<string?>> GetNamesAsync(IDvlSql sql)
{
    return await sql.From("Words")
        .Where(ConstantExpCol("Id") == 42)
        .Select("Name")
        .ToListAsync(reader => reader["Name"].ToString());
}
```

See the [repository](https://github.com/DVLKinoMan/DvlSql2) for provider setup and more examples. Report questions or problems in [GitHub Issues](https://github.com/DVLKinoMan/DvlSql2/issues).

## License

See the [license terms](https://github.com/DVLKinoMan/DvlSql2/blob/master/DvlSql.Extensions/license.txt) included with this package.
