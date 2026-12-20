namespace AdoNetReflector
{
    public class ReaderResponse<T> : AdoNetResponse
    {
        /// <summary>The mapped rows. Never null: empty when the procedure returned no rows.</summary>
        public IEnumerable<T> Data { get; set; } = Array.Empty<T>();
    }
}
