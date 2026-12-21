using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Mono.Cecil;
using Mono.Cecil.Cil;
using UnityEngine;
using Unity.CompilationPipeline.Common.ILPostProcessing;
using JamKit.Actors;
using JamKit.DI;
using JamKit.DI.CodeGen;

namespace JamKit.CodeGen
{
    public class JamKitILPostProcessor : ILPostProcessor
    {
        public override ILPostProcessor GetInstance()
        {
            return this;
        }

        public override bool WillProcess(ICompiledAssembly compiledAssembly)
        {
            bool nonUnity = !compiledAssembly.Name.StartsWith("Unity");
            bool nonUrpConverters = !compiledAssembly.Name.Contains("PPv2URPConverters");
            bool result = nonUnity && nonUrpConverters;
            if (result)
            {
                ILPPLogger.LogSeparator("Initializing Intermediate Language Weaving (Jam Kit)", '#');
                ILPPLogger.Log($"{compiledAssembly.Name} will be processed");
            }

            return result;
        }

        private void HandleServiceDependencies(ModuleDefinition module)
        {
            var services = module.Types.Where(t =>
                t.Interfaces.Any(i => i.InterfaceType.FullName == typeof(IGameService).FullName) &&
                t.CustomAttributes.Any(a => a.AttributeType.FullName == typeof(FetchServiceAttribute).FullName));
            // TODO: inject depndency service resolution into service
        }

        private void HandleActorServiceDependencies(ModuleDefinition module)
        {
            var actors = module.Types.Where(t =>
                t.Interfaces.Any(i => i.InterfaceType.FullName == typeof(IActor).FullName) &&
                t.CustomAttributes.Any(a => a.AttributeType.FullName == typeof(FetchServiceAttribute).FullName));
            // TODO: inject dependency service resolution into Actor
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private ILPostProcessResult ProcessUnsafe(ICompiledAssembly compiledAssembly)
        {
            DefaultAssemblyResolver resolver = new();
            foreach (var reference in compiledAssembly.References)
            {
                string directoryName = Path.GetDirectoryName(reference);
                if(resolver.GetSearchDirectories().Contains(directoryName))
                    continue;
                resolver.AddSearchDirectory(directoryName);
            }


            var readerParameters = new ReaderParameters { AssemblyResolver = resolver };
            if (compiledAssembly.InMemoryAssembly.PdbData is { Length: > 0 } pdbData)
            {
                readerParameters.ReadSymbols = true;
                readerParameters.SymbolStream = new MemoryStream(pdbData);
                readerParameters.SymbolReaderProvider = new PortablePdbReaderProvider();
            }
            AssemblyDefinition assemblyDefinition = AssemblyDefinition.ReadAssembly(
                new MemoryStream(compiledAssembly.InMemoryAssembly.PeData),
                readerParameters);

            foreach (ModuleDefinition module in assemblyDefinition.Modules)
            {
                if (string.IsNullOrEmpty(module.Name)) continue;
                InjectActorComponentWeaver actorComponentWeaver = new InjectActorComponentWeaver(module);
                actorComponentWeaver.Execute();
                InjectComponentWeaver plainComponentWeaver = new InjectComponentWeaver(module);
                plainComponentWeaver.Execute();
                InputActionWeaver inputActionWeaver = new InputActionWeaver(module);
                inputActionWeaver.Execute();
            }

            using MemoryStream peOutputStream = new ();
            using MemoryStream pdbOutputStream = new ();
            

            WriterParameters writerParameters = new()
            {
                SymbolWriterProvider = new PortablePdbWriterProvider(),
                SymbolStream = pdbOutputStream,
                WriteSymbols = true
            };
            
            assemblyDefinition.Write(peOutputStream, writerParameters);
            return new ILPostProcessResult(new InMemoryAssembly(peOutputStream.ToArray(), pdbOutputStream.ToArray()));
        }

        public override ILPostProcessResult Process(ICompiledAssembly compiledAssembly)
        {
            //return new ILPostProcessResult(compiledAssembly.InMemoryAssembly);
            
            try
            {
                ILPostProcessResult result = ProcessUnsafe(compiledAssembly);
                ILPPLogger.LogSeparator("Intermediate Language Weaving (Jam Kit) Result: Success", '#');
                return result;
            }
            catch (Exception e)
            {
                var st = new StackTrace(e, true);
                var frame = st.GetFrame(0);
                int line = frame?.GetFileLineNumber() ?? -1;
                int character = frame?.GetFileColumnNumber() ?? -1;
                ILPPLogger.Log(e.Message + " ... " + '(' + line + ',' + character + ')' + e.StackTrace);
                ILPostProcessResult result = new ILPostProcessResult(compiledAssembly.InMemoryAssembly);
                ILPPLogger.LogSeparator("Intermediate Language Weaving (Jam Kit) Result: Failure", '#');
                return result;
            }
        }
    }
}
