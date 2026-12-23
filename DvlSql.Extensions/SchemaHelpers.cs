using DvlSql.Expressions;

namespace DvlSql.Extensions;

public static class SchemaHelpers
{
    public static IEnumerable<DvlSqlSchemaExpression> GenerateMigrationExpressions(
        this IEnumerable<DvlSqlCreateTableExpression> firstTableExpressions,
        IEnumerable<DvlSqlCreateTableExpression> secondTableExpressions)
    {
        var tablesFromFirstDict = firstTableExpressions.ToDictionary(c => c.AssociatedName ?? c.Name);
        var tablesFromSecondDict = secondTableExpressions.ToDictionary(c => c.AssociatedName ?? c.Name);

        foreach (var (associatedName, firstTableExpression) in tablesFromFirstDict)
        {
            if (tablesFromSecondDict.TryGetValue(associatedName, out var secondTableExpression))
                foreach (var migrationExpression in GenerateMigrationExpressions(firstTableExpression, secondTableExpression))
                    yield return migrationExpression;
            else yield return new DvlSqlDropTableExpression(firstTableExpression.Name, firstTableExpression.AssociatedName);
        }
        
        foreach (var (associatedName, secondTableExpression) in tablesFromSecondDict)
        {
            if (tablesFromFirstDict.ContainsKey(associatedName))
                continue;

            yield return secondTableExpression;
        }
    }

    public static IEnumerable<DvlSqlSchemaExpression> GenerateMigrationExpressions(
        this DvlSqlCreateTableExpression firstTableExpression,
        DvlSqlCreateTableExpression secondTableExpression)
    {
        if (firstTableExpression.AssociatedName != secondTableExpression.AssociatedName)
            yield break;

        if (firstTableExpression.Name != secondTableExpression.Name)
            yield return new DvlSqlRenameTableExpression(firstTableExpression.Name, secondTableExpression.Name, firstTableExpression.AssociatedName);

        var columnsFromFirstTableDict = firstTableExpression.ColumnExpressions.ToDictionary(c => c.AssociatedName ?? c.Name);
        var columnsFromSecondTableDict = secondTableExpression.ColumnExpressions.ToDictionary(c => c.AssociatedName ?? c.Name);

        foreach (var (associatedName, firstColumnExpression) in columnsFromFirstTableDict)
        {
            if (columnsFromSecondTableDict.TryGetValue(associatedName, out var secondColumnExpression))
            {
                DvlSqlAlterTableExpression? alterTableExpression = null;
                
                foreach (var migrationExpression in GenerateMigrationExpressions(firstColumnExpression, secondColumnExpression, GetAlterTableExpression))
                    yield return migrationExpression;
                
                if (alterTableExpression is not null)
                    yield return alterTableExpression;
                
                DvlSqlAlterTableExpression GetAlterTableExpression()
                    => alterTableExpression ??= new DvlSqlAlterTableExpression(secondTableExpression.Name, secondTableExpression.AssociatedName);
            }
            else
                yield return new DvlSqlAlterTableExpression(secondTableExpression.Name, secondTableExpression.AssociatedName)
                {
                    DropColumnExpression = new DvlSqlDropColumnExpression(firstColumnExpression.Name, firstColumnExpression.AssociatedName)
                };
        }

        foreach (var (associatedName, secondColumnExpression) in columnsFromSecondTableDict)
        {
            if (columnsFromFirstTableDict.ContainsKey(associatedName))
                continue;

            yield return 
                new DvlSqlAlterTableExpression(secondTableExpression.Name, secondTableExpression.AssociatedName)
                {
                    AddColumnExpression = secondColumnExpression
                };
        }
    }

