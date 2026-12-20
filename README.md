# AdoNetReflector

A small stored-procedure executor for SQL Server. You call a procedure, pass typed parameters, and get back
mapped objects plus the procedure's `RETURN` value.

Targets .NET 8 and .NET 10, built on `Microsoft.Data.SqlClient`.

## Setup

```csharp
using AdoNetReflector;
using AdoNetReflector.Extensions;

builder.Services.AddAdoNetOrm(new DBSettings
{
    ConnectionString = builder.Configuration.GetConnectionString("Default")!
});
```

## Usage

```csharp
using AdoNetReflector;
using AdoNetReflector.Abstract;
using AdoNetReflector.Extensions;
using Microsoft.Data.SqlClient;

public class PeopleRepository(IAdoNetService db)
{
    public async Task<IEnumerable<Person>> Search(string? name, int? minAge, CancellationToken ct)
    {
        var parameters = Extension.InitSqlParams()
            .Add("@name", name)       // skipped when null or empty, so the proc default applies
            .Add("@minAge", minAge);  // skipped when null

        var result = await db.ExecuteReaderAsync<Person>("dbo.SearchPeople", parameters, ct);
        // result.ReturnValueSql holds the proc's RETURN value
        return result.Data;          // never null, empty when no rows
    }

    public Task<ScalarResponse<int>> Count() => db.ExecuteScalarAsync<int>("dbo.CountPeople");

    public Task<NonQueryRespnose> Delete(int id) =>
        db.ExecuteNonQueryProcAsync("dbo.DeletePerson", Extension.InitSqlParams().Add("@id", id));
}
```

### Mapping rules

- Columns map to public settable properties by name: exact case first, then case-insensitive.
  Columns without a property and read-only properties are ignored.
- `NULL` becomes `null` for reference and nullable types, `""` for `string`, and leaves non-nullable value
  types at their default or initializer value.
- Mismatched types are converted: numeric widening and narrowing, enums from numbers or names, `Guid` from
  strings, `DateOnly` and `TimeOnly`, `DateTimeOffset`. A conversion that can't work throws
  `InvalidCastException` naming the column and property.
- The target class needs a public parameterless constructor. `init` properties and records are supported.

### Output parameters

Add a `SqlParameter` with `Direction = ParameterDirection.Output` to the list and read its `Value` after the
call. The same list can be passed to several calls.

## Tests

```
dotnet test
```

SQL Server integration tests run only when `ADONETREFLECTOR_TEST_CONNECTION` holds a connection string, for
example against a local container:

```
docker run -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD='Your_strong_pw1' -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
export ADONETREFLECTOR_TEST_CONNECTION="Server=localhost;User Id=sa;Password=Your_strong_pw1;TrustServerCertificate=True"
dotnet test
```

See CHANGELOG.md for what changed in 2.0.
