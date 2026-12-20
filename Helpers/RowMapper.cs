using System.Data.Common;
using System.Linq.Expressions;
using System.Reflection;

namespace AdoNetReflector.Helpers
{
    /// <summary>
    /// Maps reader rows to <typeparamref name="T"/>. Property lookup and setter compilation happen
    /// once per type (static generic cache); column-to-property binding happens once per result set.
    /// Per row the work is: create the object, read each bound column, convert only when the
    /// column type differs from the property type, and call a compiled setter.
    /// </summary>
    internal static class RowMapper<T> where T : class
    {
        private static readonly Func<T> Factory = BuildFactory();
        private static readonly Dictionary<string, PropertyTarget> ExactNames = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, PropertyTarget> AnyCaseNames = new(StringComparer.OrdinalIgnoreCase);

        static RowMapper()
        {
            foreach (var prop in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!prop.CanWrite || prop.SetMethod is not { IsPublic: true } || prop.GetIndexParameters().Length > 0)
                    continue;

                var target = new PropertyTarget(prop, BuildSetter(prop));
                ExactNames.TryAdd(prop.Name, target);
                AnyCaseNames.TryAdd(prop.Name, target);
            }
        }

        public static List<T> MapAll(DbDataReader dr)
        {
            var list = new List<T>();
            var bindings = Bind(dr);
            while (dr.Read())
                list.Add(MapRow(dr, bindings));
            return list;
        }

        public static async Task<List<T>> MapAllAsync(DbDataReader dr, CancellationToken cancellationToken)
        {
            var list = new List<T>();
            var bindings = Bind(dr);
            while (await dr.ReadAsync(cancellationToken).ConfigureAwait(false))
                list.Add(MapRow(dr, bindings));
            return list;
        }

        private static ColumnBinding[] Bind(DbDataReader dr)
        {
            var bindings = new List<ColumnBinding>(dr.FieldCount);
            for (int i = 0; i < dr.FieldCount; i++)
            {
                var name = dr.GetName(i);
                if (ExactNames.TryGetValue(name, out var target) || AnyCaseNames.TryGetValue(name, out target))
                    bindings.Add(new ColumnBinding(i, name, target));
            }
            return bindings.ToArray();
        }

        private static T MapRow(DbDataReader dr, ColumnBinding[] bindings)
        {
            var item = Factory();
            foreach (var b in bindings)
            {
                var t = b.Target;
                var value = dr.GetValue(b.Ordinal);

                if (value is DBNull)
                {
                    if (t.IsString)
                        t.Setter(item, string.Empty);   // kept from v1: NULL strings map to ""
                    else if (t.AcceptsNull)
                        t.Setter(item, null);
                    // non-nullable value types keep their default / initializer value
                    continue;
                }

                if (!t.UnderlyingType.IsInstanceOfType(value))
                {
                    var raw = value;
                    try
                    {
                        value = ValueConverter.Convert(raw, t.PropertyType);
                    }
                    catch (InvalidCastException ex)
                    {
                        throw new InvalidCastException(
                            $"Column '{b.ColumnName}' ({raw.GetType().Name}) cannot be mapped to {typeof(T).Name}.{t.Name} ({t.PropertyType.Name}).", ex);
                    }
                }

                t.Setter(item, value);
            }
            return item;
        }

        private static Func<T> BuildFactory()
        {
            var ctor = typeof(T).GetConstructor(Type.EmptyTypes);
            if (ctor == null || typeof(T).IsAbstract)
                return () => throw new InvalidOperationException(
                    $"{typeof(T).Name} must be a non-abstract class with a public parameterless constructor to be mapped.");
            return Expression.Lambda<Func<T>>(Expression.New(ctor)).Compile();
        }

        private static Action<T, object?> BuildSetter(PropertyInfo prop)
        {
            var obj = Expression.Parameter(typeof(T), "obj");
            var value = Expression.Parameter(typeof(object), "value");
            var body = Expression.Assign(
                Expression.Property(obj, prop),
                Expression.Convert(value, prop.PropertyType));
            return Expression.Lambda<Action<T, object?>>(body, obj, value).Compile();
        }

        private readonly record struct ColumnBinding(int Ordinal, string ColumnName, PropertyTarget Target);

        private sealed class PropertyTarget
        {
            public PropertyTarget(PropertyInfo prop, Action<T, object?> setter)
            {
                Name = prop.Name;
                PropertyType = prop.PropertyType;
                UnderlyingType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                IsString = prop.PropertyType == typeof(string);
                AcceptsNull = !prop.PropertyType.IsValueType || Nullable.GetUnderlyingType(prop.PropertyType) != null;
                Setter = setter;
            }

            public string Name { get; }
            public Type PropertyType { get; }
            public Type UnderlyingType { get; }
            public bool IsString { get; }
            public bool AcceptsNull { get; }
            public Action<T, object?> Setter { get; }
        }
    }
}
