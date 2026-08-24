// Compatibility helpers required by modern C# syntax on .NET Standard 2.0.
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit;
}

namespace System.Collections.Generic
{
    public static class KeyValuePairCompatibility
    {
        public static void Deconstruct<TKey, TValue>(this KeyValuePair<TKey, TValue> pair, out TKey key, out TValue value)
        {
            key = pair.Key;
            value = pair.Value;
        }

        public static bool TryAdd<TKey, TValue>(this Dictionary<TKey, TValue> dictionary, TKey key, TValue value)
        {
            if (dictionary.ContainsKey(key)) return false;
            dictionary.Add(key, value);
            return true;
        }
    }
}

namespace System.Linq
{
    public static class EnumerableCompatibility
    {
        public static HashSet<T> ToHashSet<T>(this IEnumerable<T> source, IEqualityComparer<T>? comparer = null) =>
            new HashSet<T>(source, comparer);
    }
}
