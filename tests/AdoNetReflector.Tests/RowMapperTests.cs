using AdoNetReflector.DbHelper;
using System.Data;

namespace AdoNetReflector.Tests;

public class RowMapperTests
{
    public enum Status { Unknown = 0, Active = 1, Closed = 2 }

    public class Row
    {
        public int Id { get; set; }
        public string Name { get; set; } = "init";
        public long? BigNullable { get; set; }
        public decimal? Price { get; set; }
        public double Ratio { get; set; }
        public Guid? Key { get; set; }
        public Status State { get; set; }
        public Status? StateByName { get; set; }
        public DateOnly Day { get; set; }
        public DateTime? When { get; set; }
        public int Count { get; set; } = 42;
        public bool? Flag { get; set; }
        public int ReadOnly => 7;
    }

    private static DataTable Table(params (string Name, Type Type)[] columns)
    {
        var t = new DataTable();
        foreach (var (name, type) in columns)
            t.Columns.Add(name, type);
        return t;
    }

    [Fact]
    public void Maps_matching_columns_and_ignores_others()
    {
        var t = Table(("Id", typeof(int)), ("Name", typeof(string)), ("Extra", typeof(string)));
        t.Rows.Add(1, "a", "ignored");
        t.Rows.Add(2, "b", "ignored");

        var rows = t.CreateDataReader().LoadClassFromSQLDataReader<Row>().ToList();

        Assert.Equal(new[] { 1, 2 }, rows.Select(r => r.Id));
        Assert.Equal(new[] { "a", "b" }, rows.Select(r => r.Name));
    }

    [Fact]
    public void Column_names_match_case_insensitively()
    {
        var t = Table(("ID", typeof(int)), ("name", typeof(string)));
        t.Rows.Add(5, "x");

        var row = Assert.Single(t.CreateDataReader().LoadClassFromSQLDataReader<Row>());

        Assert.Equal(5, row.Id);
        Assert.Equal("x", row.Name);
    }

    [Fact]
    public void No_rows_returns_empty_not_null()
    {
        var t = Table(("Id", typeof(int)));
        var rows = t.CreateDataReader().LoadClassFromSQLDataReader<Row>();
        Assert.NotNull(rows);
        Assert.Empty(rows);
    }

    [Fact]
    public void Nulls_map_to_null_empty_string_or_default()
    {
        var t = Table(
            ("Name", typeof(string)), ("BigNullable", typeof(long)), ("Price", typeof(decimal)),
            ("Key", typeof(Guid)), ("StateByName", typeof(int)), ("When", typeof(DateTime)),
            ("Count", typeof(int)), ("Flag", typeof(bool)), ("Ratio", typeof(double)));
        t.Rows.Add(DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value,
                   DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value);

        var row = Assert.Single(t.CreateDataReader().LoadClassFromSQLDataReader<Row>());

        Assert.Equal(string.Empty, row.Name);   // same as v1
        Assert.Null(row.BigNullable);
        Assert.Null(row.Price);
        Assert.Null(row.Key);
        Assert.Null(row.StateByName);
        Assert.Null(row.When);
        Assert.Null(row.Flag);
        Assert.Equal(42, row.Count);            // non-nullable keeps its initializer
        Assert.Equal(0d, row.Ratio);
    }

    [Fact]
    public void Converts_mismatched_column_types()
    {
        var t = Table(
            ("Id", typeof(long)), ("BigNullable", typeof(int)), ("Ratio", typeof(decimal)),
            ("State", typeof(byte)), ("StateByName", typeof(string)), ("Day", typeof(DateTime)),
            ("Key", typeof(string)), ("Price", typeof(double)), ("Count", typeof(short)));
        var key = Guid.NewGuid();
        t.Rows.Add(10L, 20, 0.5m, (byte)2, "active", new DateTime(2026, 12, 20), key.ToString(), 9.75d, (short)3);

        var row = Assert.Single(t.CreateDataReader().LoadClassFromSQLDataReader<Row>());

        Assert.Equal(10, row.Id);
        Assert.Equal(20L, row.BigNullable);
        Assert.Equal(0.5d, row.Ratio);
        Assert.Equal(Status.Closed, row.State);
        Assert.Equal(Status.Active, row.StateByName);
        Assert.Equal(new DateOnly(2026, 12, 20), row.Day);
        Assert.Equal(key, row.Key);
        Assert.Equal(9.75m, row.Price);
        Assert.Equal(3, row.Count);
    }

    [Fact]
    public void Read_only_properties_are_skipped()
    {
        var t = Table(("ReadOnly", typeof(int)));
        t.Rows.Add(99);
        var row = Assert.Single(t.CreateDataReader().LoadClassFromSQLDataReader<Row>());
        Assert.Equal(7, row.ReadOnly);
    }

    [Fact]
    public void Impossible_conversion_names_the_column()
    {
        var t = Table(("Id", typeof(string)));
        t.Rows.Add("not a number");

        var ex = Assert.Throws<InvalidCastException>(() => t.CreateDataReader().LoadClassFromSQLDataReader<Row>());
        Assert.Contains("Column 'Id'", ex.Message);
        Assert.Contains("Row.Id", ex.Message);
    }

    [Fact]
    public async Task Async_version_maps_the_same()
    {
        var t = Table(("Id", typeof(int)), ("Price", typeof(decimal)));
        t.Rows.Add(1, 2.5m);
        t.Rows.Add(2, DBNull.Value);

        var rows = (await t.CreateDataReader().LoadClassFromSQLDataReaderAsync<Row>()).ToList();

        Assert.Equal(2, rows.Count);
        Assert.Equal(2.5m, rows[0].Price);
        Assert.Null(rows[1].Price);
    }

    public class NoDefaultCtor
    {
        public NoDefaultCtor(int id) => Id = id;
        public int Id { get; set; }
    }

    [Fact]
    public void Type_without_parameterless_constructor_gives_clear_error()
    {
        var t = Table(("Id", typeof(int)));
        t.Rows.Add(1);
        var ex = Assert.Throws<InvalidOperationException>(() => t.CreateDataReader().LoadClassFromSQLDataReader<NoDefaultCtor>());
        Assert.Contains("parameterless constructor", ex.Message);
    }

    public record RecordRow
    {
        public int Id { get; init; }
        public string? Name { get; init; }
    }

    [Fact]
    public void Init_only_properties_are_supported()
    {
        var t = Table(("Id", typeof(int)), ("Name", typeof(string)));
        t.Rows.Add(3, "r");
        var row = Assert.Single(t.CreateDataReader().LoadClassFromSQLDataReader<RecordRow>());
        Assert.Equal(new RecordRow { Id = 3, Name = "r" }, row);
    }
}
