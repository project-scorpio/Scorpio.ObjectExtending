using Scorpio.Data;

namespace Scorpio.ObjectExtending
{
    /// <summary>
    /// Provides object-oriented entry points for extra-property mapping.
    /// </summary>
    public static class HasExtraPropertiesObjectExtendingExtensions
    {
        /// <summary>
        /// Copies extra properties from <paramref name="source"/> to <paramref name="destination"/> according to the registered definitions.
        /// <see cref="ObjectExtensionManager.Instance"/> supplies the definitions.
        /// </summary>
        /// <typeparam name="TSource">The source object type.</typeparam>
        /// <typeparam name="TDestination">The destination object type.</typeparam>
        /// <param name="source">The object whose properties are copied.</param>
        /// <param name="destination">The object that receives the properties.</param>
        /// <param name="definitionChecks">Controls which registered definitions allow a property to be mapped.</param>
        /// <param name="ignoredProperties">Property names to skip, or <see langword="null"/>.</param>
        /// <exception cref="System.ArgumentNullException"><paramref name="source"/> or <paramref name="destination"/> is <see langword="null"/>.</exception>
        public static void MapExtraPropertiesTo<TSource, TDestination>(
            this TSource source,
            TDestination destination,
            MappingPropertyDefinitionChecks? definitionChecks = null,
            string[] ignoredProperties = null)
            where TSource : IHasExtraProperties
            where TDestination : IHasExtraProperties
        {
            ExtensibleObjectMapper.MapExtraPropertiesTo(
                source,
                destination,
                definitionChecks,
                ignoredProperties);
        }
    }
}
