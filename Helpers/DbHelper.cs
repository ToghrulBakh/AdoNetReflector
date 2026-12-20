using AdoNetReflector.Helpers;
using System.Data.Common;

namespace AdoNetReflector.DbHelper
{
    public static class Helper
    {
        /// <summary>
        /// Maps every row of the current result set to <typeparamref name="T"/> by matching column names to
        /// public settable properties (exact case first, then case-insensitive). Never returns null.
        /// </summary>
        public static IEnumerable<T> LoadClassFromSQLDataReader<T>(this DbDataReader dr) where T : class
        {
            ArgumentNullException.ThrowIfNull(dr);
            return RowMapper<T>.MapAll(dr);
        }

        /// <inheritdoc cref="LoadClassFromSQLDataReader{T}(DbDataReader)"/>
        public static async Task<IEnumerable<T>> LoadClassFromSQLDataReaderAsync<T>(this DbDataReader dr, CancellationToken cancellationToken = default) where T : class
        {
            ArgumentNullException.ThrowIfNull(dr);
            return await RowMapper<T>.MapAllAsync(dr, cancellationToken).ConfigureAwait(false);
        }
    }
}
