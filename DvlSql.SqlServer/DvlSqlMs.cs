using DvlSql.Expressions;
using Microsoft.Extensions.Logging;
using static DvlSql.MsExpressionHelpers;
using static DvlSql.ExpressionHelpers;

namespace DvlSql.SqlServer;

public partial class DvlSqlMs : IDvlSql
{
    private IDvlSqlConnection? _dvlSqlConnection;
    private readonly DvlSqlOptions _options;
    private readonly ILogger? _logger;
    
    public DvlSqlMs(DvlSqlOptions options, ILogger? logger = null)
    {
        _options = options;
        _logger = logger;
    }

    public DvlSqlMs(IDvlSqlConnection connection, DvlSqlOptions options, ILogger? logger = null)
    {
        _dvlSqlConnection = connection;
        _options = options;
        _logger = logger;
    }

    private IDvlSqlConnection GetConnection() => 
        _dvlSqlConnection ?? new DvlSqlConnection(_options, _logger);
    
    public ISelector From(string tableName, bool withNoLock = false)
    {
        var fromExpression = FromExp(tableName, withNoLock: withNoLock);

        return new SqlSelector(fromExpression, GetConnection());
    }

    public ISelector From(DvlSqlFullSelectExpression @select) =>
        //var fromExpression = FromExp(@select);
        new SqlSelector(@select, GetConnection());

    public ISelector From(DvlSqlFromWithTableExpression fromWithTableExpression) =>
        //var fromExpression = FromExp(fromWithTableExpression);
        new SqlSelector(fromWithTableExpression, GetConnection());

    public IDeletable DeleteFrom(string tableName)
    {
        var fromExpression = ExpressionHelpers.FromExp(tableName);

        return new SqlDeletable(fromExpression, GetConnection());
    }

    public IDeletable DeleteFrom(DvlSqlFromWithTableExpression fromExpression) => new SqlDeletable(fromExpression, GetConnection());

    public IUpdateSetable Update(string tableName)
    {
        var updateExpression = new DvlSqlUpdateExpression(new (tableName));

        return new SqlUpdateable(GetConnection(), updateExpression);
    }

    public IUpdateSetable Update(DvlSqlFromWithTableExpression fromExpression) =>
        new SqlUpdateable(GetConnection(), new (fromExpression));
    
    public IDvlSql SetConnection(IDvlSqlConnection connection)
    {
        _dvlSqlConnection = connection;

        return this;
    }

    public IProcedureExecutable Procedure(string procedureName, params DvlSqlParameter[] parameters) =>
        new SqlProcedureExecutable(GetConnection(), procedureName, parameters);

    public async Task CommitAsync(CancellationToken token = default)
    {
        try
        {
            await _dvlSqlConnection!.CommitAsync(token);
        }
        catch (Exception exc)
        {
            var list = new List<Exception> {exc};
            try
            {
                await _dvlSqlConnection!.RollbackAsync(token);
            }
            catch (Exception exc2)
            {
                list.Add(exc2);
            }

            throw new AggregateException(list);
        }
        finally
        {
            await _dvlSqlConnection!.DisposeAsync();
            _dvlSqlConnection = null;
        }
    }

    public async Task RollbackAsync(CancellationToken token = default)
    {
        try
        {
            await _dvlSqlConnection!.RollbackAsync(token);
        }
        finally
        {
            await _dvlSqlConnection!.DisposeAsync();
            _dvlSqlConnection = null;
        }
    }

    public async Task<IDvlSql> BeginTransactionAsync(CancellationToken token = default)
    {
        var conn = GetConnection().GetClone();
        await conn.BeginTransactionAsync(token);
        return new DvlSqlMs(conn, _options, _logger);
    }
    
    public async Task<IDvlSql> BeginTransactionAsync(Func<IDvlSql, Task> action, CancellationToken token = default)
    {
        var conn = GetConnection().GetClone();
        await conn.BeginTransactionAsync(token);
        return new DvlSqlMs(conn, _options, _logger);
    }
    
    public async Task ExecuteTransactionAsync(Func<IDvlSql, Task> action, CancellationToken token = default)
    {
        var conn = GetConnection().GetClone();
        await conn.BeginTransactionAsync(token);
        await action(this);
        await CommitAsync(token);
    }

    public async Task ExecuteSqlAsync(string sql, int? timeout = null, CancellationToken token = default)
    {
        var conn = GetConnection();
        await conn.ConnectAsync(
            dvlCommand => dvlCommand.ExecuteNonQueryAsync(timeout, token),
            sql);
    }

    public DvlSqlTableDeclarationExpression DeclareTable(string name) => new(name);
}