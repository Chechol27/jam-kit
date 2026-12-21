using System;
using UnityEngine;

namespace JamKit.DI
{
    /// <summary>
    /// Implicit GetComponent decorator for fields that meet the following requirements:
    /// - Field is declared inside a class that inherits from UnityEngine.MonoBehaviour
    /// - Field inherits from UnityEngine.Component
    /// TODO: Roslyn analyzer to enforce these rules
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    public class FetchComponentAttribute : Attribute
    {
        
    }
}
