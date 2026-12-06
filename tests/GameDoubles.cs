// Narrow game/UI doubles for exercising the real hotkey source without loading
// Unity's native runtime. These do not prove the game's own bonus calculations.
namespace UnityEngine
{
    public class Component
    {
        public bool isActiveAndEnabled = true;
        public GameObject gameObject = new();
    }
    public class GameObject
    {
        public bool activeInHierarchy = true;
        public object Component;
        public T GetComponent<T>() where T : class => Component as T;
        public T GetComponentInParent<T>() where T : class => Component as T;
    }
    public struct Vector2 { }
    public class CanvasGroup { public bool interactable = true, blocksRaycasts = true; }
    public static class Time { public static float unscaledTime = 1000; }
}
namespace UnityEngine.UI
{
    public class InputField { }
    public class Button : UnityEngine.Component
    {
        public bool interactable = true;
        public bool IsInteractable() => interactable;
        public ClickEvent onClick = new();
    }
    public class ClickEvent { public int Count; public void Invoke() => Count++; }
}
namespace TMPro { public class TMP_InputField { } }
namespace UnityEngine.InputSystem
{
    public enum Key { None, Space, Enter, F, V, X, R, OEM5, IMESelected, F24 }
    public class KeyControl { public bool wasPressedThisFrame, isPressed; }
    public class Keyboard
    {
        public static Keyboard current = new();
        private readonly Dictionary<Key, KeyControl> _keys = new();
        public KeyControl this[Key key] => _keys.TryGetValue(key, out var value)
            ? value : _keys[key] = new();
    }
    public class Mouse
    {
        public static Mouse current = new();
        public Position position = new();
    }
    public class Position { public object ReadValue() => null; }
}
namespace UnityEngine.EventSystems
{
    public class PointerEventData
    {
        public object position;
        public PointerEventData(EventSystem events) { }
    }
    public struct RaycastResult { public UnityEngine.GameObject gameObject; }
    public class EventSystem
    {
        public static EventSystem current = new();
        public UnityEngine.GameObject currentSelectedGameObject;
        public List<RaycastResult> Hits = new();
        public void RaycastAll(PointerEventData pointer, Il2CppSystem.Collections.Generic.List<RaycastResult> hits)
            => hits.AddRange(Hits);
    }
}
namespace Il2CppSystem { public class Nullable<T> where T : struct { } }
namespace Il2CppSystem.Collections.Generic { public class List<T> : System.Collections.Generic.List<T> { } }
namespace Core.Itens
{
    public class CardSo
    {
        public IntPtr Pointer;
        public bool CanBeThrownIntoThePit = true;
    }
}
namespace Cards
{
    public class HandCard : UnityEngine.Component
    {
        public IntPtr Pointer;
        public Core.Itens.CardSo Card;
        public bool m_GameplayInteractionsEnabled = true, Interactable = true;
        public bool IsInteractable() => Interactable;
    }
}
namespace Core
{
    public class GameplayUI_PauseMenu
    {
        public static bool PauseMenuOnScreen;
        public UnityEngine.GameObject m_QuitPanel = new();
        public void Update() { }
        public bool CanOpenPauseMenu() => true;
        public void Show() => PauseMenuOnScreen = true;
        public void ShowQuitPanelAndSelectQuickRestart() { }
    }
    public class GameplayUI_PauseMenu_Quit
    {
        public GameplayUI_PauseMenu_QuickRestart_AreYouSure _quickRestartAreYouSurePanel;
        public bool ConfirmationOpened;
        public int RetryCalls;
        public void QuickRestartBtn_Click() => ConfirmationOpened = true;
        public void RetryChallengBtn_Click() => RetryCalls++;
    }
    public static class Input
    {
        public class InputButton { public bool IsDown; }
        public static InputButton QuickRestart = new();
    }
    public class GameplayUI_PlacingView : UnityEngine.Component
    {
        public UnityEngine.UI.Button m_StartBattleBtn = new(), m_KingRerollBtn = new();
        public bool IsKingRerollVisible = true;
        public void ShowCataclysmTerrains() { }
        public void HideCataclysmTerrains() { }
    }
    public class GameplayData
    {
        public int Turns = 30;
        public Challenges.ChallengeDifficulty ChallengeDifficulty;
        public string ChallengeNameTerm;
        public bool IsMultiplayer, IsDailyChallenge, Running, WaitingToBegin;
        public bool HasTurns() => Turns > 0;
    }
    public class GameplayUI_PauseMenu_QuickRestart_AreYouSure
    {
        public GameplayUI_PauseMenu controller;
        public void YesBtn_Click() { }
    }
    public class WaveOptions
    {
        public bool AutoWaves = true;
    }
    public static class Wave
    {
        public static GameplayData Data = new();
        public static WaveOptions Options = new();
        public static bool AllowGoToNextWave = true, _pendingPlacedCardResolution;
        public static int StartCalls;
        public static void BeginNextWaveFromPlacedCard()
        {
            StartCalls++;
            Data.WaitingToBegin = true;
        }
    }
    public class ThePit : UnityEngine.Component
    {
        public static ThePit Instance = new();
        public bool Allowed = true, GoingToPlace, ThrowAfterRemoval;
        public int Calls, Bonuses;
        public bool CanPlace() => Allowed;
        public void SetGoingToPlace(bool value) => GoingToPlace = value;
        public bool PlaceEvent()
        {
            Calls++;
            if (!GoingToPlace || !Allowed) return false;
            var selected = GameplayInterface.GameplayUI.HoverCardView.SelectedCard;
            GameplayInterface.GameplayUI.HandCards.Cards.RemoveAll(c => c.Card.Pointer == selected.Pointer);
            Bonuses++;
            Wave.Data.Turns--;
            if (ThrowAfterRemoval) throw new InvalidOperationException("simulated native failure after removal");
            return true;
        }
    }
}
namespace Core.Kingdoms
{
    public static class KingdomAreaManager { public static bool LevelingUpTerrains; }
}
namespace Challenges
{
    public enum ChallengeDifficulty { NotAChallenge, Hard }
}
namespace GameplayInterface
{
    public static class GameplayUI_Tutorial { public static bool IsPlaying; }
    public static class GameplayUI_PolicyView { public static bool IsVisible; }
    public class GameplayUI_HandCards : UnityEngine.Component
    {
        public bool ForceHidden;
        public UnityEngine.CanvasGroup m_CanvasGroup = new();
        public List<Cards.HandCard> Cards = new();
        public int FocusCalls;
        public void Focus() => FocusCalls++;
    }
    public class GameplayUI_HoverCardView
    {
        public bool IsDragging;
        public Core.Itens.CardSo SelectedCard;
        public int Creates, VanillaDropCalls, Releases;
        public Action AfterCreate;
        public void Create(Core.Itens.CardSo card, Il2CppSystem.Nullable<UnityEngine.Vector2> gamepadCursorPosition)
        {
            ArgumentNullException.ThrowIfNull(gamepadCursorPosition);
            Creates++;
            DeleteCard(); // The native Create also releases any previous drag.
            SelectedCard = card;
            IsDragging = true;
            AfterCreate?.Invoke();
        }
        public void DeleteCard()
        {
            if (!IsDragging) return;
            PlaceEvent();
            Releases++;
            IsDragging = false;
            SelectedCard = null;
        }
        public void PlaceEvent()
        {
            var prefix = typeof(NineQoL.WellHotkeyQol).GetMethod("PlaceEvent_Prefix",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if ((bool)prefix.Invoke(null, new object[] { this })) VanillaDropCalls++;
        }
    }
    public static class GameplayUI
    {
        public static object Instance = new();
        public static bool Placing = true;
        public static Core.GameplayUI_PlacingView PlacingView = new();
        public static GameplayUI_HandCards HandCards = new();
        public static GameplayUI_HoverCardView HoverCardView = new();
        public static bool IsInPlacingView() => Placing;
    }
}
namespace NineQoL
{
    internal class Setting<T> { internal T Value; internal Setting(T value) => Value = value; }
    internal class Log
    {
        internal List<string> Warnings = new();
        internal void LogInfo(string message) { }
        internal void LogWarning(string message) => Warnings.Add(message);
    }
    internal static class NineQoLPlugin
    {
        internal static Setting<bool> HotkeysEnabled = new(true), VerboseLogging = new(true);
        internal static Setting<string> StartBattleKey = new("Space"), KingRerollKey = new("F"),
            CataclysmPreviewKey = new("V"), DiscardCardKey = new("X");
        internal static Log Logger = new();
    }
}
