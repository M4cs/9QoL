using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using Challenges;
using Core;
using Core.Kingdoms;
using GameplayInterface;
using HarmonyLib;
using NineQoL;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

int passed = 0;
void Check(bool value, string message)
{
    if (!value) throw new Exception(message);
}
void Run(string name, Action test)
{
    test();
    passed++;
    Console.WriteLine($"PASS {name}");
}
void Reset()
{
    GameplayUI.Instance = new();
    GameplayUI.Placing = true;
    GameplayUI.PlacingView = new();
    GameplayUI.HandCards = new();
    GameplayUI.HoverCardView = new();
    GameplayUI_PauseMenu.PauseMenuOnScreen = false;
    Core.Input.QuickRestart.IsDown = false;
    GameplayUI_PolicyView.IsVisible = false;
    Wave.Data = new();
    Wave.Options = new();
    Wave.AllowGoToNextWave = true;
    Wave._pendingPlacedCardResolution = false;
    Wave.StartCalls = 0;
    KingdomAreaManager.LevelingUpTerrains = false;
    GameplayUI_Tutorial.IsPlaying = false;
    ThePit.Instance = new();
    EventSystem.current = new();
    Keyboard.current = new();
    Mouse.current = new();
    NineQoLPlugin.HotkeysEnabled.Value = true;
    NineQoLPlugin.DiscardCardKey.Value = "X";
    NineQoLPlugin.Logger = new();
    UnityEngine.Time.unscaledTime += 31;
    for (int i = 1; i <= 25; i++)
    {
        var widget = new Cards.HandCard { Pointer = (IntPtr)i,
            Card = new Core.Itens.CardSo { Pointer = (IntPtr)(100 + i) } };
        widget.gameObject.Component = widget;
        GameplayUI.HandCards.Cards.Add(widget);
    }
    EventSystem.current.Hits.Add(new RaycastResult { gameObject = GameplayUI.HandCards.Cards[0].gameObject });
    Keyboard.current[Key.X].wasPressedThisFrame = true;
}
void AssertBlocked(string name, Action setup)
{
    Run(name, () =>
    {
        Reset();
        setup();
        HotkeyQol.Tick();
        Check(ThePit.Instance.Calls == 0 && GameplayUI.HandCards.Cards.Count == 25, "Unexpected discard");
        Check(NineQoLPlugin.Logger.Warnings.Count == 0, "Unexpected exception");
    });
}

Run("one press removes exactly the hovered card through the well", () =>
{
    Reset();
    HotkeyQol.Tick();
    Check(GameplayUI.HandCards.Cards.Count == 24 && GameplayUI.HandCards.Cards[0].Pointer == (IntPtr)2, "Wrong card removed");
    Check(ThePit.Instance.Calls == 1 && ThePit.Instance.Bonuses == 1 && Wave.Data.Turns == 29, "Native effects must run once");
    Check(!GameplayUI.HoverCardView.IsDragging && !ThePit.Instance.GoingToPlace, "Drag not cleaned up");
    Check(GameplayUI.HoverCardView.VanillaDropCalls == 0, "Shortcut reached a plot");
    Keyboard.current[Key.X].wasPressedThisFrame = false;
    Keyboard.current[Key.X].isPressed = true;
    HotkeyQol.Tick();
    Check(ThePit.Instance.Calls == 1, "Held key discarded another card");
});
Run("successive presses re-resolve the card under the pointer", () =>
{
    Reset();
    for (int i = 0; i < 20; i++)
    {
        EventSystem.current.Hits[0] = new RaycastResult { gameObject = GameplayUI.HandCards.Cards[0].gameObject };
        HotkeyQol.Tick();
    }
    Check(ThePit.Instance.Calls == 20 && GameplayUI.HandCards.Cards.Count == 5, "Large hand discard failed");
});
AssertBlocked("pause menu", () => GameplayUI_PauseMenu.PauseMenuOnScreen = true);
AssertBlocked("policy screen", () => GameplayUI_PolicyView.IsVisible = true);
AssertBlocked("non-placing screen", () => GameplayUI.Placing = false);
AssertBlocked("hidden placing view", () => GameplayUI.PlacingView.gameObject.activeInHierarchy = false);
AssertBlocked("main menu", () => GameplayUI.Instance = null);
AssertBlocked("disabled hotkeys", () => NineQoLPlugin.HotkeysEnabled.Value = false);
AssertBlocked("disabled discard binding", () => NineQoLPlugin.DiscardCardKey.Value = "None");
AssertBlocked("existing drag", () => GameplayUI.HoverCardView.IsDragging = true);
AssertBlocked("text input", () => EventSystem.current.currentSelectedGameObject = new() { Component = new TMPro.TMP_InputField() });
AssertBlocked("exhausted turns", () => Wave.Data.Turns = 0);
AssertBlocked("unavailable well", () => ThePit.Instance.Allowed = false);
AssertBlocked("undiscardable card", () => GameplayUI.HandCards.Cards[0].Card.CanBeThrownIntoThePit = false);
AssertBlocked("hidden hand", () => GameplayUI.HandCards.ForceHidden = true);
AssertBlocked("blocked hand canvas", () => GameplayUI.HandCards.m_CanvasGroup.blocksRaycasts = false);
AssertBlocked("card with gameplay interactions disabled", () => GameplayUI.HandCards.Cards[0].m_GameplayInteractionsEnabled = false);
AssertBlocked("non-interactable card", () => GameplayUI.HandCards.Cards[0].Interactable = false);
AssertBlocked("pointer outside cards", () => EventSystem.current.Hits.Clear());
AssertBlocked("overlay above card", () => EventSystem.current.Hits.Insert(0, new RaycastResult { gameObject = new() }));
AssertBlocked("shop/loot card is not in the hand", () => EventSystem.current.Hits[0] = new RaycastResult
    { gameObject = new() { Component = new Cards.HandCard { Pointer = (IntPtr)999 } } });
