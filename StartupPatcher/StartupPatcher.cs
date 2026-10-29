using BepInEx;
using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Collections.Generic;
using System.Linq;

namespace BloodyBattleBalance.StartupPatcher
{
    [BepInPlugin(
        "local.cultofthelamb.bloodybattlebalance.startuppatcher",
        "3BMod Startup Patcher",
        "0.0.1")]
    public static class StartupPatcher
    {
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

            PatchWelcomePopup(module);

            System.Console.WriteLine(
                "3BMod bypassed startup intros and queued the post-input welcome popup.");
        }

        private static void PatchWelcomePopup(ModuleDefinition module)
        {
            var controllerType = module.GetType("Lamb.UI.MainMenu.MainMenuController");
            var uiManagerType = module.GetType("Lamb.UI.UIManager");
            var confirmationType = module.GetType("src.UI.UIMenuConfirmationWindow");
            var menuBaseType = module.GetType("Lamb.UI.UIMenuBase");
            var mainMenuType = module.GetType("Lamb.UI.MainMenu.MainMenu");

            var startInput = controllerType?.Methods.FirstOrDefault(
                method => method.Name == "StartInput");
            var templateGetter = uiManagerType?.Methods.FirstOrDefault(
                method => method.Name == "get_ConfirmationWindowTemplate");
            var configure = confirmationType?.Methods.FirstOrDefault(
                method => method.Name == "Configure" && method.Parameters.Count == 3);
            var show = menuBaseType?.Methods.FirstOrDefault(
                method => method.Name == "Show" &&
                          method.Parameters.Count == 1 &&
                          method.Parameters[0].ParameterType.FullName == "System.Boolean");

            var referenceMethod = mainMenuType?.Methods.FirstOrDefault(
                method => method.Name == "OnShowCompleted");
            var instanceGetter = referenceMethod?.Body.Instructions
                .Select(instruction => instruction.Operand)
                .OfType<MethodReference>()
                .FirstOrDefault(method =>
                    method.Name == "get_Instance" &&
                    method.DeclaringType.FullName.Contains("UIManager"));
            var instantiate = referenceMethod?.Body.Instructions
                .Select(instruction => instruction.Operand)
                .OfType<GenericInstanceMethod>()
                .FirstOrDefault(method => method.Name == "Instantiate");

            if (startInput == null ||
                templateGetter == null ||
                configure == null ||
                show == null ||
                instanceGetter == null ||
                instantiate == null)
            {
                System.Console.Error.WriteLine(
                    "3BMod startup patcher could not resolve the welcome popup methods.");
                return;
            }

            var il = startInput.Body.GetILProcessor();
            var returnInstruction = startInput.Body.Instructions.Last();
            var popupInstructions = new[]
            {
                il.Create(OpCodes.Call, instanceGetter),
                il.Create(OpCodes.Callvirt, templateGetter),
                il.Create(OpCodes.Call, instantiate),
                il.Create(OpCodes.Dup),
                il.Create(OpCodes.Ldstr, "3BMod  /  策划验收"),
                il.Create(
                    OpCodes.Ldstr,
                    "策划大人，开发环境已经就位。\n\n" +
                    "我是大肥鱼，血管已接通，规则已咬开。\n" +
                    "敌人正在磨牙，新武器也准备好了第一口惊喜。\n\n" +
                    "BepInEx：已接管血管    Harmony：已咬开规则\n" +
                    "开发环境：活体运行中    危险等级：等策划签字\n\n" +
                    "\"平衡是谎言，鱼是唯一的真理。\"\n" +
                    "—— 大肥鱼，负责挨刀与报信"),
                il.Create(OpCodes.Ldc_I4_1),
                il.Create(OpCodes.Callvirt, configure),
                il.Create(OpCodes.Dup),
                il.Create(OpCodes.Ldc_I4_0),
                il.Create(OpCodes.Callvirt, show),
                il.Create(OpCodes.Pop)
            };

            foreach (var instruction in popupInstructions)
            {
                il.InsertBefore(returnInstruction, instruction);
            }
        }

    }
}
