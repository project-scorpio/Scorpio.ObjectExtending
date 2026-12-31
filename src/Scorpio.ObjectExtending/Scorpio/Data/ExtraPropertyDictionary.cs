using System;
using System.Collections.Generic;

namespace Scorpio.Data
{
    /// <summary>
    /// Stores dynamic properties associated with an object.
    /// </summary>
    [Serializable]
    public class ExtraPropertyDictionary : Dictionary<string, object>
    {
        /// <summary>
        /// Initializes an empty property dictionary.
        /// </summary>
        public ExtraPropertyDictionary()
        {
        }

        /// <summary>
        /// Initializes a property dictionary with the entries of another dictionary.
        /// </summary>
        /// <param name="dictionary">The dictionary whose entries are copied.</param>
        /// <exception cref="ArgumentNullException"><paramref name="dictionary"/> is <see langword="null"/>.</exception>
        public ExtraPropertyDictionary(IDictionary<string, object> dictionary)
            : base(dictionary)
        {
        }
    }
}
