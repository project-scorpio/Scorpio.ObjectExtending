using System;
using System.Collections.Generic;
using System.Linq;
using Scorpio.Data;

namespace Scorpio.ObjectExtending
{
    /// <summary>
    /// Copies extra properties between objects or dictionaries using the registered object-extension definitions.
    /// </summary>
    public static class ExtensibleObjectMapper
    {
        /// <summary>
        /// Copies extra properties from <paramref name="source"/> to <paramref name="destination"/>.
        /// </summary>
        /// <typeparam name="TSource">The source object type.</typeparam>
        /// <typeparam name="TDestination">The destination object type.</typeparam>
        /// <param name="source">The object whose extra properties are copied.</param>
        /// <param name="destination">The object receiving the copied extra properties.</param>
        /// <param name="definitionChecks">
        /// Controls which registered definitions are required. When omitted, each property's paired-definition setting decides.
        /// </param>
        /// <param name="ignoredProperties">Property names to leave unmapped, or <see langword="null"/> when none are ignored.</param>
        public static void MapExtraPropertiesTo<TSource, TDestination>(
            TSource source,
            TDestination destination,
            MappingPropertyDefinitionChecks? definitionChecks = null,
            string[] ignoredProperties = null)
            where TSource : IHasExtraProperties
            where TDestination : IHasExtraProperties
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            MapExtraPropertiesTo(
                typeof(TSource),
                typeof(TDestination),
                source.ExtraProperties,
                destination.ExtraProperties,
                definitionChecks,
                ignoredProperties);
        }

        /// <summary>
        /// Copies entries from <paramref name="sourceDictionary"/> to <paramref name="destinationDictionary"/>.
        /// </summary>
        /// <typeparam name="TSource">The source type used to resolve extension definitions.</typeparam>
        /// <typeparam name="TDestination">The destination type used to resolve extension definitions.</typeparam>
        /// <param name="sourceDictionary">The dictionary whose entries are copied.</param>
        /// <param name="destinationDictionary">The dictionary receiving matching entries.</param>
        /// <param name="definitionChecks">Controls which registered definitions are required.</param>
        /// <param name="ignoredProperties">Property names to leave unmapped, or <see langword="null"/> when none are ignored.</param>
        public static void MapExtraPropertiesTo<TSource, TDestination>(
            Dictionary<string, object> sourceDictionary,
            Dictionary<string, object> destinationDictionary,
            MappingPropertyDefinitionChecks? definitionChecks = null,
            string[] ignoredProperties = null)
            where TSource : IHasExtraProperties
            where TDestination : IHasExtraProperties
        {
            MapExtraPropertiesTo(
                typeof(TSource),
                typeof(TDestination),
                sourceDictionary,
                destinationDictionary,
                definitionChecks,
                ignoredProperties);
        }

        /// <summary>
        /// Copies entries whose names satisfy <see cref="CanMapProperty(Type, Type, string, MappingPropertyDefinitionChecks?, string[])"/>.
        /// </summary>
        /// <param name="sourceType">The source type used to resolve extension definitions.</param>
        /// <param name="destinationType">The destination type used to resolve extension definitions.</param>
        /// <param name="sourceDictionary">The dictionary whose entries are copied.</param>
        /// <param name="destinationDictionary">The dictionary receiving matching entries.</param>
        /// <param name="definitionChecks">Controls which registered definitions are required.</param>
        /// <param name="ignoredProperties">Property names to leave unmapped, or <see langword="null"/> when none are ignored.</param>
        public static void MapExtraPropertiesTo(
            Type sourceType,
            Type destinationType,
            Dictionary<string, object> sourceDictionary,
            Dictionary<string, object> destinationDictionary,
            MappingPropertyDefinitionChecks? definitionChecks = null,
            string[] ignoredProperties = null)
        {
            Check.AssignableTo<IHasExtraProperties>(sourceType, nameof(sourceType));
            Check.AssignableTo<IHasExtraProperties>(destinationType, nameof(destinationType));
            Check.NotNull(sourceDictionary, nameof(sourceDictionary));
            Check.NotNull(destinationDictionary, nameof(destinationDictionary));

            var sourceObjectExtension = ObjectExtensionManager.Instance.GetOrNull(sourceType);
            var destinationObjectExtension = ObjectExtensionManager.Instance.GetOrNull(destinationType);
            foreach (var keyValue in from keyValue in sourceDictionary
                                     where CanMapProperty(
                                         keyValue.Key,
                                         sourceObjectExtension,
                                         destinationObjectExtension,
                                         definitionChecks,
                                         ignoredProperties)
                                     select keyValue)
            {
                destinationDictionary[keyValue.Key] = keyValue.Value;
            }
        }

