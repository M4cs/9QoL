using System;
using Cards;
using Core;
using Core.Itens;
using GameplayInterface;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace NineQoL;

/// <summary>Sends one hovered hand card through the game's normal well drop.</summary>
[HarmonyPatch]
internal static class WellHotkeyQol
{
    private sealed class DiscardAttempt
    {
        internal ThePit Pit;
        internal CardSo Card;
        internal bool Attempted;
        internal bool Succeeded;
    }

    // Only set during our synchronous Create/DeleteCard pair. Normal mouse
    // drops must continue through the game's usual plot/well routing.
    private static DiscardAttempt _attempt;

    internal static void TryDiscardHoveredCard()
    {
        if (_attempt != null || !GameplayUI.IsInPlacingView())
            return;

        var hand = GameplayUI.HandCards;
        var hover = GameplayUI.HoverCardView;
        var pit = ThePit.Instance;
        var data = Wave.Data;
        if (hand == null || !hand.isActiveAndEnabled || hand.ForceHidden
            || hand.m_CanvasGroup == null || !hand.m_CanvasGroup.interactable
            || !hand.m_CanvasGroup.blocksRaycasts
            || hover == null || hover.IsDragging
            || pit == null || !pit.isActiveAndEnabled
            || data == null || !data.HasTurns())
            return;

        var widget = HoveredHandCard(hand);
        if (widget == null || widget.Card == null || !widget.Card.CanBeThrownIntoThePit
            || !pit.CanPlace())
            return;

        var attempt = new DiscardAttempt { Pit = pit, Card = widget.Card };
        _attempt = attempt;
        try
        {
            // IL2CPP needs an empty native Nullable<Vector2> for the mouse path.
            hover.Create(attempt.Card, new Il2CppSystem.Nullable<Vector2>());
            // Despite its name, DeleteCard is the game's drag-release method:
            // it calls PlaceEvent, notifies Dragging(false), and removes the
            // temporary drag widget. The prefix below routes this drop only
            // to the well so a stale plot target cannot consume the card.
            hover.DeleteCard();
        }
        finally
        {
            // Never retry a partially completed discard if native code throws.
            // Keep routing suppressed while cleaning up our temporary drag.
            attempt.Attempted = true;
            try
            {
                if (hover != null && hover.IsDragging && hover.SelectedCard != null
                    && hover.SelectedCard.Pointer == attempt.Card.Pointer)
                    hover.DeleteCard();
            }
            finally
            {
                _attempt = null;
            }
        }

        if (NineQoLPlugin.VerboseLogging.Value)
            NineQoLPlugin.Logger.LogInfo(attempt.Succeeded
                ? "[Hotkeys] hovered hand card discarded into the well."
                : "[Hotkeys] well rejected the hovered card; hand unchanged.");
    }

    private static HandCard HoveredHandCard(GameplayUI_HandCards hand)
    {
        var events = EventSystem.current;
        var mouse = Mouse.current;
        if (events == null || mouse == null || hand.Cards == null)
            return null;

        // Resolve the current topmost pointer hit on each press, not the last
        // selected card (which may be stale, covered, or from loot/the shop).
        var pointer = new PointerEventData(events) { position = mouse.position.ReadValue() };
        var hits = new Il2CppSystem.Collections.Generic.List<RaycastResult>();
        events.RaycastAll(pointer, hits);
        if (hits.Count == 0 || hits[0].gameObject == null)
            return null;

        var card = hits[0].gameObject.GetComponentInParent<HandCard>();
        if (card == null || !card.isActiveAndEnabled || !card.IsInteractable() || !card.m_GameplayInteractionsEnabled)
            return null;

        for (int i = 0; i < hand.Cards.Count; i++)
        {
            var owned = hand.Cards[i];
            if (owned != null && owned.Pointer == card.Pointer)
                return card;
        }
        return null;
    }

    [HarmonyPatch(typeof(GameplayUI_HoverCardView), nameof(GameplayUI_HoverCardView.PlaceEvent), new Type[0])]
    [HarmonyPrefix]
    private static bool PlaceEvent_Prefix(GameplayUI_HoverCardView __instance)
    {
        var attempt = _attempt;
        if (attempt == null)
            return true;

        var selected = __instance.SelectedCard;
        if (attempt.Attempted || selected == null || selected.Pointer != attempt.Card.Pointer)
            return false;

        attempt.Attempted = true;
        if (!selected.CanBeThrownIntoThePit || !attempt.Pit.CanPlace())
            return false;

        attempt.Pit.SetGoingToPlace(true);
        try
        {
            // Owns the actual removal, policy/stat bonuses, turn consumption,
            // tutorial progress, sound and animation. Never remove by hand.
            attempt.Succeeded = attempt.Pit.PlaceEvent();
        }
        finally
        {
            attempt.Pit.SetGoingToPlace(false);
        }

        if (attempt.Succeeded && Wave.Data != null && Wave.Data.HasTurns())
            GameplayUI.HandCards.Focus();
        return false;
    }
}
