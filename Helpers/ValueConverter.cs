using System.Globalization;

namespace AdoNetReflector.Helpers
{
    /// <summary>
    /// Converts values read from SQL Server into the CLR type a caller asked for:
    /// widening and narrowing numerics, enums (from numbers or names), Guid, DateOnly/TimeOnly,
    /// DateTimeOffset and nullable versions of all of these. DBNull and null become default.
    /// </summary>
    internal static class ValueConverter
    {
        public static T ConvertTo<T>(object? value)
        {
            if (value is null || value is DBNull)
                return default!;
            if (value is T typed)
                return typed;
            return (T)Convert(value, typeof(T))!;
        }

        public static object? Convert(object? value, Type targetType)
        {
            if (value is null || value is DBNull)
                return null;

            var target = Nullable.GetUnderlyingType(targetType) ?? targetType;
            if (target.IsInstanceOfType(value))
                return value;

            try
            {
                return ConvertCore(value, target);
            }
            catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or ArgumentException)
            {
                throw new InvalidCastException(
                    $"Cannot convert a value of type '{value.GetType().Name}' to '{targetType.Name}'.", ex);
            }
        }

        private static object ConvertCore(object value, Type target)
        {
            if (target.IsEnum)
            {
                if (value is string name)
                    return Enum.Parse(target, name, ignoreCase: true);
                var raw = System.Convert.ChangeType(value, Enum.GetUnderlyingType(target), CultureInfo.InvariantCulture);
                return Enum.ToObject(target, raw);
            }

            if (target == typeof(Guid))
            {
                return value switch
                {
                    string s => Guid.Parse(s),
                    byte[] b => new Guid(b),
                    _ => throw new InvalidCastException(),
                };
            }

            if (target == typeof(DateOnly))
            {
                return value switch
                {
                    DateTime dt => DateOnly.FromDateTime(dt),
                    DateTimeOffset dto => DateOnly.FromDateTime(dto.DateTime),
                    string s => DateOnly.Parse(s, CultureInfo.InvariantCulture),
                    _ => throw new InvalidCastException(),
                };
            }

            if (target == typeof(TimeOnly))
            {
                return value switch
                {
                    TimeSpan ts => TimeOnly.FromTimeSpan(ts),
                    DateTime dt => TimeOnly.FromDateTime(dt),
                    string s => TimeOnly.Parse(s, CultureInfo.InvariantCulture),
                    _ => throw new InvalidCastException(),
                };
            }

            if (target == typeof(DateTimeOffset) && value is DateTime asDateTime)
                return new DateTimeOffset(asDateTime);

            if (target == typeof(DateTime) && value is DateTimeOffset asOffset)
                return asOffset.DateTime;

            if (target == typeof(TimeSpan) && value is DateTime timeOfDay)
                return timeOfDay.TimeOfDay;

            if (target == typeof(char) && value is string chars && chars.Length == 1)
                return chars[0];

            if (target == typeof(string))
                return System.Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;

            return System.Convert.ChangeType(value, target, CultureInfo.InvariantCulture);
        }
    }
}
