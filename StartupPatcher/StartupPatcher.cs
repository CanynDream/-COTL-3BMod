using BepInEx;
using Mono.Cecil;
using Mono.Cecil.Cil;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BloodyBattleBalance.StartupPatcher
{
    [BepInPlugin(
        "local.cultofthelamb.bloodybattlebalance.startuppatcher",
        "3BMod Startup Patcher",
        "0.1.0")]
    public static class StartupPatcher
    {
        public static Action StartTestRoomCallback;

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
                play == null ||
                waitConstructor == null)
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

            PatchMainMenuInitialization(module);

            System.Console.WriteLine(
                "3BMod bypassed startup intros and patched main-menu initialization.");
        }

        private static void PatchMainMenuInitialization(ModuleDefinition module)
        {
            var controllerType = module.GetType("Lamb.UI.MainMenu.MainMenuController");

            var startInput = controllerType?.Methods.FirstOrDefault(
                method => method.Name == "StartInput");
            if (startInput == null)
            {
                System.Console.Error.WriteLine(
                    "3BMod startup patcher could not resolve the main-menu StartInput method.");
                return;
            }

            var il = startInput.Body.GetILProcessor();
            var returnInstruction = startInput.Body.Instructions.Last();

            var pluginAssembly = module.AssemblyReferences.FirstOrDefault(
                reference => reference.Name == "BloodyBattleBalance");
            if (pluginAssembly == null)
            {
                pluginAssembly = new AssemblyNameReference(
                    "BloodyBattleBalance",
                    new Version(0, 1, 0, 0));
                module.AssemblyReferences.Add(pluginAssembly);
            }

            var testRoomControllerType = new TypeReference(
                "BloodyBattleBalance.TestRoom",
                "TestRoomController",
                module,
                pluginAssembly);
            var injectMainMenuButton = new MethodReference(
                "InjectMainMenuButton",
                module.TypeSystem.Void,
                testRoomControllerType)
            {
                HasThis = false
            };

            var patcherAssembly = module.AssemblyReferences.FirstOrDefault(
                reference => reference.Name == "3BMod.StartupPatcher");
            if (patcherAssembly == null)
            {
                patcherAssembly = new AssemblyNameReference(
                    "3BMod.StartupPatcher",
                    new Version(0, 1, 0, 0));
                module.AssemblyReferences.Add(patcherAssembly);
            }

            var patcherType = new TypeReference(
                "BloodyBattleBalance.StartupPatcher",
                "StartupPatcher",
                module,
                patcherAssembly);
            var addTestRoomButton = new MethodReference(
                "AddTestRoomButton",
                module.TypeSystem.Void,
                patcherType)
            {
                HasThis = false
            };

            var mainMenuInstructions = new[]
            {
                il.Create(OpCodes.Call, injectMainMenuButton),
                il.Create(OpCodes.Call, addTestRoomButton)
            };

            foreach (var instruction in mainMenuInstructions)
            {
                il.InsertBefore(returnInstruction, instruction);
            }
        }

        public static void AddTestRoomButton()
        {
            const string buttonName = "3BMod Test Room";
            try
            {
                var uiController = UnityEngine.Object.FindObjectOfType<Lamb.UI.MainMenu.UIMainMenuController>();
                var mainMenu = uiController != null ? uiController.MainMenu : null;
                if (mainMenu == null)
                {
                    Console.Error.WriteLine("3BMod could not find UIMainMenuController for the test-room button.");
                    return;
                }

                var existing = mainMenu.transform
                    .GetComponentsInChildren<Button>(true)
                    .FirstOrDefault(button => button.gameObject.name == buttonName);
                if (existing != null)
                {
                    return;
                }

                var achievements = AccessPrivateField<Button>(mainMenu, "_achievementsButton");
                var quit = AccessPrivateField<Button>(mainMenu, "_quitButton");
                var template = achievements != null ? achievements : quit;
                if (template == null)
                {
                    Console.Error.WriteLine("3BMod could not find a main-menu button template.");
                    return;
                }

                var clone = UnityEngine.Object.Instantiate(
                    template.gameObject,
                    template.transform.parent,
                    false);
                clone.name = buttonName;
                clone.SetActive(false);
                clone.transform.SetSiblingIndex(
                    quit != null ? quit.transform.GetSiblingIndex() : template.transform.GetSiblingIndex() + 1);

                var clonedAlert = clone.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(transform => transform.name == "Alert");
                if (clonedAlert != null)
                {
                    clonedAlert.gameObject.SetActive(false);
                }

                foreach (var component in clone.GetComponentsInChildren<Component>(true))
                {
                    if (component == null)
                    {
                        continue;
                    }

                    var typeName = component.GetType().FullName ?? string.Empty;
                    if (typeName == "I2.Loc.Localize" ||
                        typeName.StartsWith("I2.Loc.LocalizeTarget", StringComparison.Ordinal))
                    {
                        UnityEngine.Object.Destroy(component);
                    }
                }

                var button = clone.GetComponent<Button>();
                var label = clone.GetComponentInChildren<TMP_Text>(true);
                if (button == null || label == null)
                {
                    UnityEngine.Object.Destroy(clone);
                    Console.Error.WriteLine("3BMod cloned button is missing UI components.");
                    return;
                }

                label.text = "测试房间";
                button.onClick = new Button.ButtonClickedEvent();

                button.onClick.AddListener(
                    new UnityEngine.Events.UnityAction(OnTestRoomButtonClicked));

                var nativeButton = button as MMButton;
                if (nativeButton != null)
                {
                    nativeButton.Confirmable = true;
                }
                button.interactable = true;

                var navigation = button.navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnUp = achievements;
                navigation.selectOnDown = quit;
                navigation.selectOnLeft = null;
                navigation.selectOnRight = null;
                button.navigation = navigation;

                if (achievements != null)
                {
                    var achievementsNavigation = achievements.navigation;
                    achievementsNavigation.selectOnDown = button;
                    achievements.navigation = achievementsNavigation;
                }

                if (quit != null)
                {
                    var quitNavigation = quit.navigation;
                    quitNavigation.selectOnUp = button;
                    quit.navigation = quitNavigation;
                }

                clone.SetActive(true);

                if (template.transform.parent is RectTransform parentRect)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
                }

            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"3BMod failed to add the test-room button: {exception}");
            }
        }

        public static void OnTestRoomButtonClicked()
        {
            if (StartTestRoomCallback != null)
            {
                StartTestRoomCallback();
                return;
            }

            try
            {
                var pluginPath = Path.Combine(
                    BepInEx.Paths.PluginPath,
                    "3BMod",
                    "BloodyBattleBalance.dll");
                var controllerType = Assembly.LoadFrom(pluginPath)
                    .GetType("BloodyBattleBalance.TestRoom.TestRoomController", false);
                var startMethod = controllerType?.GetMethod(
                    "StartSession",
                    BindingFlags.Public | BindingFlags.Static);
                if (startMethod == null)
                {
                    Console.Error.WriteLine("3BMod test-room controller is not available.");
                    return;
                }

                startMethod.Invoke(null, null);
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"3BMod test-room button failed: {exception}");
            }
        }

        private static T AccessPrivateField<T>(object instance, string fieldName)
            where T : class
        {
            return instance.GetType()
                .GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(instance) as T;
        }

    }
}
