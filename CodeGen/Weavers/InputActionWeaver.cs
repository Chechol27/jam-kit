using System;
using System.Collections.Generic;
using System.Linq;
using JamKit.Actors;
using JamKit.Actors.Input;
using JamKit.DI.CodeGen;
using Mono.Cecil;
using Mono.Cecil.Cil;
using UnityEngine;
using static JamKit.CodeGen.Utils;
using UnityEngine.InputSystem;

public class InputActionWeaver : CodeWeaver
{
    
    public InputActionWeaver(ModuleDefinition moduleDefinition) : base(moduleDefinition)
    {
        ILPPLogger.Log($"Module: {moduleDefinition.Name}");
        this.targetTypes = moduleDefinition.Types.Where(td => AnyParentIs(td, typeof(ActorComponent)) && td.HasMethods).ToList();
    }
    
    private void Inject(TypeDefinition typeDefinition)
    {
        if (!moduleDefinition.HasAssemblyReferences ||
            moduleDefinition.AssemblyReferences.All(ar => ar.Name != "Unity.InputSystem"))
        {
            ILPPLogger.Log($"{moduleDefinition.Name} doesn't reference assembly Unity.InputSystem... skipping");
            return;
        }
        //First check awake function
        ILPPLogger.Log($"Starting Process for type \"{typeDefinition.FullName}\"");
        ILPPLogger.IndentLevel++;
        var bindMethods = typeDefinition.Methods.Where(m => m.HasCustomAttributes &&
                                                            m.CustomAttributes.Any(attribute =>
                                                                attribute.AttributeType.FullName ==
                                                                typeof(InputActionAttribute).FullName)
        );
        var methodDefinitions = bindMethods as MethodDefinition[] ?? bindMethods.ToArray();
        if (methodDefinitions.Length == 0)
        {
            ILPPLogger.Log("No Injectable Fields found, skipping...");
            ILPPLogger.IndentLevel--;
            return;
        }

        
        MethodReference getActorComponentOpenMethod = FindMethod(typeDefinition, m =>  m.Name == nameof(IActorComponent.GetActorComponent) && m.GenericParameters.Count > 0);
        GenericInstanceMethod getActorComponentGenericMethod = new GenericInstanceMethod(moduleDefinition.ImportReference(getActorComponentOpenMethod));
        
        getActorComponentGenericMethod.GenericArguments.Add(moduleDefinition.ImportReference(typeof(ActorInputListener))); 
        
        
        MethodDefinition awakeMethod;
        if (typeDefinition.Methods.All(m => m.Name != "Awake"))
        {
            ILPPLogger.Log("No \"Awake\" event function found, creating... ");
            var methodAttributes = MethodAttributes.Private | MethodAttributes.HideBySig;
            if (ParentHasOverrideableMethod(typeDefinition, "Awake"))
            {
                ILPPLogger.Log(
                    $"Overrideable \"Awake\" function found in parent ({typeDefinition.BaseType.FullName}), overriding...");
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

        MethodDefinition onDestroyMethod;
        if (!typeDefinition.Methods.Any(m => m.Name == "OnDestroy" && !m.HasParameters))
        {
            ILPPLogger.Log("No \"OnDestroy\" event function found, creating...");
            var methodAttributes = MethodAttributes.Private | MethodAttributes.HideBySig;
            if (ParentHasOverrideableMethod(typeDefinition, "OnDestroy"))
            {
                ILPPLogger.Log(
                    $"Overrideable \"OnDestroy\" function found in parent ({typeDefinition.BaseType.FullName}), overriding..."); 
            }

            onDestroyMethod = new MethodDefinition(
                "OnDestroy",
                methodAttributes,
                moduleDefinition.TypeSystem.Void
            );
            typeDefinition.Methods.Add(onDestroyMethod);
        }
        else
        {
            onDestroyMethod = typeDefinition.Methods.FirstOrDefault(m => m.Name == "OnDestroy" && !m.HasParameters);
        }

        if (onDestroyMethod == null)
        {
            ILPPLogger.Log($"Could not resolve any \"OnDestroy\" methods, skipping...");
            ILPPLogger.IndentLevel--;
            return;
        }

        
        TypeReference actorInputListenerRef = moduleDefinition.ImportReference(typeof(ActorInputListener));
        var registerActionMethodRef = moduleDefinition.ImportReference(actorInputListenerRef.Resolve().Methods
            .First(m => m.Name == nameof(ActorInputListener.RegisterAction)));
        var unregisterActionMethodRef = moduleDefinition.ImportReference(actorInputListenerRef.Resolve().Methods
            .First(m => m.Name == nameof(ActorInputListener.UnregisterAction)));
        
        var genericActionType = registerActionMethodRef.Parameters[1].ParameterType;

        MethodReference closedGenericActionConstructorDef =
            new MethodReference(".ctor", moduleDefinition.TypeSystem.Void, genericActionType)
            {
                HasThis = true,
                ExplicitThis = false,
                CallingConvention = MethodCallingConvention.Default
            };
        closedGenericActionConstructorDef.Parameters.Add(new ParameterDefinition(moduleDefinition.TypeSystem.Object));
        closedGenericActionConstructorDef.Parameters.Add(new ParameterDefinition(moduleDefinition.TypeSystem.IntPtr));
        var importedGenericActionConstructor = moduleDefinition.ImportReference(closedGenericActionConstructorDef);
        ILPPLogger.Log($"Resolved generic constructor: {importedGenericActionConstructor}");
        
        ILPPLogger.IndentLevel++;
        foreach (MethodDefinition inputActionMethod in methodDefinitions.Reverse())
        {
            CustomAttribute metadata =
                inputActionMethod.CustomAttributes.First(at => at.AttributeType.FullName == typeof(InputActionAttribute).FullName);

            string inputActionName =  (string)metadata.ConstructorArguments[0].Value;
            InputRegistrationFlags registrationFlags = (InputRegistrationFlags)metadata.ConstructorArguments[1].Value;
            ILPPLogger.Log($"Processing method \"{inputActionMethod.Name}\":");
            ILPPLogger.IndentLevel++;
            if (inputActionMethod.Parameters.Count != 1 && inputActionMethod.Parameters[0].ParameterType.FullName != typeof(InputAction.CallbackContext).FullName)
            {
                ILPPLogger.Log(
                    $"Method \"{inputActionMethod.DeclaringType.FullName}.{inputActionMethod.Name}\" doesn't match signature requirements \"void InputListenerMethod(InputAction.CallbackContext)\" ... skipping");
                continue;
            }

            ILPPLogger.Log(
                $"Injecting \"this.GetActorComponent<ActorInputListener>.RegisterAction({inputActionName}, {inputActionMethod.Name}, {registrationFlags.ToString()});\"  at the end of Awake ...");
            
            //TODO: RegisterAction and UnregisterAction have an extra parameter of registration flags
            
            var awakeFunctionProcessor = awakeMethod.Body.GetILProcessor();
            List<Instruction> registerActionInstructions = new()
            {
                //Note: Don't ask if actor input listener is present, by design the actor input listener is required,
                //  a null reference exception is expected if prefab is poorly configured.
                //  another Editor-only system will be in charge of checking if dependencies are not met and warn the user
                //  of its absence when creating prefabs
                awakeFunctionProcessor.Create(OpCodes.Ldarg_0),
                awakeFunctionProcessor.Create(OpCodes.Call, getActorComponentGenericMethod),
                awakeFunctionProcessor.Create(OpCodes.Ldstr, inputActionName),
                awakeFunctionProcessor.Create(OpCodes.Ldarg_0),
                awakeFunctionProcessor.Create(OpCodes.Ldftn, inputActionMethod),
                awakeFunctionProcessor.Create(OpCodes.Newobj, importedGenericActionConstructor),
                awakeFunctionProcessor.Create(OpCodes.Ldc_I4_S, (sbyte)(int)registrationFlags),
                awakeFunctionProcessor.Create(OpCodes.Callvirt, registerActionMethodRef)
            };

            if (awakeMethod.Body.Instructions.Count == 0)
            {
                //no ret instruction yet, add it
                registerActionInstructions.Add(awakeFunctionProcessor.Create(OpCodes.Ret));
                foreach (Instruction instruction in registerActionInstructions)
                {
                    awakeFunctionProcessor.Append(instruction);
                }
            }
            else
            {
                var retInstruction = awakeMethod.Body.Instructions.Last(i => i.OpCode == OpCodes.Ret);
                foreach (Instruction instruction in registerActionInstructions)
                {
                    awakeFunctionProcessor.InsertBefore(retInstruction, instruction);
                }
            }
            
            ILPPLogger.Log(
                $"Injecting \"this.GetActorComponent<ActorInputListener>.UnRegisterAction({inputActionName}, {inputActionMethod.Name}, {registrationFlags.ToString()});\"  at the end of OnDestroy ...");
            
            var onDestroyFunctionProcessor = onDestroyMethod.Body.GetILProcessor();
            List<Instruction> unregisterActionInstructions = new()
            {
                //TODO: ActorInputListener will call OnDestroy first, when whole actor is removed, this will result in a null reference exception
                //  check if actor is not null before doing so without null propagation (Unity overrides null on Managed Objects)
                //  a practical justification of this is Actor modules, where new functionality is added by parenting object hierarchies with actor components
                //  that have Input actions
                onDestroyFunctionProcessor.Create(OpCodes.Ldarg_0),
                onDestroyFunctionProcessor.Create(OpCodes.Call, getActorComponentGenericMethod),
                onDestroyFunctionProcessor.Create(OpCodes.Ldstr, inputActionName),
                onDestroyFunctionProcessor.Create(OpCodes.Ldarg_0),
                onDestroyFunctionProcessor.Create(OpCodes.Ldftn, inputActionMethod),
                onDestroyFunctionProcessor.Create(OpCodes.Newobj, importedGenericActionConstructor),
                onDestroyFunctionProcessor.Create(OpCodes.Ldc_I4_S, (sbyte)(int)registrationFlags),
                onDestroyFunctionProcessor.Create(OpCodes.Callvirt, unregisterActionMethodRef)
            };

            if (onDestroyFunctionProcessor.Body.Instructions.Count == 0)
            {
                //no ret instruction yet, add it
                unregisterActionInstructions.Add(onDestroyFunctionProcessor.Create(OpCodes.Ret));
                foreach (Instruction instruction in unregisterActionInstructions)
                {
                    onDestroyFunctionProcessor.Append(instruction);
                }
            }
            else
            {
                var retInstruction = onDestroyMethod.Body.Instructions.Last(i => i.OpCode == OpCodes.Ret);
                foreach (Instruction instruction in unregisterActionInstructions)
                {
                    onDestroyFunctionProcessor.InsertBefore(retInstruction, instruction);
                }
            }
            ILPPLogger.IndentLevel--;
        }
    }
    
    public override void Execute()
    {
        ILPPLogger.LogSeparator("START Implicit Input Actions");

        foreach (TypeDefinition typeDefinition in targetTypes)
        {
            Inject(typeDefinition);
        }
        
        ILPPLogger.LogSeparator("END Implicit Input Actions");
    }
    
}
