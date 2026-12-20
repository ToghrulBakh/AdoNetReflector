# Changelog

## 2.0.0

### Upgrading from 1.x

The only change most callers need: replace `using System.Data.SqlClient;` with
`using Microsoft.Data.SqlClient;` wherever you build `SqlParameter` lists. Method names, response types and
the parameter helpers are unchanged.

- Targets `net8.0` and `net10.0` (was `net6.0`, out of support since November 2024).
- Uses `Microsoft.Data.SqlClient` 7.1.2 instead of `System.Data.SqlClient` 4.8.3, which is deprecated and has
  known moderate and high severity vulnerabilities.
- Async methods take an optional `CancellationToken` as their last parameter. Existing calls compile
  unchanged, but this is a binary break, so recompile anything that references the library.
- `Helper.LoadClassFromSQLDataReader` now extends `DbDataReader` (a `SqlDataReader` still works).

### Bug fixes

- `Add` with a non-null `long?`, `float?`, `double?` or `decimal?` called itself forever and crashed the
  process with a StackOverflowException.
- `Add(float)` sent the value as `BigInt`, losing the fraction. It is now `Real`.
- `ExecuteReader` / `ExecuteReaderAsync` read `@return_value` while the reader was still open, so
  `ReturnValueSql` was always 0 and output parameters were empty. The reader is now closed first.
- Passing the same parameter list to a second call threw "SqlParameter is already contained by another
  SqlParameterCollection". The caller's list is no longer modified, and parameters are detached after each
  call.
- If the caller already added a return-value parameter (`AddRetval`), it is used and not duplicated.
- `ExecuteScalarAsync<T>` had a `where T : class` constraint, so `ExecuteScalarAsync<int>` did not compile.
- `ExecuteScalar` threw `InvalidCastException` on NULL results or on type mismatches (for example `int` to
  `long`). NULL now returns default, and compatible types are converted.
- `ExecuteReaderAsync` opened the connection synchronously.
- `ToFullDate`: the June/July `I` to `İ` check (`month != 6 || month != 7`) was always true, so it never ran.

### Mapper

- Properties and compiled setters are cached per type, and columns are bound once per result set rather
  than looked up with reflection on every cell.
- NULL works for every nullable type (`long?`, `decimal?`, `Guid?`, enums, and so on), not only `string`,
  `DateTime?`, `bool?` and `int?`.
- Mismatched column and property types are converted instead of throwing. See README for the rules.
- Column names match case-insensitively (exact case wins).
- No rows now returns an empty list, not `null`. `ReaderResponse.Data` is never null.
- Read-only properties are skipped instead of throwing.
- Errors name the column and property that failed.

### Other

- `ExecuteScalar` and `ExecuteScalarAsync` now also fill `ReturnValueSql`.
- Async calls use `ConfigureAwait(false)`.
- Removed `Extensions/ExecutorExtension.cs`, which was entirely commented out.
- Added a test project: 29 unit tests, plus 5 SQL Server integration tests that run when
  `ADONETREFLECTOR_TEST_CONNECTION` is set.

### Unchanged on purpose

- Null values and empty strings are still skipped by the parameter helpers, so procedure defaults apply.
- NULL strings still map to `""`.
- The public names `NonQueryRespnose` and the default message `"Succes"` keep their spelling, so existing
  code that uses them doesn't break.
