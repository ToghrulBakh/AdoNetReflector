using AdoNetReflector.Helpers;

namespace AdoNetReflector.Tests;

// ValueConverter.ConvertTo<T> is what ExecuteScalar / ExecuteScalarAsync use.
public class ValueConverterTests
{
    [Fact]
    public void DBNull_and_null_become_default()
    {
        Assert.Equal(0, ValueConverter.ConvertTo<int>(DBNull.Value));
        Assert.Null(ValueConverter.ConvertTo<int?>(null));
        Assert.Null(ValueConverter.ConvertTo<string>(DBNull.Value));
    }

    [Fact]
    public void Same_type_is_returned_as_is()
    {
        Assert.Equal(5, ValueConverter.ConvertTo<int>(5));
        Assert.Equal("x", ValueConverter.ConvertTo<string>("x"));
    }

    [Fact]
    public void Numeric_types_are_converted()
    {
        Assert.Equal(5L, ValueConverter.ConvertTo<long>(5));
        Assert.Equal(5, ValueConverter.ConvertTo<int>(5L));
        Assert.Equal(1.5m, ValueConverter.ConvertTo<decimal>(1.5d));
        Assert.Equal(7, ValueConverter.ConvertTo<int?>(7m));
        Assert.True(ValueConverter.ConvertTo<bool>(1));
    }

    [Fact]
    public void Non_string_value_can_be_read_as_string()
    {
        Assert.Equal("42", ValueConverter.ConvertTo<string>(42));
    }

    [Fact]
    public void Overflow_and_bad_format_throw_invalid_cast()
    {
        Assert.Throws<InvalidCastException>(() => ValueConverter.ConvertTo<byte>(1000));
        Assert.Throws<InvalidCastException>(() => ValueConverter.ConvertTo<int>("abc"));
    }
}
