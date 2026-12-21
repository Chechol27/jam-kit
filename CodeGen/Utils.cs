using System;
using System.Linq;
using JetBrains.Annotations;
using Mono.Cecil;
using UnityEngine;

namespace JamKit.CodeGen
{
    public static class Utils
    {
        public static bool AnyParentImplementsInterface(TypeDefinition typeDefinition, Type interfaceType)
        {
            TypeDefinition currentType = typeDefinition;
            while (currentType != null)
            {
                bool hasInterfaces = currentType.HasInterfaces;
                bool implementsIActorComponent =
                    currentType.Interfaces.Any(i => i.InterfaceType.FullName == interfaceType.FullName);
                if (hasInterfaces && implementsIActorComponent)
                    return true;
                currentType = currentType.BaseType?.Resolve();
            }

            return false;
        }
        
        public static bool ParentHasOverrideableMethod(TypeDefinition typeDefinition, string methodName, Func<MethodDefinition, bool> query = null)
        {
            var baseType = typeDefinition.BaseType.Resolve();
            return baseType.Methods.Any(m =>
            {
                bool nameEquals = m.Name == methodName;
                bool isOverrideable = (m.IsVirtual || m.IsAbstract);
                bool queryPass = true;
                if (query != null)
                {
                    queryPass = query(m);
                }

                return nameEquals && isOverrideable && queryPass;
            });
        }
        
        public static bool AnyParentIs(TypeDefinition typeDefinition, Type parentType)
        {
            TypeDefinition currentType = typeDefinition;
            while (currentType != null)
            {
                if (currentType.FullName == parentType.FullName) return true;
                currentType = currentType.BaseType?.Resolve();
            }

            return false;
        }
        
        [CanBeNull]
        public static MethodReference FindMethod(TypeDefinition typeDefinition, Func<MethodDefinition, bool> predicate)
        {
            TypeDefinition currentType = typeDefinition;
            while (currentType != null)
            {
                if (currentType.HasMethods)
                {
                    MethodReference reference = currentType.Methods.FirstOrDefault(predicate);
                    if (reference != null) return reference;
                }

                currentType = currentType.BaseType?.Resolve();
            }
            return null;
        }

        [CanBeNull]
        public static PropertyReference FindProperty(TypeDefinition typeDefinition,
            Func<PropertyDefinition, bool> predicate)
        {
            TypeDefinition currentType = typeDefinition;
            while (currentType != null)
            {
                if (currentType.HasMethods)
                {
                    PropertyReference reference = currentType.Properties.FirstOrDefault(predicate);
                    if (reference != null) return reference;
                }

                currentType = currentType.BaseType?.Resolve();
            }
            return null;
        }
    }
}
