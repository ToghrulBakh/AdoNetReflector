using AdoNetReflector.Extensions;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AdoNetReflector.Tests;

public class SqlParameterExtensionTests
{
    // In v1 these four overloads called themselves forever (StackOverflowException).
    [Fact]
    public void Nullable_long_with_value_adds_bigint() =>
        AssertSingle(Extension.InitSqlParams().Add("@p", (long?)5L), SqlDbType.BigInt, 5L);

    [Fact]
    public void Nullable_float_with_value_adds_real() =>
        AssertSingle(Extension.InitSqlParams().Add("@p", (float?)1.5f), SqlDbType.Real, 1.5f);

    [Fact]
    public void Nullable_double_with_value_adds_float() =>
        AssertSingle(Extension.InitSqlParams().Add("@p", (double?)2.5d), SqlDbType.Float, 2.5d);

    [Fact]
    public void Nullable_decimal_with_value_adds_decimal() =>
        AssertSingle(Extension.InitSqlParams().Add("@p", (decimal?)3.25m), SqlDbType.Decimal, 3.25m);

    [Fact]
    public void Float_maps_to_real_not_bigint() =>
        AssertSingle(Extension.InitSqlParams().Add("@p", 1.25f), SqlDbType.Real, 1.25f);

    [Fact]
    public void Nullable_int_datetime_bool_with_value_add_parameter()
    {
        var now = new DateTime(2026, 12, 20, 10, 0, 0);
        var list = Extension.InitSqlParams()
            .Add("@i", (int?)1)
            .Add("@d", (DateTime?)now)
            .Add("@b", (bool?)true);

        Assert.Collection(list,
            p => Assert.Equal(SqlDbType.Int, p.SqlDbType),
            p => Assert.Equal(SqlDbType.DateTime, p.SqlDbType),
            p => Assert.Equal(SqlDbType.Bit, p.SqlDbType));
    }

    [Fact]
    public void Null_values_and_empty_strings_are_skipped_as_in_v1()
    {
        var list = Extension.InitSqlParams()
            .Add("@a", (int?)null)
            .Add("@b", (long?)null)
            .Add("@c", (float?)null)
            .Add("@d", (double?)null)
            .Add("@e", (decimal?)null)
            .Add("@f", (bool?)null)
            .Add("@g", (DateTime?)null)
            .Add("@h", (string?)null)
            .Add("@i", "");

        Assert.Empty(list);
    }

    [Fact]
    public void String_is_nvarchar_max()
    {
        var p = Assert.Single(Extension.InitSqlParams().Add("@s", "hello"));
        Assert.Equal(SqlDbType.NVarChar, p.SqlDbType);
        Assert.Equal(-1, p.Size);
        Assert.Equal("hello", p.Value);
    }

    [Fact]
    public void Direction_is_passed_through()
    {
        var p = Assert.Single(Extension.InitSqlParams().Add("@id", 0, ParameterDirection.Output));
        Assert.Equal(ParameterDirection.Output, p.Direction);
    }

    private static void AssertSingle(List<SqlParameter> list, SqlDbType type, object value)
    {
        var p = Assert.Single(list);
        Assert.Equal("@p", p.ParameterName);
        Assert.Equal(type, p.SqlDbType);
        Assert.Equal(value, p.Value);
    }
}
