using System.Diagnostics.Contracts;
using System.Text.RegularExpressions;

namespace UltimyrArchives.Updater.Extensions;

public static partial class KVObjectExtensions
{
    extension(KVObject kvObject)
    {
        [Pure]
        public T[] ParseTextArray<T>() where T : IConvertible
        {
            // TODO redo this? Check if ValueType? dont use Convert??

            if (kvObject is { IsArray: true } or { IsCollection: true } or { IsNull: true })
                return [];

            var values = SeparatorsWithSpace.Split(kvObject.ToString(CultureInfo.InvariantCulture));
            
            var converted = from v in values
                where !string.IsNullOrEmpty(v)
                select (T) Convert.ChangeType(v, typeof(T));
            return [.. converted];
        }

        [Pure]
        public T GetEnumOrDefault<T>(string key, T defaultValue = default) where T : struct, Enum
            => kvObject.GetValueOrDefault(key)?.ToEnum<T>() ?? defaultValue;

        [Pure]
        public T ToEnum<T>() where T : struct, Enum
        {
            Enum.TryParse<T>(kvObject.ToString(CultureInfo.InvariantCulture).Replace('|', ','), true, out var result);
            return result;
        }


        [Pure]
        public T[] ParseEnumArray<T>() where T : struct, Enum
        {
            var values = kvObject.ParseTextArray<string>();
            var array  = new T[values.Length];
            int index  = 0;
            foreach (var value in values)
                array[index++] = Enum.TryParse<T>(value, true, out var result) ? result : default;
            return array;
        }
    }

    #region Regex

    [GeneratedRegex(@"[,;\s]+")]
    private static partial Regex SeparatorsWithSpace { get; }

    #endregion
}