AssertBlocked("no mouse", () => Mouse.current = null);
Run("duplicate battle binding triggers neither action", () =>
{
    Reset();
    NineQoLPlugin.DiscardCardKey.Value = "Space";
    Keyboard.current[Key.Space].wasPressedThisFrame = true;
    HotkeyQol.Tick();
    Check(ThePit.Instance.Calls == 0 && GameplayUI.PlacingView.m_StartBattleBtn.onClick.Count == 0, "Binding conflict triggered an action");
});

void PressHotkey(Key key)
{
    Keyboard.current[Key.X].wasPressedThisFrame = false;
    Keyboard.current[key].wasPressedThisFrame = true;
    HotkeyQol.Tick();
    Keyboard.current[key].wasPressedThisFrame = false;
}

Run("space starts a single wave when the game's start button is hidden", () =>
{
    Reset();
    var button = GameplayUI.PlacingView.m_StartBattleBtn;
    button.gameObject.activeInHierarchy = false;
    PressHotkey(Key.Space);
    PressHotkey(Key.Space);
    Check(Wave.StartCalls == 1 && button.onClick.Count == 0, "Placement did not transition exactly once");
    Check(NineQoLPlugin.Logger.Warnings.Count == 0, "Unexpected exception");
});

Run("space respects a visible start button and its disabled state", () =>
{
    Reset();
    var button = GameplayUI.PlacingView.m_StartBattleBtn;
    button.interactable = false;
    PressHotkey(Key.Space);
    Check(button.onClick.Count == 0 && Wave.StartCalls == 0, "Disabled button was bypassed");
    button.interactable = true;
    PressHotkey(Key.Space);
    Check(button.onClick.Count == 1 && Wave.StartCalls == 0, "Visible button was bypassed");
});

void AssertEarlyBattleBlocked(string state, Action setup)
{
    Run($"space respects {state}", () =>
    {
        Reset();
        GameplayUI.PlacingView.m_StartBattleBtn.gameObject.activeInHierarchy = false;
        setup();
        PressHotkey(Key.Space);
        Check(Wave.StartCalls == 0, $"A battle started during {state}");
        Check(NineQoLPlugin.Logger.Warnings.Count == 0, "Unexpected exception");
    });
}

AssertEarlyBattleBlocked("an active battle", () => Wave.Data.Running = true);
AssertEarlyBattleBlocked("a pending battle", () => Wave.Data.WaitingToBegin = true);
AssertEarlyBattleBlocked("no placement turns", () => Wave.Data.Turns = 0);
AssertEarlyBattleBlocked("a queued card effect", () => Wave._pendingPlacedCardResolution = true);
AssertEarlyBattleBlocked("a plot level-up", () => KingdomAreaManager.LevelingUpTerrains = true);
AssertEarlyBattleBlocked("the game's wave lock", () => Wave.AllowGoToNextWave = false);
AssertEarlyBattleBlocked("multiplayer mode", () => Wave.Data.IsMultiplayer = true);
AssertEarlyBattleBlocked("the tutorial", () => GameplayUI_Tutorial.IsPlaying = true);
AssertEarlyBattleBlocked("non-placing screens", () => GameplayUI.Placing = false);

