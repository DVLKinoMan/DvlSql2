using System.Data;
using DvlSql.Expressions;
using NUnit.Framework;

namespace DvlSql.PostgreSql.Tests.SchemaProvider;

public class CodeGeneration
{
    [Test]
    public void CreateTableUsesMappedNamesAndQualifiedTypes()
    {
        var table = new DvlSqlCreateTableExpression("PhoneNumbers", "PhoneNumb");
        table.ColumnExpressions.Add(new DvlSqlCreateColumnExpression("ForWork", "WorkPhone")
        {
            Type = SqlDbType.Bit,
            IsNull = false,
            ForeignKeyExpression = new DvlSqlForeignKeyExpression("FK_Phone", "ForWork", "Other", "Id")
        });
        var builder = new DvlSqlPostgreCodeBuilder("transaction");

        builder.Visit(table);

        var code = builder.ToString();
        Assert.That(code, Does.Contain("CreateTable(nameof(PhoneNumb), \"PhoneNumbers\")"));
        Assert.That(code, Does.Contain("WithColumn(nameof(PhoneNumb.WorkPhone), \"ForWork\")"));
        Assert.That(code, Does.Contain("AsType(SqlDbType.Bit, null, null, null)"));
        Assert.That(code, Does.Contain(".AsForeignKey(\"FK_Phone\", \"Other\", \"Id\")"));
    }

    [Test]
    public void ColumnWithoutAssociatedTableUsesLiteralName()
    {
        var table = new DvlSqlCreateTableExpression("PhoneNumbers");
        table.ColumnExpressions.Add(new DvlSqlCreateColumnExpression("ForWork", "WorkPhone")
        {
            Type = SqlDbType.Bit
        });
        var builder = new DvlSqlPostgreCodeBuilder();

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
        var builder = new DvlSqlPostgreCodeBuilder();

        builder.Visit(alteration);

        Assert.That(builder.ToString(), Does.Contain("AlterColumn(nameof(PhoneNumb.WorkPhone), \"ForWork\")"));
        Assert.That(builder.ToString(), Does.Contain(".AsDefault(\"DF_ForWork\", \"0\")"));
        Assert.That(builder.ToString(), Does.Not.Contain(".AsType(null"));
    }

    [Test]
    public void AlterationWithTypeRetainsTypeAndSize()
    {
        var alteration = new DvlSqlAlterTableExpression("PhoneNumbers")
        {
            AlterColumnExpression = new DvlSqlAlterColumnExpression("ForWork", "WorkPhone")
            {
                Type = SqlDbType.NVarChar,
                Size = 30
            }
        };
        var builder = new DvlSqlPostgreCodeBuilder();

        builder.Visit(alteration);

        Assert.That(builder.ToString(), Does.Contain("AlterColumn(\"WorkPhone\", \"ForWork\")"));
        Assert.That(builder.ToString(), Does.Contain(".AsType(SqlDbType.NVarChar, 30, null, null)"));
    }
}
