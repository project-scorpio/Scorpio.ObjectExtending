using System;

namespace Scorpio.Data
{
    /// <summary>
    /// Provides enum conversion helpers for <see cref="ExtraPropertyDictionary"/> values.
    /// </summary>
    public static class ExtraPropertyDictionaryExtensions
    {
        /// <summary>
        /// Gets a value as <typeparamref name="T"/>, parsing it case-insensitively and replacing the stored value when necessary.
        /// </summary>
        /// <typeparam name="T">The enum type to read.</typeparam>
        /// <param name="extraPropertyDictionary">The dictionary that contains the value.</param>
        /// <param name="key">The property name.</param>
        /// <returns>The converted enum value.</returns>
        /// <exception cref="ArgumentException">The stored value cannot be converted to <typeparamref name="T"/>.</exception>
        public static T ToEnum<T>(this ExtraPropertyDictionary extraPropertyDictionary, string key)
            where T : Enum
        {
            var value = extraPropertyDictionary[key];
            if (value.GetType() == typeof(T))
            {
                return (T)value;
            }

            var converted = (T)Enum.Parse(typeof(T), value.ToString(), ignoreCase: true);
            extraPropertyDictionary[key] = converted;
            return converted;
        }

        /// <summary>
        /// Gets a value as an enum, parsing it case-insensitively when <paramref name="enumType"/> is an enum type.
        /// </summary>
        /// <param name="extraPropertyDictionary">The dictionary that contains the value.</param>
        /// <param name="key">The property name.</param>
        /// <param name="enumType">The expected enum type. Non-enum types are returned unchanged.</param>
        /// <returns>The original or converted value.</returns>
        /// <exception cref="ArgumentException">The stored value cannot be converted to <paramref name="enumType"/>.</exception>
        public static object ToEnum(this ExtraPropertyDictionary extraPropertyDictionary, string key, Type enumType)
        {
            var value = extraPropertyDictionary[key];
            if (!enumType.IsEnum || value.GetType() == enumType)
            {
                return value;
            }

            var converted = Enum.Parse(enumType, value.ToString(), ignoreCase: true);
            extraPropertyDictionary[key] = converted;
            return converted;
        }
    }
}