Run("F uses only the visible king reroll control", () =>
{
    Reset();
    var placing = GameplayUI.PlacingView;
    placing.IsKingRerollVisible = false;
    PressHotkey(Key.F);
    Check(placing.m_KingRerollBtn.onClick.Count == 0, "Hidden reroll was used");
    placing.IsKingRerollVisible = true;
    PressHotkey(Key.F);
    Check(placing.m_KingRerollBtn.onClick.Count == 1, "Visible reroll was not used");
});

Run("custom binding", () =>
{
    Reset();
    NineQoLPlugin.DiscardCardKey.Value = "Enter";
    HotkeyQol.Tick();
    Check(ThePit.Instance.Calls == 0, "Old binding still active");
    Keyboard.current[Key.Enter].wasPressedThisFrame = true;
    HotkeyQol.Tick();
    Check(ThePit.Instance.Calls == 1, "New binding did not activate");
});
Run("well rejected after creating drag leaves hand intact", () =>
{
    Reset();
    GameplayUI.HoverCardView.AfterCreate = () => ThePit.Instance.Allowed = false;
    HotkeyQol.Tick();
    Check(ThePit.Instance.Calls == 0 && GameplayUI.HandCards.Cards.Count == 25, "Rejected drop consumed a card");
    Check(!GameplayUI.HoverCardView.IsDragging && GameplayUI.HoverCardView.VanillaDropCalls == 0, "Rejected drop not cleaned up");
});
Run("partial native failure is not retried and normal drops resume", () =>
{
    Reset();
    ThePit.Instance.ThrowAfterRemoval = true;
    HotkeyQol.Tick();
    Check(ThePit.Instance.Calls == 1 && GameplayUI.HandCards.Cards.Count == 24, "Partial removal retried");
    Check(!GameplayUI.HoverCardView.IsDragging && !ThePit.Instance.GoingToPlace, "Failed drop not cleaned up");
    GameplayUI.HoverCardView.Create(GameplayUI.HandCards.Cards[0].Card, new Il2CppSystem.Nullable<UnityEngine.Vector2>());
    GameplayUI.HoverCardView.DeleteCard();
    Check(GameplayUI.HoverCardView.VanillaDropCalls == 1, "Normal drag routing was not restored");
});
Run("normal mouse drops are untouched", () =>
{
    Reset();
    GameplayUI.HoverCardView.Create(GameplayUI.HandCards.Cards[0].Card, new Il2CppSystem.Nullable<UnityEngine.Vector2>());
    GameplayUI.HoverCardView.DeleteCard();
    Check(GameplayUI.HoverCardView.VanillaDropCalls == 1 && ThePit.Instance.Calls == 0, "Normal drop was intercepted");
});
Run("invalid numeric or non-button key uses fallback", () =>
{
    Check(HotkeyQol.ParseKey("9999", Key.X, "test") == Key.X, "Undefined enum accepted");
    Check(HotkeyQol.ParseKey("IMESelected", Key.X, "test") == Key.X, "Non-button enum accepted");
    Check(HotkeyQol.ParseKey("F24", Key.X, "test") == Key.F24, "Extended function key rejected");
});

var openQuestRestart = typeof(QuestRestartPatches).GetMethod("OpenQuestRestart_Postfix",
    BindingFlags.NonPublic | BindingFlags.Static);
var confirmQuestRestart = typeof(QuestRestartPatches).GetMethod("RetryActiveQuest_Prefix",
    BindingFlags.NonPublic | BindingFlags.Static);
(GameplayUI_PauseMenu Pause, GameplayUI_PauseMenu_Quit Quit) RestartMenu()
{
    var pause = new GameplayUI_PauseMenu();
    var quit = new GameplayUI_PauseMenu_Quit
    {
        _quickRestartAreYouSurePanel = new() { controller = pause }
    };
    pause.m_QuitPanel.Component = quit;
    return (pause, quit);
}

