using System;
using System.Collections.Generic;
using System.Reflection;

namespace Scorpio.ObjectExtending
{
    /// <summary>
    /// Describes a dynamically available property registered on an extension object.
    /// </summary>
    public class ObjectExtensionPropertyInfo : IBasicObjectExtensionPropertyInfo
    {
        /// <summary>
        /// Gets the object extension that owns this property.
        /// </summary>
        public ObjectExtensionInfo ObjectExtension { get; }

        /// <summary>
        /// Gets the property name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the declared property type.
        /// </summary>
        public Type Type { get; }

        /// <summary>
        /// Gets the validation attributes applied to the property.
        /// </summary>
        public List<Attribute> Attributes { get; }

        /// <summary>
        /// Gets or sets whether mapping requires a matching explicit definition on the other side.
        /// <see langword="null"/> uses the mapping method's default rule; <see langword="false"/> allows mapping without the peer definition;
        /// <see langword="true"/> requires it.
        /// </summary>
        public bool? CheckPairDefinitionOnMapping { get; set; }

        /// <summary>
        /// Gets a dictionary for integration-specific property configuration.
        /// </summary>
        public Dictionary<object, object> Configuration { get; }

        /// <summary>
        /// Gets or sets the default value used when <see cref="DefaultValueFactory"/> is not set.
        /// </summary>
        public object DefaultValue { get; set; }

        /// <summary>
        /// Gets or sets a factory with priority over <see cref="DefaultValue"/> when the property is initialized.
        /// </summary>
        public Func<object> DefaultValueFactory { get; set; }

        /// <summary>
        /// Initializes a property definition.
        /// </summary>
        /// <param name="objectExtension">The owning object extension.</param>
        /// <param name="type">The declared property type.</param>
        /// <param name="name">The property name.</param>
        /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
        public ObjectExtensionPropertyInfo(
            ObjectExtensionInfo objectExtension,
            Type type,
            string name)
        {
            ObjectExtension = Check.NotNull(objectExtension, nameof(objectExtension));
            Type = Check.NotNull(type, nameof(type));
            Name = Check.NotNull(name, nameof(name));

            Configuration = new Dictionary<object, object>();
            Attributes = new List<Attribute>();
            Attributes.AddRange(ExtensionPropertyHelper.GetDefaultAttributes(Type));
            DefaultValue = TypeHelper.GetDefaultValue(Type);
        }

        /// <summary>
        /// Creates the current default value, preferring <see cref="DefaultValueFactory"/> and then <see cref="DefaultValue"/>.
        /// </summary>
        /// <returns>The converted default value for <see cref="Type"/>.</returns>
        public object GetDefaultValue()
        {
            return ExtensionPropertyHelper.GetDefaultValue(Type, DefaultValueFactory, DefaultValue);
        }
    }
}