    private static IEnumerable<DvlSqlSchemaExpression> GenerateMigrationExpressions(
        this DvlSqlCreateColumnExpression columnExpression,
        DvlSqlCreateColumnExpression modifiedColumnExpression,
        Func<DvlSqlAlterTableExpression> alterTableExpressionFunc)
    {
        if (columnExpression.AssociatedName != modifiedColumnExpression.AssociatedName)
            yield break;

        if (columnExpression.IsIdentity != modifiedColumnExpression.IsIdentity)
            throw new InvalidOperationException($"Changing identity on existing column '{modifiedColumnExpression.Name}' requires a manual migration and snapshot update.");

        DvlSqlAlterColumnExpression? alterColumnExpression = null;
        if (columnExpression.Name != modifiedColumnExpression.Name)
            alterTableExpressionFunc().RenameColumnExpression = new DvlSqlRenameColumnExpression(columnExpression.Name,
                modifiedColumnExpression.Name,
                columnExpression.AssociatedName);

        if (columnExpression.Type != modifiedColumnExpression.Type ||
            columnExpression.Size != modifiedColumnExpression.Size ||
            columnExpression.Precision != modifiedColumnExpression.Precision ||
            columnExpression.Scale != modifiedColumnExpression.Scale ||
            columnExpression.IsNull != modifiedColumnExpression.IsNull)
            alterColumnExpression =
                new DvlSqlAlterColumnExpression(modifiedColumnExpression.Name, columnExpression.AssociatedName)
                {
                    Type = modifiedColumnExpression.Type,
                    Size = modifiedColumnExpression.Size,
                    Precision = modifiedColumnExpression.Precision,
                    Scale = modifiedColumnExpression.Scale,
                    IsNull = modifiedColumnExpression.IsNull
                };

        foreach (var expression in GenerateMigrationExpressions(columnExpression.PrimaryKeyExpression, modifiedColumnExpression.PrimaryKeyExpression,
                     GetAlterColumnExpression, alterTableExpressionFunc))
            yield return expression;

        foreach (var expression in GenerateMigrationExpressions(columnExpression.DefaultExpression, modifiedColumnExpression.DefaultExpression,
                     GetAlterColumnExpression, alterTableExpressionFunc))
            yield return expression;

        foreach (var expression in GenerateMigrationExpressions(columnExpression.ForeignKeyExpression, modifiedColumnExpression.ForeignKeyExpression,
                     GetAlterColumnExpression, alterTableExpressionFunc))
            yield return expression;

        foreach (var expression in GenerateMigrationExpressions(columnExpression.IndexExpression, modifiedColumnExpression.IndexExpression,
                     GetAlterColumnExpression, alterTableExpressionFunc))
            yield return expression;

        foreach (var expression in GenerateMigrationExpressions(columnExpression.UniqueExpression, modifiedColumnExpression.UniqueExpression,
                     GetAlterColumnExpression, alterTableExpressionFunc))
            yield return expression;
        
        if(alterColumnExpression is not null)
            alterTableExpressionFunc().AlterColumnExpression = alterColumnExpression;

        DvlSqlAlterColumnExpression GetAlterColumnExpression()
            => alterColumnExpression ??= new DvlSqlAlterColumnExpression(modifiedColumnExpression.Name, columnExpression.AssociatedName);
    }

    private static IEnumerable<DvlSqlSchemaExpression> GenerateMigrationExpressions(
        this DvlSqlPrimaryKeyExpression? primaryExpression,
        DvlSqlPrimaryKeyExpression? modifiedPrimaryExpression,
        Func<DvlSqlAlterColumnExpression> alterColumnExpressionFunc,
        Func<DvlSqlAlterTableExpression> alterTableExpressionFunc)
    {
        if (primaryExpression is null && modifiedPrimaryExpression is null)
            yield break;

        if (primaryExpression is null)
        {
            alterColumnExpressionFunc().PrimaryKeyExpression = modifiedPrimaryExpression;
            yield break;
        }

        if (modifiedPrimaryExpression is null)
        {
            alterTableExpressionFunc().DropConstraintExpression = new DvlSqlDropConstraintExpression(primaryExpression.Name);
            yield break;
        }

        if (primaryExpression != modifiedPrimaryExpression)
        {
            alterTableExpressionFunc().DropConstraintExpression = new DvlSqlDropConstraintExpression(primaryExpression.Name);
            alterColumnExpressionFunc().PrimaryKeyExpression = modifiedPrimaryExpression;
        }
    }

