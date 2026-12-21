using System.Collections.Generic;
using System.Linq;
using JamKit.Actors;
using JamKit.DI;
using JamKit.DI.CodeGen;
using Mono.Cecil;
using Mono.Cecil.Cil;
using UnityEngine;

public class InjectActorComponentWeaver
{
    private List<TypeDefinition> targetTypes;
    private ModuleDefinition moduleDefinition;
    private string GetActorComponentName => nameof(IActorComponent.GetActorComponent);

    private bool AnyParentImplementsIActorComponentInterface(TypeDefinition typeDefinition)
    {
        TypeDefinition currentType = typeDefinition;
        while (currentType != null)
        {
            bool hasInterfaces = currentType.HasInterfaces;
            bool implementsIActorComponent =
                currentType.Interfaces.Any(i => i.InterfaceType.FullName == typeof(IActorComponent).FullName);
            if (hasInterfaces && implementsIActorComponent)
                return true;
            currentType = currentType.BaseType?.Resolve();
        }

        return false;
    }

    private bool ParentHasOverrideableAwakeMethod(TypeDefinition typeDefinition)
    {
        var baseType = typeDefinition.BaseType.Resolve();
        return baseType.Methods.Any(m => m.Name == "Awake" && !m.HasParameters && (m.IsVirtual || m.IsAbstract));
    }
    
    public InjectActorComponentWeaver(ModuleDefinition moduleDefinition)
    {
        this.moduleDefinition = moduleDefinition;
        targetTypes = moduleDefinition.Types.Where(t =>
            t.IsClass &&
            AnyParentImplementsIActorComponentInterface(t)
        ).ToList();
    }

    private MethodReference FindGetActorComponentMethod(TypeDefinition targetType)
    {
        TypeDefinition currentType = targetType;
        while (currentType != null)
        {
            if (currentType.HasMethods)
            {
                MethodReference reference = currentType.Methods.FirstOrDefault(m => m.Name == GetActorComponentName);
                if (reference != null) return reference;
            }

            currentType = currentType.BaseType?.Resolve();
        }
        return null;
    }

    private void Inject(TypeDefinition typeDefinition)
    {
        ILPPLogger.Log($"Starting Process for type \"{typeDefinition.FullName}\"");
        ILPPLogger.IndentLevel ++;
        var injectFields = typeDefinition.Fields.Where(f => f.HasCustomAttributes &&
                                                           f.CustomAttributes.Any(attribute =>
                                                               attribute.AttributeType.FullName ==
                                                               typeof(FetchActorComponentAttribute).FullName)
        );
        var fieldDefinitions = injectFields as FieldDefinition[] ?? injectFields.ToArray();
        if (fieldDefinitions.Length == 0)
        {
            ILPPLogger.Log("No Injectable Fields found, skipping...");
            ILPPLogger.IndentLevel--;
            return;
        }

        MethodReference injectOpenMethod = FindGetActorComponentMethod(typeDefinition);
        if (injectOpenMethod == null)
        {
            ILPPLogger.Log(
                $"No \"{GetActorComponentName}\" method found anywhere up the inheritance chain, Skipping...");
            ILPPLogger.IndentLevel--;
            return;
        }
        ILPPLogger.Log($"Found Inject Actor Component Method!");
        
        MethodDefinition awakeMethod;
            
        if (typeDefinition.Methods.All(m => m.Name != "Awake"))
        {
            ILPPLogger.Log("No \"Awake\" event function found, creating... ");
            var methodAttributes = MethodAttributes.Private | MethodAttributes.HideBySig;
            if (ParentHasOverrideableAwakeMethod(typeDefinition))
            {
                ILPPLogger.Log($"Overrideable \"Awake\" function found in parent ({typeDefinition.BaseType.FullName}), overriding...");
                methodAttributes |= MethodAttributes.Virtual;
            }
                
            awakeMethod = new MethodDefinition(
                "Awake",
                methodAttributes,
                moduleDefinition.TypeSystem.Void
            );
            typeDefinition.Methods.Add(awakeMethod);
        }
        else
        {
            awakeMethod = typeDefinition.Methods.FirstOrDefault(m => m.Name == "Awake");
        }
        
        if (awakeMethod == null)
        {
            ILPPLogger.Log($"Could not resolve any \"Awake\" methods, skipping...");
            ILPPLogger.IndentLevel--;
            return;
        }
        
        ILPPLogger.IndentLevel++;
        foreach (FieldDefinition field in fieldDefinitions.Reverse())
        {
            ILPPLogger.Log($"Processing field \"{field.Name}\" : {field.FieldType.Resolve().FullName}:");
            ILPPLogger.IndentLevel++;
            if(!AnyParentImplementsIActorComponentInterface(field.FieldType.Resolve()))
            {
                ILPPLogger.Log(
                    $"Field \"{field.DeclaringType.FullName}.{field.Name}\" ({field.FieldType.Resolve().FullName}) requires to implement interface \"{nameof(IActorComponent)}\" in order to be discovered by actor, skipping this field...");
                continue;
            }
            
            GenericInstanceMethod injectGenericMethod = new GenericInstanceMethod(moduleDefinition.ImportReference(injectOpenMethod));
            injectGenericMethod.GenericArguments.Add(field.FieldType);
            
            ILPPLogger.Log($"Injecting \"this.{field.Name} = GetActorComponent<{field.FieldType.Resolve().Name}>();\" ...");
            var processor = awakeMethod.Body.GetILProcessor();
            var thisForField = processor.Create(OpCodes.Ldarg_0);
            var thisForCall = processor.Create(OpCodes.Ldarg_0);
            var setField = processor.Create(OpCodes.Stfld, field);
            var call = processor.Create(OpCodes.Callvirt, injectGenericMethod);
            var firstInstruction = awakeMethod.Body.Instructions[0];
            processor.InsertBefore(firstInstruction, thisForField);
            processor.InsertBefore(firstInstruction, thisForCall);
            processor.InsertBefore(firstInstruction, call);
            processor.InsertBefore(firstInstruction, setField);
            ILPPLogger.IndentLevel--;
        }

        ILPPLogger.IndentLevel -= 2;
    }
    
    
    public void Execute()
    {
        ILPPLogger.LogSeparator("START Auto GetActorComponent<T>()");
        foreach (TypeDefinition typeDefinition in targetTypes)
        {
            Inject(typeDefinition);
        }
        ILPPLogger.LogSeparator("END Auto GetActorComponent<T>()");
    }
    
}
