using System.Data;
using System.Data.Common;
using Moq;
using NUnit.Framework;

namespace DvlSql.SqlServer.Tests.Transaction;

public class SchemaTransactions
{
    [Test]
    public void CreateAndAddColumnsRenderIdentityAndGuidDefault()
    {
        var sql = new DvlSqlMs(new Mock<IDvlSqlConnection>().Object, new DvlSqlOptions("unused"));
        var create = sql.CreateTable("Items")
            .WithColumn("Id").AsType(SqlDbType.Int).AsNotNull().AsIdentity()
            .WithColumn("Token").AsType(SqlDbType.UniqueIdentifier).AsNotNull().AsDefault("DF_Items_Token", "NEWID()")
            .ToString();
        var add = sql.AlterTable("Items").WithColumn("Number").AsType(SqlDbType.Int).AsNotNull().AsIdentity().ToString();

        Assert.That(create, Does.Contain("Id INT IDENTITY(1,1) NOT NULL"));
        Assert.That(create, Does.Contain("DEFAULT NEWID()"));
        Assert.That(add, Does.Contain("Number INT IDENTITY(1,1) NOT NULL"));
    }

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
        var sql = new DvlSqlMs(root.Object, new DvlSqlOptions("unused"));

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
}
