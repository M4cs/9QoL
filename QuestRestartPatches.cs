using System;
using Challenges;
using Core;
using HarmonyLib;

namespace NineQoL;

/// <summary>Makes the game's existing quick-restart confirmation retry the
/// active quest instead of the normal-run restart, which leaves a quest in a
/// broken state.
///
/// The active-quest test reads the *live run* (<see cref="Wave.Data"/>), never
/// the persisted "last played challenge" save flag: that flag stays set after
/// a quest ends, so using it hijacks R in ordinary single-player runs and
/// reloads a challenge on top of a running game.
///
/// Normal runs are untouched: no key is intercepted, and the game's own
/// restart path runs unmodified.</summary>
[HarmonyPatch]
internal static class QuestRestartPatches
{
    /// <summary>True only while a challenge run is actually in progress.</summary>
    internal static bool TryGetActiveQuest(out ChallengeSO challenge, out ChallengeDifficulty difficulty)
    {
        challenge = null;
        difficulty = ChallengeDifficulty.NotAChallenge;

        try
        {
            var data = Wave.Data;
            if (data == null)
                return false;

            difficulty = data.ChallengeDifficulty;
            if (difficulty == ChallengeDifficulty.NotAChallenge)
                return false;

            string nameTerm = data.ChallengeNameTerm;
            if (string.IsNullOrEmpty(nameTerm))
                return false;

            var pool = Game.Challenges;
            if (pool == null)
                return false;

            return pool.TryGetChallengeByNameTerm(nameTerm, out challenge) && challenge != null;
        }
        catch (Exception ex)
        {
            NineQoLPlugin.Logger.LogWarning($"[QuestRetry] Active-quest check failed: {ex}");
            challenge = null;
            difficulty = ChallengeDifficulty.NotAChallenge;
            return false;
        }
    }

    /// <summary>Confirming the quick-restart prompt during a quest reloads the
    /// challenge through its own loader. Outside a quest the game's handler
    /// runs untouched.</summary>
    [HarmonyPatch(typeof(GameplayUI_PauseMenu_QuickRestart_AreYouSure),
        nameof(GameplayUI_PauseMenu_QuickRestart_AreYouSure.YesBtn_Click))]
    [HarmonyPrefix]
    private static bool RetryActiveQuest_Prefix()
    {
        ChallengeSO challenge;
        ChallengeDifficulty difficulty;
        if (!TryGetActiveQuest(out challenge, out difficulty))
            return true;

        try
        {
            ChallengeManager.LoadChallenge(challenge, difficulty, instaLoad: true, sceneName: "YearShowcase");
            NineQoLPlugin.Logger.LogInfo(
                $"[QuestRetry] Retrying '{challenge.name}' at {difficulty} via the challenge loader.");
            return false;
        }
        catch (Exception ex)
        {
            NineQoLPlugin.Logger.LogWarning($"[QuestRetry] Quest reload failed; using the normal restart: {ex}");
            return true;
        }
    }
}
