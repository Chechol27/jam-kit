using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using JamKit.Actors;
using JetBrains.Annotations;
using Mono.Cecil;
using UnityEngine;

public abstract class CodeWeaver
{
    protected ModuleDefinition moduleDefinition;
    protected List<TypeDefinition> targetTypes;

    public CodeWeaver(ModuleDefinition moduleDefinition)
    {
        this.moduleDefinition = moduleDefinition;
    }
    //
    // protected bool AnyParentImplementsInterface(TypeDefinition typeDefinition, Type interfaceType)
    // {
    //     TypeDefinition currentType = typeDefinition;
    //     while (currentType != null)
    //     {
    //         bool hasInterfaces = currentType.HasInterfaces;
    //         bool implementsIActorComponent =
    //             currentType.Interfaces.Any(i => i.InterfaceType.FullName == interfaceType.FullName);
    //         if (hasInterfaces && implementsIActorComponent)
    //             return true;
    //         currentType = currentType.BaseType?.Resolve();
    //     }
    //
    //     return false;
    // }
    //
    // protected bool ParentHasOverrideableMethod(TypeDefinition typeDefinition, string methodName)
    // {
    //     var baseType = typeDefinition.BaseType.Resolve();
    //     return baseType.Methods.Any(m => m.Name == methodName && 
    //                                      m.HasParameters && 
    //                                      (m.IsVirtual || m.IsAbstract));
    // }
    //
    // protected bool AnyParentIs(TypeDefinition typeDefinition, Type parentType)
    // {
    //     TypeDefinition currentType = typeDefinition;
    //     while (currentType != null)
    //     {
    //         if (currentType.FullName == parentType.FullName) return true;
    //         currentType = currentType.BaseType?.Resolve();
    //     }
    //
    //     return false;
    // }
    //
    // [CanBeNull]
    // protected MethodReference FindMethod(TypeDefinition typeDefinition, Func<MethodDefinition, bool> predicate)
    // {
    //     TypeDefinition currentType = typeDefinition;
    //     while (currentType != null)
    //     {
    //         if (currentType.HasMethods)
    //         {
    //             MethodReference reference = currentType.Methods.FirstOrDefault(predicate);
    //             if (reference != null) return reference;
    //         }
    //
    //         currentType = currentType.BaseType?.Resolve();
    //     }
    //     return null;
    // }

    public abstract void Execute();
}
