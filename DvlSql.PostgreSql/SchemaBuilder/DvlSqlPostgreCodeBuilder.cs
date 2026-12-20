using System.Text;
using DvlSql.Expressions;

namespace DvlSql.PostgreSql;

public class DvlSqlPostgreCodeBuilder : ICodeBuilder
{
    private StringBuilder _builder = new();
    private readonly string _dvlSqlVariableName;

    public DvlSqlPostgreCodeBuilder(string? variableName = null)
    {
        _dvlSqlVariableName = variableName ?? "_sql";
    }

    public void Visit(DvlSqlAlterTableExpression expression)
    {
        if(expression.DropColumnExpression is { } dropColumnExpression)
            Visit(AlterTableFunc, dropColumnExpression, expression.AssociatedName);
        if(expression.DropIndexExpression is { } dropIndexExpression)
            Visit(AlterTableFunc, dropIndexExpression);
        if(expression.DropConstraintExpression is { } dropConstraintExpression)
            Visit(AlterTableFunc, dropConstraintExpression);
        if(expression.RenameColumnExpression is { } renameColumnExpression)
            Visit(AlterTableFunc, renameColumnExpression, expression.AssociatedName);
        if(expression.AddColumnExpression is { } addColumnExpression)
            Visit(addColumnExpression, true, AlterTableFunc, expression.AssociatedName);
        if(expression.AlterColumnExpression is { } alterColumnExpression)
            Visit(AlterTableFunc, alterColumnExpression, expression.AssociatedName);

        string AlterTableFunc() =>
            $$"""
              await {{_dvlSqlVariableName}}
                    .AlterTable({{GetNameof(expression.AssociatedName, expression.Name)}}, "{{expression.Name}}")
              """;
    }

    private void Visit(Func<string> alterTableFunc, DvlSqlDropColumnExpression expression, string? tableAssociatedName)
    {
        _builder.Append(alterTableFunc());
        _builder.Append($$"""
                          .DropColumn({{GetColumnNameof(tableAssociatedName, expression.AssociatedName, expression.Name)}}, "{{expression.Name}}")
                          .ExecuteAsync();
                          """);
    }

    private void Visit(Func<string> alterTableFunc, DvlSqlDropIndexExpression expression)
    {
        _builder.Append(alterTableFunc());
        _builder.Append($$"""
                          .DropIndex({{GetNameof(expression.AssociatedName, expression.Name)}}, "{{expression.Name}}")
                          .ExecuteAsync();
                          """);
    }

    private void Visit(Func<string> alterTableFunc, DvlSqlDropConstraintExpression expression)
    {
        _builder.Append(alterTableFunc());
        _builder.Append($$"""
                          .DropConstraint({{GetNameof(expression.AssociatedName, expression.Name)}}, "{{expression.Name}}")
                          .ExecuteAsync();
                          """);
    }

    private void Visit(Func<string> alterTableFunc, DvlSqlRenameColumnExpression expression, string? tableAssociatedName)
    {
        _builder.Append(alterTableFunc());
        _builder.Append($$"""
                          .RenameColumn({{GetColumnNameof(tableAssociatedName, expression.AssociatedName, expression.OldColumnName)}}, "{{expression.OldColumnName}}", "{{expression.NewColumnName}}")
                          .ExecuteAsync();
                          """);
    }

    private void Visit(Func<string> alterTableFunc, DvlSqlAlterColumnExpression expression, string? tableAssociatedName)
    {
        _builder.Append(alterTableFunc());
        _builder.Append($$"""
                          .AlterColumn({{GetColumnNameof(tableAssociatedName, expression.AssociatedName, expression.Name)}}, "{{expression.Name}}")
                            .AsType({{expression.Type}}, {{expression.Size}}, {{expression.Precision}}, {{expression.Scale}})
                            .{{(expression.IsNull ? "AsNull" : "AsNotNull")}}()
                          """);
        
        if (expression.IndexExpression is { } indexExpression)
            Visit(indexExpression);
        if (expression.PrimaryKeyExpression is { } primaryKeyExpression)
            Visit(primaryKeyExpression);
        if (expression.UniqueExpression is { } uniqueExpression)
            Visit(uniqueExpression);
        if (expression.ForeignKeyExpression is { } foreignKeyExpression)
            Visit(foreignKeyExpression);
        if (expression.DefaultExpression is { } defaultExpression)
            Visit(defaultExpression);
        
        _builder.Append($$"""
                          .ExecuteAsync();
                          """);
    }

