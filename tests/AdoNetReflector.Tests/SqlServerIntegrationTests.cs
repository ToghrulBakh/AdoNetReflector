using AdoNetReflector.Concrete;
using AdoNetReflector.Extensions;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AdoNetReflector.Tests;

/// <summary>Runs only when ADONETREFLECTOR_TEST_CONNECTION is set to a SQL Server connection string.</summary>
public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(SqlServerIntegrationTests.ConnectionString))
            Skip = "Set ADONETREFLECTOR_TEST_CONNECTION to run SQL Server integration tests.";
    }
}

public class SqlServerIntegrationTests : IAsyncLifetime
{
    public static string? ConnectionString => Environment.GetEnvironmentVariable("ADONETREFLECTOR_TEST_CONNECTION");

    public class Person
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public decimal? Salary { get; set; }
    }

    private AdoNetService Service => new(new DBSettings { ConnectionString = ConnectionString! });

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        await using var con = new SqlConnection(ConnectionString);
        await con.OpenAsync();
        foreach (var sql in new[]
        {
            "CREATE OR ALTER PROCEDURE dbo.anr_GetPeople @take int, @total int OUTPUT AS BEGIN " +
            "SELECT TOP (@take) * FROM (VALUES (1, N'Ann', CAST(100.50 AS decimal(10,2))), (2, N'Bob', NULL)) v(Id, Name, Salary) ORDER BY Id; " +
            "SET @total = 2; RETURN 7; END",
            "CREATE OR ALTER PROCEDURE dbo.anr_Count AS BEGIN SELECT CAST(3 AS int); RETURN 5; END",
            "CREATE OR ALTER PROCEDURE dbo.anr_Null AS BEGIN SELECT CAST(NULL AS int); END",
            "CREATE OR ALTER PROCEDURE dbo.anr_Touch @value real AS BEGIN RETURN CASE WHEN @value = 1.5 THEN 1 ELSE 0 END; END",
        })
        {
            await using var cmd = new SqlCommand(sql, con);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [SqlServerFact]
    public async Task Reader_returns_rows_return_value_and_output_parameter()
    {
        var total = new SqlParameter("@total", SqlDbType.Int) { Direction = ParameterDirection.Output };
        var parameters = Extension.InitSqlParams().Add("@take", 10);
        parameters.Add(total);

        var result = await Service.ExecuteReaderAsync<Person>("dbo.anr_GetPeople", parameters);

        Assert.Equal(2, result.Data.Count());
        Assert.Null(result.Data.Last().Salary);
        Assert.Equal(7, result.ReturnValueSql);   // was always 0 in v1
        Assert.Equal(2, total.Value);
    }

    [SqlServerFact]
    public void Sync_reader_returns_return_value()
    {
        var parameters = Extension.InitSqlParams().Add("@take", 1);
        parameters.Add(new SqlParameter("@total", SqlDbType.Int) { Direction = ParameterDirection.Output });

        var result = Service.ExecuteReader<Person>("dbo.anr_GetPeople", parameters);

        Assert.Single(result.Data);
        Assert.Equal(7, result.ReturnValueSql);
    }

    [SqlServerFact]
    public async Task Parameter_list_can_be_reused()
    {
        var parameters = Extension.InitSqlParams().Add("@take", 1);
        parameters.Add(new SqlParameter("@total", SqlDbType.Int) { Direction = ParameterDirection.Output });

        await Service.ExecuteReaderAsync<Person>("dbo.anr_GetPeople", parameters);
        var second = await Service.ExecuteReaderAsync<Person>("dbo.anr_GetPeople", parameters);

        Assert.Single(second.Data);
        Assert.Equal(2, parameters.Count);
    }

    [SqlServerFact]
    public async Task Scalar_async_works_with_value_types_and_null()
    {
        var count = await Service.ExecuteScalarAsync<int>("dbo.anr_Count");
        var asLong = Service.ExecuteScalar<long>("dbo.anr_Count");
        var missing = await Service.ExecuteScalarAsync<int?>("dbo.anr_Null");

        Assert.Equal(3, count.Data);
        Assert.Equal(5, count.ReturnValueSql);
        Assert.Equal(3L, asLong.Data);
        Assert.Null(missing.Data);
    }

    [SqlServerFact]
    public async Task Float_parameter_keeps_its_fraction()
    {
        var result = await Service.ExecuteNonQueryProcAsync("dbo.anr_Touch", Extension.InitSqlParams().Add("@value", 1.5f));
        Assert.Equal(1, result.ReturnValueSql);
    }
}
