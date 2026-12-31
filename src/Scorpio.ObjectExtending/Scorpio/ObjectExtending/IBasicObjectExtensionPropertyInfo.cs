using System;
using System.Collections.Generic;

namespace Scorpio.ObjectExtending
{
    /// <summary>
    /// Describes an extension property registered for an extensible object type.
    /// </summary>
    public interface IBasicObjectExtensionPropertyInfo
    {
        /// <summary>Gets the property name.</summary>
        string Name { get; }

        /// <summary>Gets the declared property type.</summary>
        Type Type { get; }

        /// <summary>Gets the validation attributes applied to the property.</summary>
        List<Attribute> Attributes { get; }

        
        /// <summary>
        /// Uses as the default value if <see cref="DefaultValueFactory"/> was not set.
        /// </summary>
        
        object DefaultValue { get; set; }

        /// <summary>
        /// Used with the first priority to create the default value for the property.
        /// Uses to the <see cref="DefaultValue"/> if this was not set.
        /// </summary>
        
        Func<object> DefaultValueFactory { get; set; }
    }
}