    private void Visit(DvlSqlCreateColumnExpression expression, bool withExecute, Func<string>? alterTableFunc = null, string? tableAssociatedName = null)
    {
        if(alterTableFunc is not null)
            _builder.Append(alterTableFunc());
        
        _builder.Append($$"""
                          .WithColumn({{GetColumnNameof(tableAssociatedName, expression.AssociatedName, expression.Name)}}, "{{expression.Name}}")
                            .AsType({{expression.Type}}, {{expression.Size}}, {{expression.Precision}}, {{expression.Scale}})
                            .{{(expression.IsNull ? "AsNull" : "AsNotNull")}}()
                          """);
        
        if (expression.IndexExpression is { } indexExpression)
            Visit(indexExpression);
        if (expression.PrimaryKeyExpression is { } primaryKeyExpression)
            Visit(primaryKeyExpression);
        if (expression.UniqueExpression is { } uniqueExpression)
            Visit(uniqueExpression);
        if (expression.ForeignKeyExpression is { } foreignKeyExpression)
            Visit(foreignKeyExpression);
        if (expression.DefaultExpression is { } defaultExpression)
            Visit(defaultExpression);
        
        if(withExecute)
            _builder.Append($$"""
                              .ExecuteAsync();
                              """);
    }

    public void Visit(DvlSqlDropTableExpression expression)
    {
        _builder.Append($$"""
                          await {{_dvlSqlVariableName}}
                                .DropTable({{GetNameof(expression.AssociatedName, expression.Name)}}, "{{expression.Name}}")
                                .ExecuteAsync();
                          """);
    }

    public void Visit(DvlSqlRenameTableExpression expression)
    {
        _builder.Append($$"""
                          await {{_dvlSqlVariableName}}
                                .RenameTable({{GetNameof(expression.AssociatedName, expression.OldTableName)}}, "{{expression.OldTableName}}", "{{expression.NewTableName}}")
                                .ExecuteAsync();
                          """);
    }

    public void Visit(DvlSqlCreateTableExpression expression)
    {
        _builder.Append($$"""
                          await {{_dvlSqlVariableName}}
                                .CreateTable({{GetNameof(expression.AssociatedName, expression.Name)}}, "{{expression.Name}}")
                          """);
        
        foreach(var columnExpression in expression.ColumnExpressions)
            Visit(columnExpression, false);
        
        _builder.Append($$"""
                          .ExecuteAsync();
                          """);
    }

    private void Visit(DvlSqlDefaultExpression expression)
    {
        _builder.Append($$"""
                          .AsDefault("{{expression.Name}}", "{{expression.Value}}")
                          """);
    }

    private void Visit(DvlSqlForeignKeyExpression expression)
    {
        _builder.Append($$"""
                          .AsForeignKey("{{expression.Name}}", "{{expression.ReferenceTableName}}", "{{expression.ReferenceColumnName}}")
                          """);
    }

    private void Visit(DvlSqlIndexExpression expression)
    {
        _builder.Append($$"""
                          .HasIndex("{{expression.Name}}")
                          """);
    }

    private void Visit(DvlSqlPrimaryKeyExpression expression)
    {
        _builder.Append($$"""
                          .AsPrimaryKey("{{expression.Name}}")
                          """);
    }

    private void Visit(DvlSqlUniqueExpression expression)
    {
        _builder.Append($$"""
                          .AsUnique("{{expression.Name}}")
                          """);
    }

    public override string ToString()
    {
        return _builder.ToString();
    }

    private static string GetNameof(string? associatedName, string fallbackName)
        => $"nameof({associatedName ?? fallbackName})";

    private static string GetColumnNameof(string? tableAssociatedName, string? columnAssociatedName, string fallbackName)
        => tableAssociatedName is not null && columnAssociatedName is not null
            ? $"nameof({tableAssociatedName}.{columnAssociatedName})"
            : GetNameof(columnAssociatedName, fallbackName);
}