using System;

namespace JamKit.DI
{
    /// <summary>
    /// Implicit Services.Get() Attribute for finding services registered in this system's service locator
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
    public class FetchServiceAttribute : Attribute
    {
    }
}
