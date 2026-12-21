using System.Linq;
using JamKit.DI;
using JamKit.DI.CodeGen;
using Mono.Cecil;
using Mono.Cecil.Cil;
using UnityEngine;
using static JamKit.CodeGen.Utils;

public class InjectComponentWeaver : CodeWeaver
{
    public InjectComponentWeaver(ModuleDefinition moduleDefinition) : base(moduleDefinition)
    {
        this.targetTypes = moduleDefinition.Types
            .Where(td => td.IsClass && AnyParentIs(td, typeof(MonoBehaviour))).ToList();
    }

    public override void Execute()
    {
        ILPPLogger.LogSeparator("START Auto GetComponent<T>()");
        string getComponentName = nameof(MonoBehaviour.GetComponent);
        foreach (TypeDefinition typeDefinition in targetTypes)
        {
            //TODO: add ret if awake is newly constructed
            ILPPLogger.Log($"Starting Process for type \"{typeDefinition.FullName}\"");
            ILPPLogger.IndentLevel++;
            var injectFields = typeDefinition.Fields.Where(f => f.HasCustomAttributes &&
                                                                f.CustomAttributes.Any(attribute =>
                                                                    attribute.AttributeType.FullName ==
                                                                    typeof(FetchComponentAttribute).FullName)
            );
            var fieldDefinitions = injectFields as FieldDefinition[] ?? injectFields.ToArray();
            if (fieldDefinitions.Length == 0)
            {
                ILPPLogger.Log("No Injectable Fields found, skipping...");
                ILPPLogger.IndentLevel--;
                continue;
            }

            MethodReference fetchOpenMethod = FindMethod(typeDefinition, m =>  m.Name == "GetComponent" && m.GenericParameters.Count > 0);
            ILPPLogger.Log($"FetchOpenMethod: {fetchOpenMethod.FullName}");
            if (fetchOpenMethod == null)
            {
                ILPPLogger.Log(
                    $"No \"{getComponentName}\" method found anywhere up the inheritance chain, Skipping...");
                ILPPLogger.IndentLevel--;
                continue;
            }

            ILPPLogger.Log($"Found GetComponent Method!");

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
                continue;
            }

            ILPPLogger.IndentLevel++;
            foreach (FieldDefinition field in fieldDefinitions.Reverse())
            {
                ILPPLogger.Log($"Processing field \"{field.Name}\" : {field.FieldType.Resolve().FullName}:");
                ILPPLogger.IndentLevel++;
                if (!AnyParentIs(field.FieldType.Resolve(), typeof(Component)))
                {
                    ILPPLogger.Log(
                        $"Field \"{field.DeclaringType.FullName}.{field.Name}\" ({field.FieldType.Resolve().FullName}) requires to inherit from \"{nameof(Component)}\" in order to be discovered by GetComponent<T>, skipping this field...");
                    continue;
                }

                GenericInstanceMethod fetchGenericMethod =
                    new GenericInstanceMethod(moduleDefinition.ImportReference(fetchOpenMethod));
                fetchGenericMethod.GenericArguments.Add(moduleDefinition.ImportReference(field.FieldType));

                ILPPLogger.Log(
                    $"Injecting \"this.{field.Name} = GetComponent<{field.FieldType.Resolve().Name}>();\" ...");
                var processor = awakeMethod.Body.GetILProcessor();
                var thisForField = processor.Create(OpCodes.Ldarg_0);
                var thisForCall = processor.Create(OpCodes.Ldarg_0);
                var setField = processor.Create(OpCodes.Stfld, field);
                var call = processor.Create(OpCodes.Callvirt, fetchGenericMethod);
                var firstInstruction = awakeMethod.Body.Instructions[0];
                processor.InsertBefore(firstInstruction, thisForField);
                processor.InsertBefore(firstInstruction, thisForCall);
                processor.InsertBefore(firstInstruction, call);
                processor.InsertBefore(firstInstruction, setField);
                ILPPLogger.IndentLevel--;
            }
        }

        ILPPLogger.IndentLevel -= 2;
        ILPPLogger.LogSeparator("END Auto GetComponent<T>()");
    }
}
