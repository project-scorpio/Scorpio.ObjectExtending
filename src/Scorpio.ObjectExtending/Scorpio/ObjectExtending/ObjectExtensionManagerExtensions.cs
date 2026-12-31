using System;
using System.Collections.Immutable;
using Scorpio.Data;

namespace Scorpio.ObjectExtending
{
    /// <summary>
    /// Provides fluent property-registration and lookup helpers for <see cref="ObjectExtensionManager"/>.
    /// </summary>
    public static class ObjectExtensionManagerExtensions
    {
        /// <summary>
        /// Registers a typed property on each supplied object type.
        /// </summary>
        /// <typeparam name="TProperty">The declared property type.</typeparam>
        /// <param name="objectExtensionManager">The registry to update.</param>
        /// <param name="objectTypes">The types to extend.</param>
        /// <param name="propertyName">The property name.</param>
        /// <param name="configureAction">An optional callback applied to each property definition.</param>
        /// <returns><paramref name="objectExtensionManager"/> for fluent calls.</returns>
        public static ObjectExtensionManager AddOrUpdateProperty<TProperty>(
            this ObjectExtensionManager objectExtensionManager,
            Type[] objectTypes,
            string propertyName,
            Action<ObjectExtensionPropertyInfo> configureAction = null)
        {
            return objectExtensionManager.AddOrUpdateProperty(
                objectTypes,
                typeof(TProperty),
                propertyName,
                configureAction);
        }

        /// <summary>
        /// Registers a typed property on one extensible object type.
        /// </summary>
        /// <typeparam name="TObject">The type to extend.</typeparam>
        /// <typeparam name="TProperty">The declared property type.</typeparam>
        /// <param name="objectExtensionManager">The registry to update.</param>
        /// <param name="propertyName">The property name.</param>
        /// <param name="configureAction">An optional callback applied to the property definition.</param>
        /// <returns><paramref name="objectExtensionManager"/> for fluent calls.</returns>
        public static ObjectExtensionManager AddOrUpdateProperty<TObject, TProperty>(
            this ObjectExtensionManager objectExtensionManager,
            string propertyName,
            Action<ObjectExtensionPropertyInfo> configureAction = null)
            where TObject : IHasExtraProperties
        {
            return objectExtensionManager.AddOrUpdateProperty(
                typeof(TObject),
                typeof(TProperty),
                propertyName,
                configureAction);
        }

        /// <summary>
        /// Registers a property of the specified type on each supplied object type.
        /// </summary>
        /// <param name="objectExtensionManager">The registry to update.</param>
        /// <param name="objectTypes">The types to extend.</param>
        /// <param name="propertyType">The declared property type.</param>
        /// <param name="propertyName">The property name.</param>
        /// <param name="configureAction">An optional callback applied to each property definition.</param>
        /// <returns><paramref name="objectExtensionManager"/> for fluent calls.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="objectExtensionManager"/> or <paramref name="objectTypes"/> is <see langword="null"/>.</exception>
        public static ObjectExtensionManager AddOrUpdateProperty(
            this ObjectExtensionManager objectExtensionManager,
            Type[] objectTypes,
            Type propertyType,
            string propertyName,
            Action<ObjectExtensionPropertyInfo> configureAction = null)
        {
            Check.NotNull(objectExtensionManager, nameof(objectExtensionManager));
            Check.NotNull(objectTypes, nameof(objectTypes));

            foreach (var objectType in objectTypes)
            {
                objectExtensionManager.AddOrUpdateProperty(
                    objectType,
                    propertyType,
                    propertyName,
                    configureAction);
            }

            return objectExtensionManager;
        }

