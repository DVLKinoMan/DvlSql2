using System.Data;
using DvlSql.Expressions;
using DvlSql.Extensions;
using NUnit.Framework;

namespace DvlSql.SqlServer.Tests.Tables;

public class CodeGeneration
{
    [Test]
    public void CreateTableUsesQualifiedMembersAndSqlTypes()
    {
        var table = new DvlSqlCreateTableExpression("PhoneNumbers", "PhoneNumb");
        table.ColumnExpressions.Add(new DvlSqlCreateColumnExpression("ForWork", "WorkPhone")
        {
            Type = SqlDbType.Bit,
            IsNull = false
        });
        var builder = new DvlSqlMsCodeBuilder("transaction");

        builder.Visit(table);

        var code = builder.ToString();
        Assert.That(code, Does.Contain("CreateTable(nameof(PhoneNumb), \"PhoneNumbers\")"));
        Assert.That(code, Does.Contain("WithColumn(nameof(PhoneNumb.WorkPhone), \"ForWork\")"));
        Assert.That(code, Does.Contain("AsType(SqlDbType.Bit, null, null, null)"));
        Assert.That(code, Does.Contain(".AsNotNull()"));
    }

    [Test]
    public void IdentityColumnIsPreservedInMigrationCode()
    {
        var table = new DvlSqlCreateTableExpression("Items", "Item");
        table.ColumnExpressions.Add(new DvlSqlCreateColumnExpression("Id", "Id")
        {
            Type = SqlDbType.Int,
            IsNull = false,
            IsIdentity = true
        });
        var builder = new DvlSqlMsCodeBuilder();

        builder.Visit(table);

        Assert.That(builder.ToString(), Does.Contain(".AsIdentity()"));
    }

    [Test]
    public void ChangingExistingIdentityRequiresManualMigration()
    {
        var before = new DvlSqlCreateTableExpression("Items", "Item");
        var after = new DvlSqlCreateTableExpression("Items", "Item");
        before.ColumnExpressions.Add(new DvlSqlCreateColumnExpression("Id", "Id") { Type = SqlDbType.Int });
        after.ColumnExpressions.Add(new DvlSqlCreateColumnExpression("Id", "Id") { Type = SqlDbType.Int, IsIdentity = true });

        var error = Assert.Throws<InvalidOperationException>(() => before.GenerateMigrationExpressions(after).ToList());
        Assert.That(error!.Message, Does.Contain("manual migration"));
    }

    [Test]
    public void ColumnWithoutAssociatedTableUsesLiteralName()
    {
        var table = new DvlSqlCreateTableExpression("PhoneNumbers");
        table.ColumnExpressions.Add(new DvlSqlCreateColumnExpression("ForWork", "WorkPhone")
        {
            Type = SqlDbType.Bit
        });
        var builder = new DvlSqlMsCodeBuilder();

        builder.Visit(table);

        Assert.That(builder.ToString(), Does.Contain("WithColumn(\"WorkPhone\", \"ForWork\")"));
        Assert.That(builder.ToString(), Does.Not.Contain("nameof(WorkPhone)"));
    }

    [Test]
    public void ConstraintOnlyAlterationDoesNotEmitNullSqlType()
    {
        var alteration = new DvlSqlAlterTableExpression("PhoneNumbers", "PhoneNumb")
        {
            AlterColumnExpression = new DvlSqlAlterColumnExpression("ForWork", "WorkPhone")
            {
                DefaultExpression = new DvlSqlDefaultExpression("DF_ForWork", "0", "ForWork")
            }
        };
        var builder = new DvlSqlMsCodeBuilder();

        builder.Visit(alteration);

        Assert.That(builder.ToString(), Does.Contain(".AsDefault(\"DF_ForWork\", \"0\")"));
        Assert.That(builder.ToString(), Does.Not.Contain(".AsType(null"));
    }
}
