using System.Data;
using System.Data.Common;
using Moq;
using NUnit.Framework;

namespace DvlSql.PostgreSql.Tests;

public class SchemaTransactions
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task SchemaOperationsUseTransactionConnectionAndReleaseIt(bool commit)
    {
        var root = new Mock<IDvlSqlConnection>();
        var connection = new Mock<IDvlSqlConnection>();
        root.Setup(c => c.GetClone()).Returns(connection.Object);
        connection.Setup(c => c.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .Returns(new ValueTask<DbTransaction>((DbTransaction)null!));
        connection.Setup(c => c.ConnectAsync(It.IsAny<Func<IDvlSqlCommand, Task<int>>>(), It.IsAny<string>(),
                It.IsAny<CommandType>(), It.IsAny<DvlSqlParameter[]?>()))
            .ReturnsAsync(1);
        var sql = new DvlPostgreSql(root.Object, new DvlSqlOptions("unused"));

        var transaction = await sql.BeginTransactionAsync();
        await transaction.CreateTable("MigrationTest").WithColumn("Id").AsType(SqlDbType.Int).ExecuteAsync();
        if (commit)
            await transaction.CommitAsync();
        else
            await transaction.RollbackAsync();

        connection.Verify(c => c.ConnectAsync(It.IsAny<Func<IDvlSqlCommand, Task<int>>>(),
            It.Is<string>(s => s.Contains("MigrationTest")), It.IsAny<CommandType>(),
            It.IsAny<DvlSqlParameter[]?>()), Times.Once);
        connection.Verify(c => c.GetClone(), Times.Never);
        connection.Verify(c => c.CommitAsync(It.IsAny<CancellationToken>()), commit ? Times.Once : Times.Never);
        connection.Verify(c => c.RollbackAsync(It.IsAny<CancellationToken>()), commit ? Times.Never : Times.Once);
        connection.Verify(c => c.DisposeAsync(), Times.Once);
    }

    [Test]
    public void CreateTableEmitsValidColumnListAndForeignKey()
    {
        var connection = new Mock<IDvlSqlConnection>();
        var sql = new DvlPostgreSql(connection.Object, new DvlSqlOptions("unused"));

        var statement = sql.CreateTable("Phones")
            .WithColumn("Label").AsType(SqlDbType.NVarChar).AsNotNull()
            .WithColumn("PersonId").AsType(SqlDbType.Int).AsForeignKey("FK_Phone_Person", "Persons", "Id")
            .ToString();

        Assert.That(statement, Does.Contain("Label TEXT NOT NULL,"));
        Assert.That(statement, Does.Contain("PersonId INTEGER NULL CONSTRAINT FK_Phone_Person REFERENCES Persons(Id)"));
        Assert.That(statement, Does.Not.Contain($",{Environment.NewLine});"));
    }

    [TestCase(true, "DROP")]
    [TestCase(false, "SET")]
    public void AlterStringColumnUsesPostgreSqlTypeAndNullabilitySyntax(bool nullable, string nullabilityAction)
    {
        var connection = new Mock<IDvlSqlConnection>();
        var sql = new DvlPostgreSql(connection.Object, new DvlSqlOptions("unused"));
        var column = sql.AlterTable("Phones").AlterColumn("Label").AsType(SqlDbType.NVarChar, 20);
        var statement = (nullable ? column.AsNull() : column.AsNotNull()).ToString();

        Assert.That(statement, Does.Contain("ALTER TABLE Phones ALTER COLUMN Label TYPE VARCHAR(20);"));
        Assert.That(statement, Does.Contain($"ALTER TABLE Phones ALTER COLUMN Label {nullabilityAction} NOT NULL;"));
    }

    [Test]
    public async Task DropColumnExecutesWithoutAnAlterColumnExpression()
    {
        var connection = new Mock<IDvlSqlConnection>();
        connection.Setup(c => c.ConnectAsync(It.IsAny<Func<IDvlSqlCommand, Task<int>>>(), It.IsAny<string>(),
                It.IsAny<CommandType>(), It.IsAny<DvlSqlParameter[]?>()))
            .ReturnsAsync(1);
        var sql = new DvlPostgreSql(connection.Object, new DvlSqlOptions("unused"));

        await sql.AlterTable("Phones").DropColumn("Rank").ExecuteAsync();

        connection.Verify(c => c.ConnectAsync(It.IsAny<Func<IDvlSqlCommand, Task<int>>>(),
            It.Is<string>(text => text.Contains("ALTER TABLE Phones DROP COLUMN Rank")),
            It.IsAny<CommandType>(), It.IsAny<DvlSqlParameter[]?>()), Times.Once);
    }
}
