using System.Data;
using DvlSql.Expressions;
using Moq;
using NUnit.Framework;

namespace DvlSql.PostgreSql.Tests.SchemaProvider;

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
        var sql = new DvlPostgreSql(connection.Object, new DvlSqlOptions("unused"));

        var tables = await sql.GetAllTablesAsync();

        Assert.That(tables, Is.Empty);
        connection.VerifyAll();
        Assert.That(connection.Invocations, Has.Count.EqualTo(1));
    }
}
