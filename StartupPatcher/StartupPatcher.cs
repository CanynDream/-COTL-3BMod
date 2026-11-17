using BepInEx;
using Mono.Cecil;
using Mono.Cecil.Cil;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace BloodyBattleBalance.StartupPatcher
{
    [BepInPlugin(
        "local.cultofthelamb.bloodybattlebalance.startuppatcher",
        "3BMod Startup Patcher",
        "0.2.0")]
    public static class StartupPatcher
    {
        private const string ExpectedAssemblyHash =
            "88272EFD174DBC43F97FBD2F840C626EA64C68CEF0EC7846F8BB4B4705DC30BA";

        public static IEnumerable<string> TargetDLLs
        {
            get
            {
                yield return "Assembly-CSharp.dll";
            }
        }

        public static void Initialize()
        {
        }

        public static void Patch(AssemblyDefinition assembly)
        {
            if (!TryValidateAssemblyHash(assembly))
            {
                return;
            }

            try
            {
                PatchInternal(assembly);
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(
                    "3BMod startup patcher skipped after an error: " +
                    exception);
            }
        }

        private static void PatchInternal(AssemblyDefinition assembly)
        {
            var module = assembly.MainModule;
            var loaderType = module.GetType("LoadMainMenu");
            var transitionType = module.GetType("MMTools.MMTransition");

            var splashStateMachine = loaderType?.NestedTypes.FirstOrDefault(
                type => type.Name.StartsWith("<RunSplashScreens>d__"));
            var moveNext = splashStateMachine?.Methods.FirstOrDefault(
                method => method.Name == "MoveNext");
            var stateField = splashStateMachine?.Fields.FirstOrDefault(
                field => field.Name == "<>1__state");
            var currentField = splashStateMachine?.Fields.FirstOrDefault(
                field => field.Name == "<>2__current");
            var play = transitionType?.Methods.FirstOrDefault(
                method => method.Name == "Play" && method.Parameters.Count == 7);
            var waitConstructor = moveNext?.Body.Instructions
                .Where(instruction => instruction.OpCode == OpCodes.Newobj)
                .Select(instruction => instruction.Operand)
                .OfType<MethodReference>()
                .FirstOrDefault(method =>
                    method.DeclaringType.FullName == "UnityEngine.WaitForSeconds");

            if (moveNext == null ||
                stateField == null ||
                currentField == null ||
                !IsExpectedTransitionPlay(play) ||
                waitConstructor == null ||
                !IsExpectedWaitConstructor(waitConstructor) ||
                stateField.FieldType.MetadataType != MetadataType.Int32 ||
                moveNext.Body.Instructions.Count == 0 ||
                moveNext.Body.Instructions.Last().OpCode != OpCodes.Ret)
            {
                System.Console.Error.WriteLine(
                    "3BMod startup patcher could not resolve its target methods.");
                return;
            }

            var il = moveNext.Body.GetILProcessor();
            moveNext.Body.Instructions.Clear();
            moveNext.Body.ExceptionHandlers.Clear();
            moveNext.Body.Variables.Clear();

            // Wait briefly after LoadMainMenu.Start so resources and the transition
            // system are initialized, then jump straight to the main menu.
            var transitionState = il.Create(OpCodes.Ldarg_0);
            var initialState = il.Create(OpCodes.Ldarg_0);

            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld, stateField);
            il.Emit(OpCodes.Brfalse, initialState);
            il.Emit(OpCodes.Br, transitionState);

            il.Append(initialState);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Stfld, stateField);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldc_R4, 1.5f);
            il.Emit(OpCodes.Newobj, waitConstructor);
            il.Emit(OpCodes.Stfld, currentField);
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Ret);

            il.Append(transitionState);
            il.Emit(OpCodes.Ldc_I4_M1);
            il.Emit(OpCodes.Stfld, stateField);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ldstr, "Main Menu");
            il.Emit(OpCodes.Ldc_R4, 0.35f);
            il.Emit(OpCodes.Ldstr, string.Empty);
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Call, play);
            il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Ret);

            PatchMainMenuEntryInjection(module);

            System.Console.WriteLine(
                "3BMod bypassed startup intros and scheduled the " +
                "test-room main-menu entry.");
        }

        private static void PatchMainMenuEntryInjection(
            ModuleDefinition module)
        {
            var controllerType = module.GetType(
                "Lamb.UI.MainMenu.MainMenuController");
            var startInput = controllerType?.Methods.FirstOrDefault(
                method => method.Name == "StartInput" &&
                    method.Parameters.Count == 0);
            if (startInput == null ||
                startInput.Body == null ||
                startInput.Body.Instructions.Count == 0 ||
                startInput.Body.Instructions.Last().OpCode !=
                    OpCodes.Ret)
            {
                Console.Error.WriteLine(
                    "3BMod startup patcher could not resolve " +
                    "MainMenuController.StartInput for the test-room entry.");
                return;
            }

            var pluginAssembly =
                module.AssemblyReferences.FirstOrDefault(
                    reference =>
                        reference.Name == "BloodyBattleBalance");
            if (pluginAssembly == null)
            {
                pluginAssembly = new AssemblyNameReference(
                    "BloodyBattleBalance",
                    new Version(0, 2, 0, 0));
                module.AssemblyReferences.Add(pluginAssembly);
            }

            var testRoomControllerType = new TypeReference(
                "BloodyBattleBalance.TestRoom",
                "TestRoomController",
                module,
                pluginAssembly);
            var injectMethod = new MethodReference(
                "InjectMainMenuEntry",
                module.TypeSystem.Void,
                testRoomControllerType)
            {
                HasThis = false
            };

            var il = startInput.Body.GetILProcessor();
            il.InsertBefore(
                startInput.Body.Instructions.Last(),
                il.Create(OpCodes.Call, injectMethod));
        }

        private static bool TryValidateAssemblyHash(
            AssemblyDefinition assembly)
        {
            try
            {
                var assemblyPath = assembly.MainModule.FileName;
                if (string.IsNullOrEmpty(assemblyPath) ||
                    !File.Exists(assemblyPath))
                {
                    Console.Error.WriteLine(
                        "3BMod startup patcher could not locate " +
                        "Assembly-CSharp.dll; the patch was skipped.");
                    return false;
                }

                using (var sha256 = SHA256.Create())
                using (var stream = File.OpenRead(assemblyPath))
                {
                    var actual = BitConverter
                        .ToString(sha256.ComputeHash(stream))
                        .Replace("-", string.Empty);
                    if (!string.Equals(
                            actual,
                            ExpectedAssemblyHash,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        Console.Error.WriteLine(
                            "3BMod startup patcher found an unsupported " +
                            $"Assembly-CSharp.dll ({actual}); the patch was " +
                            "skipped so the game can continue with its native " +
                            "startup flow.");
                        return false;
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(
                    "3BMod startup patcher could not validate " +
                    $"Assembly-CSharp.dll: {exception}");
                return false;
            }
        }

        private static bool IsExpectedTransitionPlay(
            MethodReference method)
        {
            if (method == null || method.Parameters.Count != 7)
            {
                return false;
            }

            return method.Parameters[0].ParameterType.FullName ==
                       "MMTools.MMTransition/TransitionType" &&
                method.Parameters[1].ParameterType.FullName ==
                    "MMTools.MMTransition/Effect" &&
                method.Parameters[2].ParameterType.FullName ==
                    "System.String" &&
                method.Parameters[3].ParameterType.FullName ==
                    "System.Single" &&
                method.Parameters[4].ParameterType.FullName ==
                    "System.String" &&
                method.Parameters[5].ParameterType.FullName ==
                    "System.Action" &&
                method.Parameters[6].ParameterType.FullName ==
                    "System.Action";
        }

        private static bool IsExpectedWaitConstructor(
            MethodReference method)
        {
            return method != null &&
                method.DeclaringType.FullName ==
                    "UnityEngine.WaitForSeconds" &&
                method.Parameters.Count == 1 &&
                method.Parameters[0].ParameterType.FullName ==
                    "System.Single";
        }

    }
}
