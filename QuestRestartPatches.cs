using System;
using Challenges;
using Core;
using HarmonyLib;

namespace NineQoL;

[HarmonyPatch]
internal static class QuestRestartPatches
{
    [HarmonyPatch(typeof(GameplayUI_PauseMenu), nameof(GameplayUI_PauseMenu.Update))]
    [HarmonyPostfix]
    private static void OpenQuestRestart_Postfix(GameplayUI_PauseMenu __instance)
    {
        if (Input.QuickRestart?.IsDown != true || GameplayUI_PauseMenu.PauseMenuOnScreen
            || !IsLocalQuest(Wave.Data) || !__instance.CanOpenPauseMenu())
            return;

        var quit = GetQuitMenu(__instance);
        if (quit == null || quit._quickRestartAreYouSurePanel == null)
            return;

        // Keep the game's hold binding and confirmation. The normal shortcut
        // can skip this dialog in a quest, even when the pause menu is available.
        __instance.Show();
        __instance.ShowQuitPanelAndSelectQuickRestart();
        quit.QuickRestartBtn_Click();
        NineQoLPlugin.Logger.LogInfo("[QuestRetry] Opened the quest restart confirmation.");
    }

    [HarmonyPatch(typeof(GameplayUI_PauseMenu_QuickRestart_AreYouSure),
        nameof(GameplayUI_PauseMenu_QuickRestart_AreYouSure.YesBtn_Click))]
    [HarmonyPrefix]
    private static bool RetryActiveQuest_Prefix(GameplayUI_PauseMenu_QuickRestart_AreYouSure __instance)
    {
        var wave = Wave.Data;
        if (!IsLocalQuest(wave))
            return true;

        var quit = GetQuitMenu(__instance.controller);
        if (quit == null)
            return true;

        try
        {
            // Use the native Restart Quest action for its fade, state cleanup,
            // and handling of daily quests.
            quit.RetryChallengBtn_Click();
            NineQoLPlugin.Logger.LogInfo(
                $"[QuestRetry] Restarting '{wave.ChallengeNameTerm}' at {wave.ChallengeDifficulty} via Restart Quest.");
        }
        catch (Exception ex)
        {
            NineQoLPlugin.Logger.LogWarning($"[QuestRetry] Quest restart failed: {ex}");
        }

        return false;
    }

    private static bool IsLocalQuest(GameplayData wave)
        => wave != null && !wave.IsMultiplayer
           && (wave.IsDailyChallenge || wave.ChallengeDifficulty != ChallengeDifficulty.NotAChallenge);

    private static GameplayUI_PauseMenu_Quit GetQuitMenu(GameplayUI_PauseMenu pause)
        => pause == null || pause.m_QuitPanel == null ? null : pause.m_QuitPanel.GetComponent<GameplayUI_PauseMenu_Quit>();
}
