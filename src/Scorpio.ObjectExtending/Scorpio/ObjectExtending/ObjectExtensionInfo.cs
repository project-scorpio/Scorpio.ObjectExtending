using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Scorpio.Data;

namespace Scorpio.ObjectExtending
{
    /// <summary>
    /// Describes the extension properties and configuration registered for a single object type.
    /// </summary>
    public class ObjectExtensionInfo
    {
        /// <summary>
        /// Gets the extended object type.
        /// </summary>
        public Type Type { get; }

        /// <summary>
        /// Gets the registered properties keyed by name.
        /// </summary>
        protected internal ConcurrentDictionary<string, ObjectExtensionPropertyInfo> Properties { get; }

        /// <summary>
        /// Gets a concurrent bag for integration-specific configuration values.
        /// </summary>
        public ConcurrentDictionary<object, object> Configuration { get; }

        /// <summary>
        /// Initializes extension metadata for <paramref name="type"/>.
        /// </summary>
        /// <param name="type">The object type being extended.</param>
        /// <exception cref="ArgumentNullException"><paramref name="type"/> is <see langword="null"/>.</exception>
        public ObjectExtensionInfo(Type type)
        {
            Type = Check.NotNull(type, nameof(type));
            Properties = new ConcurrentDictionary<string, ObjectExtensionPropertyInfo>();
            Configuration = new ConcurrentDictionary<object, object>();
        }

        /// <summary>
        /// Determines whether a property with the specified name is registered.
        /// </summary>
        /// <param name="propertyName">The property name.</param>
        /// <returns><see langword="true"/> when the property is registered.</returns>
        public virtual bool HasProperty(string propertyName)
        {
            return Properties.ContainsKey(propertyName);
        }

        /// <summary>
        /// Adds a property or updates an existing property definition of the same name.
        /// </summary>
        /// <typeparam name="TProperty">The declared property type.</typeparam>
        /// <param name="propertyName">The property name.</param>
        /// <param name="configureAction">An optional callback applied after the definition is added or found.</param>
        /// <returns>This instance for fluent calls.</returns>
        public virtual ObjectExtensionInfo AddOrUpdateProperty<TProperty>(
            string propertyName,
            Action<ObjectExtensionPropertyInfo> configureAction = null)
        {
            return AddOrUpdateProperty(typeof(TProperty), propertyName, configureAction);
        }

        /// <summary>
        /// Adds a property or updates an existing property definition of the same name.
        /// </summary>
        /// <param name="propertyType">The declared property type.</param>
        /// <param name="propertyName">The property name.</param>
        /// <param name="configureAction">An optional callback applied after the definition is added or found.</param>
        /// <returns>This instance for fluent calls.</returns>
        public virtual ObjectExtensionInfo AddOrUpdateProperty(
            Type propertyType,
            string propertyName,
            Action<ObjectExtensionPropertyInfo> configureAction = null)
        {
            Check.NotNull(propertyType, nameof(propertyType));
            Check.NotNull(propertyName, nameof(propertyName));

            var propertyInfo = Properties.GetOrAdd(
                propertyName,
                _ => new ObjectExtensionPropertyInfo(this, propertyType, propertyName));

            configureAction?.Invoke(propertyInfo);
            return this;
        }

        /// <summary>
        /// Gets a snapshot of registered properties ordered by name.
        /// </summary>
        /// <returns>An immutable list of property definitions.</returns>
        public virtual ImmutableList<ObjectExtensionPropertyInfo> GetProperties()
        {
            return Properties.OrderBy(pair => pair.Key)
                .Select(pair => pair.Value)
                .ToImmutableList();
        }

        /// <summary>
        /// Gets a registered property or <see langword="null"/> when no definition exists.
        /// </summary>
        /// <param name="propertyName">The non-empty property name.</param>
        /// <returns>The property definition, or <see langword="null"/>.</returns>
        public virtual ObjectExtensionPropertyInfo GetPropertyOrNull(string propertyName)
        {
            Check.NotNullOrEmpty(propertyName, nameof(propertyName));
            return Properties.GetOrDefault(propertyName);
        }
    }
}
