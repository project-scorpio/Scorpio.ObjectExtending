using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Scorpio.ObjectExtending;

namespace Scorpio.Data
{
    /// <summary>
    /// Provides typed access, defaults, and materialization helpers for objects with extra properties.
    /// </summary>
    public static class HasExtraPropertiesExtensions
    {
        /// <summary>
        /// Determines whether the object contains the named extra property.
        /// </summary>
        /// <param name="source">The object whose dictionary is inspected.</param>
        /// <param name="name">The property name.</param>
        /// <returns><see langword="true"/> when the property exists; otherwise, <see langword="false"/>.</returns>
        public static bool HasProperty(this IHasExtraProperties source, string name)
        {
            return source.ExtraProperties.ContainsKey(name);
        }

        /// <summary>
        /// Gets an extra property value or a fallback when it is absent or <see langword="null"/>.
        /// </summary>
        /// <param name="source">The object whose dictionary is read.</param>
        /// <param name="name">The property name.</param>
        /// <param name="defaultValue">The value to return when the property is missing.</param>
        /// <returns>The stored value or <paramref name="defaultValue"/>.</returns>
        public static object GetProperty(this IHasExtraProperties source, string name, object defaultValue = null)
        {
            return source.ExtraProperties.GetOrDefault(name)
                   ?? defaultValue;
        }

        /// <summary>
        /// Gets a primitive, enum, <see cref="Guid"/>, <see cref="string"/>, or nullable form of these types from an extra property.
        /// </summary>
        /// <typeparam name="TProperty">The requested value type.</typeparam>
        /// <param name="source">The object whose dictionary is read.</param>
        /// <param name="name">The property name.</param>
        /// <param name="defaultValue">The value to return when the property is missing or <see langword="null"/>.</param>
        /// <returns>The converted value or <paramref name="defaultValue"/>.</returns>
        /// <exception cref="ScorpioException"><typeparamref name="TProperty"/> is not a supported primitive type.</exception>
        /// <exception cref="FormatException">The stored value is not in a format accepted by the target type.</exception>
        public static TProperty GetProperty<TProperty>(
            this IHasExtraProperties source,
            string name,
            TProperty defaultValue = default)
        {
            var value = source.GetProperty(name);
            if (value == null)
            {
                return defaultValue;
            }

            if (!TypeHelper.IsPrimitiveExtended(typeof(TProperty), includeEnums: true))
            {
                throw new ScorpioException(
                    "GetProperty<TProperty> does not support non-primitive types. Use non-generic GetProperty method and handle type casting manually.");
            }

            var conversionType = typeof(TProperty);
            if (TypeHelper.IsNullable(conversionType))
            {
                conversionType = TypeHelper.StripNullable(conversionType);
            }

            if (conversionType == typeof(Guid))
            {
                return (TProperty)TypeDescriptor.GetConverter(conversionType)
                    .ConvertFromInvariantString(value.ToString());
            }

            return (TProperty)Convert.ChangeType(value, conversionType, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Sets an extra property and returns the source object.
        /// </summary>
        /// <typeparam name="TSource">The source object type.</typeparam>
        /// <param name="source">The object to update.</param>
        /// <param name="name">The property name.</param>
        /// <param name="value">The value to store.</param>
        /// <returns><paramref name="source"/> for fluent calls.</returns>
        public static TSource SetProperty<TSource>(
            this TSource source,
            string name,
            object value)
            where TSource : IHasExtraProperties
        {
            source.ExtraProperties[name] = value;
            return source;
        }

        /// <summary>
        /// Removes an extra property when present and returns the source object.
        /// </summary>
        /// <typeparam name="TSource">The source object type.</typeparam>
        /// <param name="source">The object to update.</param>
        /// <param name="name">The property name.</param>
        /// <returns><paramref name="source"/> for fluent calls.</returns>
        public static TSource RemoveProperty<TSource>(this TSource source, string name)
            where TSource : IHasExtraProperties
        {
            source.ExtraProperties.Remove(name);
            return source;
        }

        /// <summary>
        /// Adds registered extension-property defaults that are not already present on the object.
        /// </summary>
        /// <typeparam name="TSource">The source object type.</typeparam>
        /// <param name="source">The object to populate.</param>
        /// <param name="objectType">The type whose registered definitions are used; defaults to <typeparamref name="TSource"/>.</param>
        /// <returns><paramref name="source"/> for fluent calls.</returns>
        public static TSource SetDefaultsForExtraProperties<TSource>(
            this TSource source,
            Type objectType = null)
            where TSource : IHasExtraProperties
        {
            if (objectType == null)
            {
                objectType = typeof(TSource);
            }

            var properties = ObjectExtensionManager.Instance.GetProperties(objectType);
            foreach (var property in properties)
            {
                if (source.HasProperty(property.Name))
                {
                    continue;
                }

                source.ExtraProperties[property.Name] = property.GetDefaultValue();
            }

            return source;
        }

        /// <summary>
        /// Adds registered defaults when <paramref name="source"/> implements <see cref="IHasExtraProperties"/>.
        /// </summary>
        /// <param name="source">The object to populate.</param>
        /// <param name="objectType">The type whose registered definitions are used.</param>
        /// <exception cref="ArgumentException"><paramref name="source"/> does not implement <see cref="IHasExtraProperties"/>.</exception>
        public static void SetDefaultsForExtraProperties(object source, Type objectType)
        {
            if (!(source is IHasExtraProperties extensible))
            {
                throw new ArgumentException(
                    $"Given {nameof(source)} object does not implement the {nameof(IHasExtraProperties)} interface!",
                    nameof(source));
            }

            extensible.SetDefaultsForExtraProperties(objectType);
        }

        /// <summary>
        /// Copies extra properties whose names match settable regular properties onto those properties and removes the copied entries.
        /// </summary>
        /// <param name="source">The object to materialize.</param>
        /// <exception cref="TargetInvocationException">A property setter throws an exception.</exception>
        /// <exception cref="ArgumentException">A stored value is not compatible with its target property.</exception>
        public static void SetExtraPropertiesToRegularProperties(this IHasExtraProperties source)
        {
            var properties = source.GetType().GetProperties()
                .Where(property => source.ExtraProperties.ContainsKey(property.Name)
                                   && property.GetSetMethod(true) != null)
                .ToList();

            foreach (var property in properties)
            {
                property.SetValue(source, source.ExtraProperties[property.Name]);
                source.RemoveProperty(property.Name);
            }
        }
    }
}