        /// <summary>
        /// Determines whether a named property can be copied between two object types.
        /// </summary>
        /// <typeparam name="TSource">The source type used to resolve extension definitions.</typeparam>
        /// <typeparam name="TDestination">The destination type used to resolve extension definitions.</typeparam>
        /// <param name="propertyName">The property name to test.</param>
        /// <param name="definitionChecks">Controls which registered definitions are required.</param>
        /// <param name="ignoredProperties">Property names to ignore, or <see langword="null"/> when none are ignored.</param>
        /// <returns><see langword="true"/> when the property passes the mapping rules; otherwise, <see langword="false"/>.</returns>
        public static bool CanMapProperty<TSource, TDestination>(
            string propertyName,
            MappingPropertyDefinitionChecks? definitionChecks = null,
            string[] ignoredProperties = null)
        {
            return CanMapProperty(
                typeof(TSource),
                typeof(TDestination),
                propertyName,
                definitionChecks,
                ignoredProperties);
        }

        /// <summary>
        /// Determines whether a named property can be copied between two object types.
        /// </summary>
        /// <param name="sourceType">The source type used to resolve extension definitions.</param>
        /// <param name="destinationType">The destination type used to resolve extension definitions.</param>
        /// <param name="propertyName">The property name to test.</param>
        /// <param name="definitionChecks">Controls which registered definitions are required.</param>
        /// <param name="ignoredProperties">Property names to ignore, or <see langword="null"/> when none are ignored.</param>
        /// <returns><see langword="true"/> when the property passes the mapping rules; otherwise, <see langword="false"/>.</returns>
        public static bool CanMapProperty(
            Type sourceType,
            Type destinationType,
            string propertyName,
            MappingPropertyDefinitionChecks? definitionChecks = null,
            string[] ignoredProperties = null)
        {
            Check.AssignableTo<IHasExtraProperties>(sourceType, nameof(sourceType));
            Check.AssignableTo<IHasExtraProperties>(destinationType, nameof(destinationType));
            Check.NotNull(propertyName, nameof(propertyName));

            var sourceObjectExtension = ObjectExtensionManager.Instance.GetOrNull(sourceType);
            var destinationObjectExtension = ObjectExtensionManager.Instance.GetOrNull(destinationType);

            return CanMapProperty(
                propertyName,
                sourceObjectExtension,
                destinationObjectExtension,
                definitionChecks,
                ignoredProperties);
        }

        private static bool CanMapProperty(
            string propertyName,
            ObjectExtensionInfo sourceObjectExtension,
            ObjectExtensionInfo destinationObjectExtension,
            MappingPropertyDefinitionChecks? definitionChecks = null,
            string[] ignoredProperties = null)
        {
            Check.NotNull(propertyName, nameof(propertyName));

            if (ignoredProperties != null && ignoredProperties.Contains(propertyName))
            {
                return false;
            }

            if (definitionChecks != null)
            {
                if (definitionChecks.Value.HasFlag(MappingPropertyDefinitionChecks.Source)
                    && (sourceObjectExtension == null || !sourceObjectExtension.HasProperty(propertyName)))
                {
                    return false;
                }

                if (definitionChecks.Value.HasFlag(MappingPropertyDefinitionChecks.Destination)
                    && (destinationObjectExtension == null || !destinationObjectExtension.HasProperty(propertyName)))
                {
                    return false;
                }

                return true;
            }

            var sourcePropertyDefinition = sourceObjectExtension?.GetPropertyOrNull(propertyName);
            var destinationPropertyDefinition = destinationObjectExtension?.GetPropertyOrNull(propertyName);

            if (sourcePropertyDefinition != null)
            {
                if (destinationPropertyDefinition != null)
                {
                    return true;
                }

                return sourcePropertyDefinition.CheckPairDefinitionOnMapping == false;
            }

            return destinationPropertyDefinition != null
                && destinationPropertyDefinition.CheckPairDefinitionOnMapping == false;
        }
    }
}