    private static IEnumerable<DvlSqlSchemaExpression> GenerateMigrationExpressions(
        this DvlSqlForeignKeyExpression? foreignKeyExpression,
        DvlSqlForeignKeyExpression? modifiedForeignKeyExpression,
        Func<DvlSqlAlterColumnExpression> alterColumnExpressionFunc,
        Func<DvlSqlAlterTableExpression> alterTableExpressionFunc)
    {
        if (foreignKeyExpression is null && modifiedForeignKeyExpression is null)
            yield break;

        if (foreignKeyExpression is null)
        {
            alterColumnExpressionFunc().ForeignKeyExpression = modifiedForeignKeyExpression;
            yield break;
        }

        if (modifiedForeignKeyExpression is null)
        {
            alterTableExpressionFunc().DropConstraintExpression = new DvlSqlDropConstraintExpression(foreignKeyExpression.Name);
            yield break;
        }

        if (foreignKeyExpression != modifiedForeignKeyExpression)
        {
            alterTableExpressionFunc().DropConstraintExpression = new DvlSqlDropConstraintExpression(foreignKeyExpression.Name);
            alterColumnExpressionFunc().ForeignKeyExpression = modifiedForeignKeyExpression;
        }
    }

    private static IEnumerable<DvlSqlSchemaExpression> GenerateMigrationExpressions(
        this DvlSqlDefaultExpression? defaultExpression,
        DvlSqlDefaultExpression? modifiedDefaultExpression,
        Func<DvlSqlAlterColumnExpression> alterColumnExpressionFunc,
        Func<DvlSqlAlterTableExpression> alterTableExpressionFunc)
    {
        if (defaultExpression is null && modifiedDefaultExpression is null)
            yield break;

        if (defaultExpression is null)
        {
            alterColumnExpressionFunc().DefaultExpression = modifiedDefaultExpression;
            yield break;
        }

        if (modifiedDefaultExpression is null)
        {
            alterTableExpressionFunc().DropConstraintExpression = new DvlSqlDropConstraintExpression(defaultExpression.Name);
            yield break;
        }

        if (defaultExpression != modifiedDefaultExpression)
        {
            alterTableExpressionFunc().DropConstraintExpression = new DvlSqlDropConstraintExpression(defaultExpression.Name);
            alterColumnExpressionFunc().DefaultExpression = modifiedDefaultExpression;
        }
    }

    private static IEnumerable<DvlSqlSchemaExpression> GenerateMigrationExpressions(
        this DvlSqlIndexExpression? indexExpression,
        DvlSqlIndexExpression? modifiedIndexExpression,
        Func<DvlSqlAlterColumnExpression> alterColumnExpressionFunc,
        Func<DvlSqlAlterTableExpression> alterTableExpressionFunc)
    {
        if (indexExpression == null && modifiedIndexExpression == null)
            yield break;

        if (indexExpression == null)
        {
            alterColumnExpressionFunc().IndexExpression = modifiedIndexExpression;
            yield break;
        }

        if (modifiedIndexExpression == null)
        {
            alterTableExpressionFunc().DropConstraintExpression = new DvlSqlDropConstraintExpression(indexExpression.Name);
            yield break;
        }

        if (indexExpression != modifiedIndexExpression)
        {
            alterTableExpressionFunc().DropConstraintExpression = new DvlSqlDropConstraintExpression(indexExpression.Name);
            alterColumnExpressionFunc().IndexExpression = modifiedIndexExpression;
        }
    }

    private static IEnumerable<DvlSqlSchemaExpression> GenerateMigrationExpressions(
        this DvlSqlUniqueExpression? uniqueExpression,
        DvlSqlUniqueExpression? modifiedUniqueExpression,
        Func<DvlSqlAlterColumnExpression> alterColumnExpressionFunc,
        Func<DvlSqlAlterTableExpression> alterTableExpressionFunc)
    {
        if (uniqueExpression == null && modifiedUniqueExpression == null)
            yield break;

        if (uniqueExpression == null)
        {
            alterColumnExpressionFunc().UniqueExpression = modifiedUniqueExpression;
            yield break;
        }

        if (modifiedUniqueExpression == null)
        {
            alterTableExpressionFunc().DropConstraintExpression = new DvlSqlDropConstraintExpression(uniqueExpression.Name);
            yield break;
        }

        if (uniqueExpression != modifiedUniqueExpression)
        {
            alterTableExpressionFunc().DropConstraintExpression = new DvlSqlDropConstraintExpression(uniqueExpression.Name);
            alterColumnExpressionFunc().UniqueExpression = modifiedUniqueExpression;
        }
    }
}