        /// <summary>
        /// Registers a property of the specified type on one object type.
        /// </summary>
        /// <param name="objectExtensionManager">The registry to update.</param>
        /// <param name="objectType">The object type to extend.</param>
        /// <param name="propertyType">The declared property type.</param>
        /// <param name="propertyName">The property name.</param>
        /// <param name="configureAction">An optional callback applied to the property definition.</param>
        /// <returns><paramref name="objectExtensionManager"/> for fluent calls.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="objectExtensionManager"/> is <see langword="null"/>.</exception>
        public static ObjectExtensionManager AddOrUpdateProperty(
            this ObjectExtensionManager objectExtensionManager,
            Type objectType,
            Type propertyType,
            string propertyName,
            Action<ObjectExtensionPropertyInfo> configureAction = null)
        {
            Check.NotNull(objectExtensionManager, nameof(objectExtensionManager));

            return objectExtensionManager.AddOrUpdate(
                objectType,
                options => options.AddOrUpdateProperty(
                    propertyType,
                    propertyName,
                    configureAction));
        }

        /// <summary>
        /// Gets a registered property for <typeparamref name="TObject"/>, or <see langword="null"/>.
        /// </summary>
        /// <typeparam name="TObject">The extended object type.</typeparam>
        /// <param name="objectExtensionManager">The registry to query.</param>
        /// <param name="propertyName">The property name.</param>
        /// <returns>The property definition, or <see langword="null"/> when the type or property is not registered.</returns>
        public static ObjectExtensionPropertyInfo GetPropertyOrNull<TObject>(
            this ObjectExtensionManager objectExtensionManager,
            string propertyName)
        {
            return objectExtensionManager.GetPropertyOrNull(typeof(TObject), propertyName);
        }

        /// <summary>
        /// Gets a registered property for an object type, or <see langword="null"/>.
        /// </summary>
        /// <param name="objectExtensionManager">The registry to query.</param>
        /// <param name="objectType">The extended object type.</param>
        /// <param name="propertyName">The property name.</param>
        /// <returns>The property definition, or <see langword="null"/> when the type or property is not registered.</returns>
        public static ObjectExtensionPropertyInfo GetPropertyOrNull(
            this ObjectExtensionManager objectExtensionManager,
            Type objectType,
            string propertyName)
        {
            Check.NotNull(objectExtensionManager, nameof(objectExtensionManager));
            Check.NotNull(objectType, nameof(objectType));
            Check.NotNull(propertyName, nameof(propertyName));

            return objectExtensionManager
                .GetOrNull(objectType)?
                .GetPropertyOrNull(propertyName);
        }

        private static readonly ImmutableList<ObjectExtensionPropertyInfo> _emptyPropertyList
            = ImmutableList<ObjectExtensionPropertyInfo>.Empty;

        /// <summary>
        /// Gets the registered properties for <typeparamref name="TObject"/>.
        /// </summary>
        /// <typeparam name="TObject">The extended object type.</typeparam>
        /// <param name="objectExtensionManager">The registry to query.</param>
        /// <returns>An immutable list ordered by property name; empty when the type is not registered.</returns>
        public static ImmutableList<ObjectExtensionPropertyInfo> GetProperties<TObject>(
            this ObjectExtensionManager objectExtensionManager)
        {
            return objectExtensionManager.GetProperties(typeof(TObject));
        }

        /// <summary>
        /// Gets the registered properties for an object type.
        /// </summary>
        /// <param name="objectExtensionManager">The registry to query.</param>
        /// <param name="objectType">The extended object type.</param>
        /// <returns>An immutable list ordered by property name; empty when the type is not registered.</returns>
        public static ImmutableList<ObjectExtensionPropertyInfo> GetProperties(
            this ObjectExtensionManager objectExtensionManager,
            Type objectType)
        {
            Check.NotNull(objectExtensionManager, nameof(objectExtensionManager));
            Check.NotNull(objectType, nameof(objectType));

            var extensionInfo = objectExtensionManager.GetOrNull(objectType);
            return extensionInfo == null
                ? _emptyPropertyList
                : extensionInfo.GetProperties();
        }
    }
}