Run("quest shortcut opens confirmation before retrying through the native quest action", () =>
{
    Reset();
    Wave.Data.ChallengeDifficulty = ChallengeDifficulty.Hard;
    var (pause, quit) = RestartMenu();

    openQuestRestart.Invoke(null, new[] { pause });
    Check(!quit.ConfirmationOpened, "Restart opened before the native hold action completed");
    Core.Input.QuickRestart.IsDown = true;
    openQuestRestart.Invoke(null, new[] { pause });
    Check(quit.ConfirmationOpened && quit.RetryCalls == 0, "Holding R must only open confirmation");

    var confirmation = quit._quickRestartAreYouSurePanel;
    Check(confirmQuestRestart.Invoke(null, new[] { confirmation }) is false, "Normal run restart was not suppressed");
    Check(quit.RetryCalls == 1, "Confirmed quest restart did not use the native quest action");
});
Run("fallback leaves a restart handled by the game alone", () =>
{
    Reset();
    Wave.Data.ChallengeDifficulty = ChallengeDifficulty.Hard;
    Core.Input.QuickRestart.IsDown = true;
    GameplayUI_PauseMenu.PauseMenuOnScreen = true;
    var (pause, quit) = RestartMenu();
    openQuestRestart.Invoke(null, new[] { pause });
    Check(!quit.ConfirmationOpened, "An already open pause menu was replaced");
});
Run("daily quest confirmation uses the native quest action", () =>
{
    Reset();
    Wave.Data.IsDailyChallenge = true;
    var (_, quit) = RestartMenu();
    Check(confirmQuestRestart.Invoke(null, new[] { quit._quickRestartAreYouSurePanel }) is false,
        "Daily restart did not suppress the normal restart");
    Check(quit.RetryCalls == 1, "Daily restart bypassed the native daily quest logic");
});
Run("normal and multiplayer runs retain the game's restart", () =>
{
    foreach (var multiplayer in new[] { false, true })
    {
        Reset();
        Wave.Data.IsMultiplayer = multiplayer;
        Wave.Data.ChallengeDifficulty = multiplayer ? ChallengeDifficulty.Hard : ChallengeDifficulty.NotAChallenge;
        Core.Input.QuickRestart.IsDown = true;
        var (pause, quit) = RestartMenu();
        openQuestRestart.Invoke(null, new[] { pause });
        Check(confirmQuestRestart.Invoke(null, new[] { quit._quickRestartAreYouSurePanel }) is true,
            "The mod intercepted a restart outside a local quest");
        Check(!quit.ConfirmationOpened && quit.RetryCalls == 0, "The mod ran its quest flow outside a local quest");
    }
});

// Inspect the actual built DLL and resolve its patch attributes against the
// installed game. Reflection does not initialize the native game types.
if (args.Length != 2) throw new ArgumentException("Expected game directory and built NineQoL.dll path");
string game = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    foreach (var dir in new[] { "BepInEx/core", "BepInEx/interop" })
    {
        var file = Path.Combine(game, dir, name.Name + ".dll");
        if (File.Exists(file)) return context.LoadFromAssemblyPath(file);
    }
    return null;
};
var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
var visualPatches = new List<HarmonyMethod>();
Run("every built Harmony attribute resolves against the installed game", () =>
{
    int count = 0;
    foreach (var type in mod.GetTypes())
    foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
    foreach (var patch in method.GetCustomAttributes<HarmonyPatch>())
    {
        var info = patch.info;
        if (info.declaringType == null || info.methodName == null) continue;
        Check(AccessTools.DeclaredMethod(info.declaringType, info.methodName, info.argumentTypes) != null,
            $"Missing patch target: {type.Name}.{method.Name}");
        count++;
        if (info.methodName == "SetupAsVisualOnly") visualPatches.Add(info);
    }
    Check(count > 20 && visualPatches.Count == 2, $"Unexpected patch count {count}/{visualPatches.Count}");
    Console.WriteLine($"  Resolved {count} Harmony patch attributes.");
});
Run("both visual-only patches remain unambiguous when an overload is added", () =>
{
    var module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("FutureGame"), AssemblyBuilderAccess.Run).DefineDynamicModule("FutureGame");
    var builder = module.DefineType("FutureHandCard", TypeAttributes.Public);
    var cardType = visualPatches[0].argumentTypes.Single();
    foreach (var signature in new[] { new[] { cardType }, new[] { cardType, typeof(bool) } })
        builder.DefineMethod("SetupAsVisualOnly", MethodAttributes.Public, typeof(void), signature).GetILGenerator().Emit(OpCodes.Ret);
    var future = builder.CreateType();
    bool reproduced = false;
    try { AccessTools.DeclaredMethod(future, "SetupAsVisualOnly"); }
    catch (AmbiguousMatchException) { reproduced = true; }
    Check(reproduced, "Did not reproduce the old name-only ambiguity");
    foreach (var patch in visualPatches)
        Check(AccessTools.DeclaredMethod(future, patch.methodName, patch.argumentTypes)?.GetParameters().Length == 1,
            "Fixed patch failed to select the CardSo overload");
});
Console.WriteLine($"{passed} checks passed. Native in-game playtest still required.");
