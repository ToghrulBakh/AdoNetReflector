using AdoNetReflector.Concrete;
using AdoNetReflector.Extensions;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AdoNetReflector.Tests;

public class CommandBuilderTests
{
    [Fact]
    public void Adds_return_value_to_command_without_touching_callers_list()
    {
        var parameters = Extension.InitSqlParams().Add("@id", 1);
        using var con = new SqlConnection();

        using var cmd = AdoNetService.CreateCommand(con, "dbo.Proc", parameters, out var retval);

        Assert.Single(parameters);
        Assert.Equal(2, cmd.Parameters.Count);
        Assert.Equal(ParameterDirection.ReturnValue, retval.Direction);
        Assert.Equal(CommandType.StoredProcedure, cmd.CommandType);
    }

    [Fact]
    public void Same_parameter_list_can_be_used_for_two_calls()
    {
        // v1 threw "The SqlParameter is already contained by another SqlParameterCollection" here.
        var parameters = Extension.InitSqlParams().Add("@id", 1).Add("@name", "x");
        using var con = new SqlConnection();

        using (var first = AdoNetService.CreateCommand(con, "dbo.Proc", parameters, out _))
            first.Parameters.Clear(); // what the service does in finally

        using var second = AdoNetService.CreateCommand(con, "dbo.Proc", parameters, out _);
        Assert.Equal(3, second.Parameters.Count);
    }

    [Fact]
    public void Callers_own_return_value_parameter_is_used_not_duplicated()
    {
        var parameters = Extension.InitSqlParams().Add("@id", 1).AddRetval("@rv");
        using var con = new SqlConnection();

        using var cmd = AdoNetService.CreateCommand(con, "dbo.Proc", parameters, out var retval);

        Assert.Equal(2, cmd.Parameters.Count);
        Assert.Same(parameters[1], retval);
    }

    [Fact]
    public void Null_parameter_list_is_allowed()
    {
        using var con = new SqlConnection();
        using var cmd = AdoNetService.CreateCommand(con, "dbo.Proc", null, out _);
        Assert.Single(cmd.Parameters);
    }

    [Fact]
    public void Empty_procedure_name_is_rejected()
    {
        using var con = new SqlConnection();
        Assert.Throws<ArgumentException>(() => AdoNetService.CreateCommand(con, " ", null, out _));
    }
}
