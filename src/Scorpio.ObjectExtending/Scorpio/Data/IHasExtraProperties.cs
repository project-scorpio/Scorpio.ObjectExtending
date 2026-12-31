namespace Scorpio.Data
{
    /// <summary>
    /// Marks an object that can carry dynamically named extra properties.
    /// </summary>
    public interface IHasExtraProperties
    {
        /// <summary>
        /// Gets the dictionary that stores the object's extra properties.
        /// </summary>
        ExtraPropertyDictionary ExtraProperties { get; }
    }
}
