using System;

namespace JamKit.DI
{
    /// <summary>
    /// Implicit GetActorComponent fetch decorator for fields that meet the following requirements:
    /// - Field is declared inside a class that inherits from ActorComponent
    /// - Field is an ActorComponent itself
    /// TODO: Roslyn analyzer to enforce these rules
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class FetchActorComponentAttribute : Attribute
    {
        
    }
}