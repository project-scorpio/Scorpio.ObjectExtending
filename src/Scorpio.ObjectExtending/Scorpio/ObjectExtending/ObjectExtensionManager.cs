using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using Scorpio.Data;

namespace Scorpio.ObjectExtending
{
    /// <summary>
    /// Stores extension-property definitions for object types and exposes the application-wide registry.
    /// </summary>
    public class ObjectExtensionManager
    {
        /// <summary>
        /// Gets the application-wide registry used by mapping and default-value helpers.
        /// </summary>
        public static ObjectExtensionManager Instance { get; protected set; } = new ObjectExtensionManager();

        /// <summary>
        /// Gets a concurrent bag for manager-level configuration values.
        /// </summary>
        public ConcurrentDictionary<object, object> Configuration { get; }

        /// <summary>
        /// Gets registered object extensions keyed by object type.
        /// </summary>
        protected internal ConcurrentDictionary<Type, ObjectExtensionInfo> ObjectsExtensions { get; }

        /// <summary>
        /// Initializes an empty registry.
        /// </summary>
        protected internal ObjectExtensionManager()
        {
            ObjectsExtensions = new ConcurrentDictionary<Type, ObjectExtensionInfo>();
            Configuration = new ConcurrentDictionary<object, object>();
        }

        /// <summary>
        /// Adds or updates extension metadata for <typeparamref name="TObject"/>.
        /// </summary>
        /// <typeparam name="TObject">The object type to extend.</typeparam>
        /// <param name="configureAction">An optional callback applied after the definition is added or found.</param>
        /// <returns>This manager for fluent calls.</returns>
        public virtual ObjectExtensionManager AddOrUpdate<TObject>(
            Action<ObjectExtensionInfo> configureAction = null)
        {
            return AddOrUpdate(typeof(TObject), configureAction);
        }

        /// <summary>
        /// Adds or updates extension metadata for each supplied object type.
        /// </summary>
        /// <param name="types">The object types to extend.</param>
        /// <param name="configureAction">An optional callback applied to every definition.</param>
        /// <returns>This manager for fluent calls.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="types"/> is <see langword="null"/>.</exception>
        public virtual ObjectExtensionManager AddOrUpdate(
            Type[] types,
            Action<ObjectExtensionInfo> configureAction = null)
        {
            Check.NotNull(types, nameof(types));

            foreach (var type in types)
            {
                AddOrUpdate(type, configureAction);
            }

            return this;
        }

        /// <summary>
        /// Adds or updates extension metadata for a single object type.
        /// </summary>
        /// <param name="type">The object type to extend.</param>
        /// <param name="configureAction">An optional callback applied after the definition is added or found.</param>
        /// <returns>This manager for fluent calls.</returns>
        public virtual ObjectExtensionManager AddOrUpdate(
            Type type,
            Action<ObjectExtensionInfo> configureAction = null)
        {
            var extensionInfo = ObjectsExtensions.GetOrAdd(
                type,
                key => new ObjectExtensionInfo(key));

            configureAction?.Invoke(extensionInfo);
            return this;
        }

        /// <summary>
        /// Gets metadata registered for <typeparamref name="TObject"/>, or <see langword="null"/>.
        /// </summary>
        /// <typeparam name="TObject">The object type to look up.</typeparam>
        /// <returns>The registered extension metadata, or <see langword="null"/>.</returns>
        public virtual ObjectExtensionInfo GetOrNull<TObject>()
        {
            return GetOrNull(typeof(TObject));
        }

        /// <summary>
        /// Gets metadata registered for an object type, or <see langword="null"/>.
        /// </summary>
        /// <param name="type">The object type to look up.</param>
        /// <returns>The registered extension metadata, or <see langword="null"/>.</returns>
        public virtual ObjectExtensionInfo GetOrNull(Type type)
        {
            return ObjectsExtensions.GetOrDefault(type);
        }

        /// <summary>
        /// Gets a snapshot of all registered object extensions.
        /// </summary>
        /// <returns>An immutable list of registered definitions.</returns>
        public virtual ImmutableList<ObjectExtensionInfo> GetExtendedObjects()
        {
            return ObjectsExtensions.Values.ToImmutableList();
        }
    }
}
