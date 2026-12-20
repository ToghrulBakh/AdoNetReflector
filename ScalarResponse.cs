namespace AdoNetReflector
{
    public class ScalarResponse<T> : AdoNetResponse
    {
        /// <summary>The first column of the first row, converted to <typeparamref name="T"/>; default when NULL or no rows.</summary>
        public T Data { get; set; } = default!;
    }
}
