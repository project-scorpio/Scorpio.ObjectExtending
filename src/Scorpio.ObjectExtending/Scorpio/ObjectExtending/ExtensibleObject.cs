using System;
using Scorpio.Data;
using Scorpio.DynamicProxy;

namespace Scorpio.ObjectExtending
{
    /// <summary>
    /// Base class for objects that receive registered extension properties.
    /// </summary>
    [Serializable]
    public class ExtensibleObject : IHasExtraProperties
    {
        /// <summary>
        /// Gets the dictionary that stores dynamic and registered properties.
        /// </summary>
        public ExtraPropertyDictionary ExtraProperties { get; protected set; }

        /// <summary>
        /// Initializes an extensible object and populates registered default values.
        /// </summary>
        public ExtensibleObject()
            : this(true)
        {
        }

        /// <summary>
        /// Initializes an extensible object.
        /// </summary>
        /// <param name="setDefaultsForExtraProperties">
        /// <see langword="true"/> to populate defaults registered for the runtime type; otherwise, leave the dictionary empty.
        /// </param>
        public ExtensibleObject(bool setDefaultsForExtraProperties)
        {
            ExtraProperties = new ExtraPropertyDictionary();

            if (setDefaultsForExtraProperties)
            {
                this.SetDefaultsForExtraProperties(ProxyHelper.UnProxy(this).GetType());
            }
        }
    }
}
