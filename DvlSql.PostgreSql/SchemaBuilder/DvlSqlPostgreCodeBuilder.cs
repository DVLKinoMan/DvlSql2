using System.Text;
using DvlSql.Expressions;

namespace DvlSql.PostgreSql;

public class DvlSqlPostgreCodeBuilder : ICodeBuilder
{
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
        "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
        "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
        "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
        "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
        "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
        "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true",
        "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual",
        "void", "volatile", "while"
    };

    private readonly StringBuilder _builder = new();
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
                    .AlterTable({{GetNameof(expression.AssociatedName, expression.Name)}}, {{ToStringLiteral(expression.Name)}})
              """;
    }

    private void Visit(Func<string> alterTableFunc, DvlSqlDropColumnExpression expression, string? tableAssociatedName)
    {
        _builder.Append(alterTableFunc());
        _builder.Append($$"""
                          .DropColumn({{GetColumnNameof(tableAssociatedName, expression.AssociatedName, expression.Name)}}, {{ToStringLiteral(expression.Name)}})
                          .ExecuteAsync();
                          """);
        _builder.AppendLine();
    }

    private void Visit(Func<string> alterTableFunc, DvlSqlDropIndexExpression expression)
    {
        _builder.Append(alterTableFunc());
        _builder.Append($$"""
                          .DropIndex({{GetNameof(expression.AssociatedName, expression.Name)}}, {{ToStringLiteral(expression.Name)}})
                          .ExecuteAsync();
                          """);
        _builder.AppendLine();
    }

    private void Visit(Func<string> alterTableFunc, DvlSqlDropConstraintExpression expression)
    {
        _builder.Append(alterTableFunc());
        _builder.Append($$"""
                          .DropConstraint({{GetNameof(expression.AssociatedName, expression.Name)}}, {{ToStringLiteral(expression.Name)}})
                          .ExecuteAsync();
                          """);
        _builder.AppendLine();
    }

    private void Visit(Func<string> alterTableFunc, DvlSqlRenameColumnExpression expression, string? tableAssociatedName)
    {
        _builder.Append(alterTableFunc());
        _builder.Append($$"""
                          .RenameColumn({{GetColumnNameof(tableAssociatedName, expression.AssociatedName, expression.OldColumnName)}}, {{ToStringLiteral(expression.OldColumnName)}}, {{ToStringLiteral(expression.NewColumnName)}})
                          .ExecuteAsync();
                          """);
        _builder.AppendLine();
    }

    private void Visit(Func<string> alterTableFunc, DvlSqlAlterColumnExpression expression, string? tableAssociatedName)
    {
        _builder.Append(alterTableFunc());
        _builder.Append($$"""
                          .AlterColumn({{GetColumnNameof(tableAssociatedName, expression.AssociatedName, expression.Name)}}, {{ToStringLiteral(expression.Name)}})
                          """);
        if (expression.Type is not null)
            _builder.Append($$"""
                                .AsType({{FormatType(expression.Type)}}, {{FormatNullable(expression.Size)}}, {{FormatNullable(expression.Precision)}}, {{FormatNullable(expression.Scale)}})
                              """);
        _builder.Append($$"""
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
        _builder.AppendLine();
    }

    private void Visit(DvlSqlCreateColumnExpression expression, bool withExecute, Func<string>? alterTableFunc = null, string? tableAssociatedName = null)
    {
        if(alterTableFunc is not null)
            _builder.Append(alterTableFunc());
        
        _builder.Append($$"""
                          .WithColumn({{GetColumnNameof(tableAssociatedName, expression.AssociatedName, expression.Name)}}, {{ToStringLiteral(expression.Name)}})
                            .AsType({{FormatType(expression.Type)}}, {{FormatNullable(expression.Size)}}, {{FormatNullable(expression.Precision)}}, {{FormatNullable(expression.Scale)}})
                            .{{(expression.IsNull ? "AsNull" : "AsNotNull")}}()
                          """);
        if (expression.IsIdentity)
            _builder.Append(".AsIdentity()");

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
        if(withExecute)
            _builder.AppendLine();
    }

    public void Visit(DvlSqlDropTableExpression expression)
    {
        _builder.Append($$"""
                          await {{_dvlSqlVariableName}}
                                .DropTable({{GetNameof(expression.AssociatedName, expression.Name)}}, {{ToStringLiteral(expression.Name)}})
                                .ExecuteAsync();
                          """);
        _builder.AppendLine();
    }

    public void Visit(DvlSqlRenameTableExpression expression)
    {
        _builder.Append($$"""
                          await {{_dvlSqlVariableName}}
                                .RenameTable({{GetNameof(expression.AssociatedName, expression.OldTableName)}}, {{ToStringLiteral(expression.OldTableName)}}, {{ToStringLiteral(expression.NewTableName)}})
                                .ExecuteAsync();
                          """);
        _builder.AppendLine();
    }

    public void Visit(DvlSqlCreateTableExpression expression)
    {
        _builder.Append($$"""
                          await {{_dvlSqlVariableName}}
                                .CreateTable({{GetNameof(expression.AssociatedName, expression.Name)}}, {{ToStringLiteral(expression.Name)}})
                          """);
        
        foreach(var columnExpression in expression.ColumnExpressions)
            Visit(columnExpression, false, tableAssociatedName: expression.AssociatedName);
        
        _builder.Append($$"""
                          .ExecuteAsync();
                          """);
        _builder.AppendLine();
    }

    private void Visit(DvlSqlDefaultExpression expression)
    {
        _builder.Append($$"""
                            .AsDefault({{ToStringLiteral(expression.Name)}}, {{ToStringLiteral(expression.Value)}})
                          """);
    }

    private void Visit(DvlSqlForeignKeyExpression expression)
    {
        _builder.Append($$"""
                            .AsForeignKey({{ToStringLiteral(expression.Name)}}, {{ToStringLiteral(expression.ReferenceTableName)}}, {{ToStringLiteral(expression.ReferenceColumnName)}})
                          """);
    }

    private void Visit(DvlSqlIndexExpression expression)
    {
        _builder.Append($$"""
                            .HasIndex({{ToStringLiteral(expression.Name)}})
                          """);
    }

    private void Visit(DvlSqlPrimaryKeyExpression expression)
    {
        _builder.Append($$"""
                            .AsPrimaryKey({{ToStringLiteral(expression.Name)}})
                          """);
    }

    private void Visit(DvlSqlUniqueExpression expression)
    {
        _builder.Append($$"""
                            .AsUnique({{ToStringLiteral(expression.Name)}})
                          """);
    }

    public override string ToString()
    {
        return _builder.ToString();
    }

    private static string GetNameof(string? associatedName, string fallbackName)
        => associatedName is null ? ToStringLiteral(fallbackName) : $"nameof({EscapeIdentifier(associatedName)})";

    private static string GetColumnNameof(string? tableAssociatedName, string? columnAssociatedName, string fallbackName)
        => tableAssociatedName is not null && columnAssociatedName is not null
            ? $"nameof({EscapeIdentifier(tableAssociatedName)}.{EscapeIdentifier(columnAssociatedName)})"
            : ToStringLiteral(columnAssociatedName ?? fallbackName);

    private static string FormatType(object? type) => type switch
    {
        null => "null",
        System.Data.SqlDbType sqlDbType => $"SqlDbType.{sqlDbType}",
        _ => type.ToString() ?? "null"
    };

    private static string FormatNullable<T>(T? value) where T : struct, IFormattable =>
        value?.ToString(null, System.Globalization.CultureInfo.InvariantCulture) ?? "null";

    private static string EscapeIdentifier(string identifier)
    {
        if (identifier.Length == 0 || !(char.IsLetter(identifier[0]) || identifier[0] == '_') ||
            identifier.Skip(1).Any(character => !(char.IsLetterOrDigit(character) || character == '_')))
            throw new ArgumentException($"'{identifier}' is not a valid C# identifier.", nameof(identifier));

        return Keywords.Contains(identifier) ? $"@{identifier}" : identifier;
    }

    private static string ToStringLiteral(string value)
    {
        var literal = new StringBuilder(value.Length + 2).Append('"');
        foreach (var character in value)
        {
            literal.Append(character switch
            {
                '\\' => "\\\\",
                '"' => "\\\"",
                '\0' => "\\0",
                '\a' => "\\a",
                '\b' => "\\b",
                '\f' => "\\f",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                '\v' => "\\v",
                _ when char.IsControl(character) => $"\\u{(int)character:x4}",
                _ => character.ToString()
            });
        }

        return literal.Append('"').ToString();
    }
}