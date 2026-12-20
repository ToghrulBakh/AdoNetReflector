using AdoNetReflector.Abstract;
using AdoNetReflector.DbHelper;
using AdoNetReflector.Helpers;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AdoNetReflector.Concrete
{
    public class AdoNetService : IAdoNetService
    {
        internal const string ReturnValueParameterName = "@return_value";

        private readonly DBSettings settings;

        public AdoNetService(DBSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public NonQueryRespnose ExecuteNonQueryProc(string procName, List<SqlParameter>? parameters = null)
        {
            var resp = new NonQueryRespnose();
            using var con = new SqlConnection(settings.ConnectionString);
            using var cmd = CreateCommand(con, procName, parameters, out var retval);
            try
            {
                con.Open();
                cmd.ExecuteNonQuery();
                resp.ReturnValueSql = ReadReturnValue(retval);
            }
            finally
            {
                cmd.Parameters.Clear();
            }
            return resp;
        }

        public async Task<NonQueryRespnose> ExecuteNonQueryProcAsync(string procName, List<SqlParameter>? parameters = null, CancellationToken cancellationToken = default)
        {
            var resp = new NonQueryRespnose();
            await using var con = new SqlConnection(settings.ConnectionString);
            await using var cmd = CreateCommand(con, procName, parameters, out var retval);
            try
            {
                await con.OpenAsync(cancellationToken).ConfigureAwait(false);
                await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                resp.ReturnValueSql = ReadReturnValue(retval);
            }
            finally
            {
                cmd.Parameters.Clear();
            }
            return resp;
        }

        public ReaderResponse<T> ExecuteReader<T>(string procName, List<SqlParameter>? parameters = null) where T : class
        {
            var result = new ReaderResponse<T>();
            using var con = new SqlConnection(settings.ConnectionString);
            using var cmd = CreateCommand(con, procName, parameters, out var retval);
            try
            {
                con.Open();
                using (var dr = cmd.ExecuteReader())
                {
                    result.Data = dr.LoadClassFromSQLDataReader<T>();
                }
                // Return and output parameters are only populated once the reader is closed.
                result.ReturnValueSql = ReadReturnValue(retval);
            }
            finally
            {
                cmd.Parameters.Clear();
            }
            return result;
        }

        public async Task<ReaderResponse<T>> ExecuteReaderAsync<T>(string procName, List<SqlParameter>? parameters = null, CancellationToken cancellationToken = default) where T : class
        {
            var result = new ReaderResponse<T>();
            await using var con = new SqlConnection(settings.ConnectionString);
            await using var cmd = CreateCommand(con, procName, parameters, out var retval);
            try
            {
                await con.OpenAsync(cancellationToken).ConfigureAwait(false);
                await using (var dr = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    result.Data = await dr.LoadClassFromSQLDataReaderAsync<T>(cancellationToken).ConfigureAwait(false);
                }
                // Return and output parameters are only populated once the reader is closed.
                result.ReturnValueSql = ReadReturnValue(retval);
            }
            finally
            {
                cmd.Parameters.Clear();
            }
            return result;
        }

        public ScalarResponse<T> ExecuteScalar<T>(string procName, List<SqlParameter>? parameters = null)
        {
            var result = new ScalarResponse<T>();
            using var con = new SqlConnection(settings.ConnectionString);
            using var cmd = CreateCommand(con, procName, parameters, out var retval);
            try
            {
                con.Open();
                result.Data = ValueConverter.ConvertTo<T>(cmd.ExecuteScalar());
                result.ReturnValueSql = ReadReturnValue(retval);
            }
            finally
            {
                cmd.Parameters.Clear();
            }
            return result;
        }

        public async Task<ScalarResponse<T>> ExecuteScalarAsync<T>(string procName, List<SqlParameter>? parameters = null, CancellationToken cancellationToken = default)
        {
            var result = new ScalarResponse<T>();
            await using var con = new SqlConnection(settings.ConnectionString);
            await using var cmd = CreateCommand(con, procName, parameters, out var retval);
            try
            {
                await con.OpenAsync(cancellationToken).ConfigureAwait(false);
                var value = await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                result.Data = ValueConverter.ConvertTo<T>(value);
                result.ReturnValueSql = ReadReturnValue(retval);
            }
            finally
            {
                cmd.Parameters.Clear();
            }
            return result;
        }

        /// <summary>
        /// Builds a stored-procedure command. The caller's list is never modified: the return-value
        /// parameter is added to the command only, and the caller's parameters are detached again in
        /// <c>finally</c> (via <c>Parameters.Clear()</c>) so the same list can be reused for later calls.
        /// Output parameter values stay readable on the caller's own <see cref="SqlParameter"/> objects.
        /// </summary>
        internal static SqlCommand CreateCommand(SqlConnection con, string procName, List<SqlParameter>? parameters, out SqlParameter retval)
        {
            if (string.IsNullOrWhiteSpace(procName))
                throw new ArgumentException("Procedure name is required.", nameof(procName));

            var cmd = new SqlCommand(procName, con) { CommandType = CommandType.StoredProcedure };

            SqlParameter? existing = null;
            if (parameters != null)
            {
                foreach (var p in parameters)
                {
                    if (p.Direction == ParameterDirection.ReturnValue)
                        existing ??= p;
                    cmd.Parameters.Add(p);
                }
            }

            if (existing != null)
            {
                retval = existing;
            }
            else
            {
                retval = new SqlParameter(ReturnValueParameterName, SqlDbType.Int) { Direction = ParameterDirection.ReturnValue };
                cmd.Parameters.Add(retval);
            }
            return cmd;
        }

        private static int? ReadReturnValue(SqlParameter retval) => retval.Value is int i ? i : 0;
    }
}
