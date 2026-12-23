using System.Data;
using DvlSql.Expressions;
using Moq;
using NUnit.Framework;

namespace DvlSql.SqlServer.Tests.SchemaProvider;

public class EmptyDatabase
{
    [Test]
    public async Task GetAllTablesReturnsEmptyWithoutQueryingConstraintMetadata()
    {
        var connection = new Mock<IDvlSqlConnection>(MockBehavior.Strict);
        connection.Setup(c => c.ConnectAsync(
                It.IsAny<Func<IDvlSqlCommand, Task<List<(string SchemaName, string TableName, DvlSqlCreateColumnExpression Column)>>>>(),
                It.Is<string>(sql => sql.Contains("information_schema.tables")),
                CommandType.Text, It.IsAny<DvlSqlParameter[]?>()))
            .ReturnsAsync(new List<(string SchemaName, string TableName, DvlSqlCreateColumnExpression Column)>());
        var sql = new DvlSqlMs(connection.Object, new DvlSqlOptions("unused"));

        var tables = await sql.GetAllTablesAsync();

        Assert.That(tables, Is.Empty);
        connection.VerifyAll();
        Assert.That(connection.Invocations, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task GetAllTablesStillLoadsMetadataWhenTablesExist()
    {
        var connection = new Mock<IDvlSqlConnection>(MockBehavior.Strict);
        var column = new DvlSqlCreateColumnExpression("Id") { Type = SqlDbType.Int };
        connection.Setup(c => c.ConnectAsync(
                It.IsAny<Func<IDvlSqlCommand, Task<List<(string SchemaName, string TableName, DvlSqlCreateColumnExpression Column)>>>>(),
                It.Is<string>(sql => sql.Contains("information_schema.tables")),
                CommandType.Text, It.IsAny<DvlSqlParameter[]?>()))
            .ReturnsAsync(new List<(string, string, DvlSqlCreateColumnExpression)> { ("dbo", "People", column) });
        connection.Setup(c => c.ConnectAsync(
                It.IsAny<Func<IDvlSqlCommand, Task<List<(string TableName, string SchemaName, string ColumnName, string? IndexName, bool IsUnique, bool IsPrimaryKey, bool IsUniqueConstraint, string? FkName, string? RefTable, string? RefColumn)>>>>(),
                It.Is<string>(sql => sql.Contains("sys.index_columns") && sql.Contains(" IN ( ")),
                CommandType.Text, It.Is<DvlSqlParameter[]?>(parameters => parameters != null &&
                    parameters.OfType<DvlSqlParameter<string>>().Any(p => p.Value == "People") &&
                    parameters.OfType<DvlSqlParameter<string>>().Any(p => p.Value == "dbo"))))
            .ReturnsAsync(new List<(string, string, string, string?, bool, bool, bool, string?, string?, string?)>
            {
                ("People", "dbo", "Id", "PK_People", true, true, false, null, null, null)
            });
        var sql = new DvlSqlMs(connection.Object, new DvlSqlOptions("unused"));

        var tables = await sql.GetAllTablesAsync();

        Assert.That(tables, Has.Count.EqualTo(1));
        Assert.That(tables[0].Name, Is.EqualTo("People"));
        Assert.That(tables[0].ColumnExpressions[0].PrimaryKeyExpression?.Name, Is.EqualTo("PK_People"));
        connection.VerifyAll();
        Assert.That(connection.Invocations, Has.Count.EqualTo(2));
    }
}
