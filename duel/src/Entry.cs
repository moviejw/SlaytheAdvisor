using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace SpireDuelAIBridge;

/// <summary>
/// Integrates SpireDuel with the fork's local-multiplayer AI mode. The bridge
/// is loaded on both fastmp processes for Korean PvP UI text, while only the
/// process marked SPIRE_DUEL_AI_CLIENT=1 enables AI control.
/// </summary>
[ModInitializer("Init")]
public static class Entry
{
    private static readonly Dictionary<string, string> TeamKo = new(StringComparer.Ordinal)
    {
        ["title"] = "팀 선택",
        ["pages.INITIAL.title"] = "팀 선택",
        ["pages.INITIAL.description"] = "곧 첨탑 결투장에 입장합니다. 팀을 선택하세요. 파랑 팀이 선공, 빨강 팀이 후공이며 관전도 선택할 수 있습니다.",
        ["pages.INITIAL.options.CHOOSE_BLUE.title"] = "파랑 팀 선택 (선공)",
        ["pages.INITIAL.options.CHOOSE_BLUE.description"] = "파랑 팀 휘장을 들고 파랑 팀을 위해 싸웁니다.",
        ["pages.INITIAL.options.CHOOSE_RED.title"] = "빨강 팀 선택 (후공)",
        ["pages.INITIAL.options.CHOOSE_RED.description"] = "빨강 팀 휘장을 들고 빨강 팀을 위해 싸웁니다.",
        ["pages.INITIAL.options.CHOOSE_SPECTATOR.title"] = "관전 선택",
        ["pages.INITIAL.options.CHOOSE_SPECTATOR.description"] = "회색 깃발을 들고 전투에는 참여하지 않으며 파랑 팀 시점에서 관전합니다.",
        ["pages.INITIAL.options.CHOOSE_SPECTATOR_LOCKED.title"] = "관전 (선택 불가)",
        ["pages.INITIAL.options.CHOOSE_SPECTATOR_LOCKED.description"] = "양 팀에 각각 한 명 이상의 플레이어가 필요합니다.",
        ["pages.INITIAL.options.CHOOSE_BLUE_LOCKED.title"] = "파랑 팀 (선택 불가)",
        ["pages.INITIAL.options.CHOOSE_BLUE_LOCKED.description"] = "빨강 팀에 플레이어가 필요합니다.",
        ["pages.INITIAL.options.CHOOSE_RED_LOCKED.title"] = "빨강 팀 (선택 불가)",
        ["pages.INITIAL.options.CHOOSE_RED_LOCKED.description"] = "파랑 팀에 플레이어가 필요합니다.",
        ["pages.WAITING.description"] = "선택을 받았습니다. 다른 플레이어를 기다리는 중입니다.",
        ["pages.WAITING.options.WAITING.title"] = "다른 플레이어 기다리기",
        ["pages.WAITING.options.WAITING.description"] = "모든 플레이어가 팀을 선택하면 팀 구성이 확정됩니다.",
        ["pages.RETRY.description"] = "현재 팀 구성에는 상대가 없습니다. 자리가 남은 팀을 다시 선택하세요.",
        ["pages.BLUE_DONE.description"] = "파랑 팀 휘장을 착용했습니다. 파랑 팀의 영광을 쟁취하세요!",
        ["pages.RED_DONE.description"] = "빨강 팀 휘장을 착용했습니다. 빨강 팀의 영광을 쟁취하세요!",
        ["pages.SPECTATOR_DONE.description"] = "회색 깃발을 들었습니다. 전투에 참가하지 않고 결투를 관전합니다."
    };

    private static readonly Dictionary<string, string> DuelKo = new(StringComparer.Ordinal)
    {
        ["title"] = "첨탑의 왕",
        ["pages.INITIAL.title"] = "첨탑의 왕",
        ["pages.INITIAL.description"] = "탑 정상에 오른 플레이어들이 모였습니다. 누가 첨탑 최강자인지 겨룹니다.",
        ["pages.INITIAL.options.ENTER_ARENA.title"] = "결투장 입장",
        ["pages.INITIAL.options.ENTER_ARENA.description"] = "모두 결투장에 입장합니다. 파랑 팀이 선공, 빨강 팀이 후공이며 한쪽이 전멸하면 끝납니다.",
        ["pages.INITIAL.options.LEAVE.title"] = "떠나기",
        ["pages.INITIAL.options.LEAVE.description"] = "결투를 건너뛰고 아키텍트에게 가서 이번 여정을 마칩니다.",
        ["pages.REMATCH_TEAMS.description"] = "다음 결투의 팀을 선택하세요. 모두 선택하고 확인해야 재대결을 시작할 수 있습니다.",
        ["pages.REMATCH_TEAMS.options.CHOOSE_REMATCH_BLUE.title"] = "파랑 팀 참가 (선공)",
        ["pages.REMATCH_TEAMS.options.CHOOSE_REMATCH_BLUE.description"] = "파랑 팀 휘장으로 변경합니다.",
        ["pages.REMATCH_TEAMS.options.CHOOSE_REMATCH_RED.title"] = "빨강 팀 참가 (후공)",
        ["pages.REMATCH_TEAMS.options.CHOOSE_REMATCH_RED.description"] = "빨강 팀 휘장으로 변경합니다.",
        ["pages.REMATCH_TEAMS.options.CHOOSE_REMATCH_SPECTATOR.title"] = "관전 선택",
        ["pages.REMATCH_TEAMS.options.CHOOSE_REMATCH_SPECTATOR.description"] = "회색 깃발로 변경하고 관전합니다.",
        ["pages.REMATCH_TEAMS.options.CHOOSE_BLUE_LOCKED.title"] = "파랑 팀 (선택 불가)",
        ["pages.REMATCH_TEAMS.options.CHOOSE_BLUE_LOCKED.description"] = "이번에는 빨강 팀만 선택할 수 있습니다.",
        ["pages.REMATCH_TEAMS.options.CHOOSE_RED_LOCKED.title"] = "빨강 팀 (선택 불가)",
        ["pages.REMATCH_TEAMS.options.CHOOSE_RED_LOCKED.description"] = "이번에는 파랑 팀만 선택할 수 있습니다.",
        ["pages.REMATCH_TEAMS.options.CHOOSE_SPECTATOR_LOCKED.title"] = "관전 (선택 불가)",
        ["pages.REMATCH_TEAMS.options.CHOOSE_SPECTATOR_LOCKED.description"] = "빈 전투 팀에 참가해야 합니다.",
        ["pages.REMATCH_TEAMS.options.WAITING.title"] = "선택 완료 · 다른 플레이어 대기",
        ["pages.REMATCH_TEAMS.options.WAITING.description"] = "다른 플레이어가 팀 선택을 마치기를 기다립니다.",
        ["pages.REMATCH_CONFIRM.description"] = "모든 플레이어가 팀을 골랐습니다. 팀 구성을 확인하면 다음 결투 준비로 넘어갑니다.",
        ["pages.REMATCH_CONFIRM.options.CONFIRM_REMATCH_TEAMS.title"] = "팀 구성 확인",
        ["pages.REMATCH_CONFIRM.options.CONFIRM_REMATCH_TEAMS.description"] = "현재 팀을 확정하고 다음 결투를 준비합니다.",
        ["pages.REMATCH_READY.description"] = "팀이 확정되었습니다. 모든 플레이어가 준비되면 다음 결투를 시작합니다.",
        ["pages.REMATCH_READY.options.START_REMATCH.title"] = "재대결 시작",
        ["pages.REMATCH_READY.options.START_REMATCH.description"] = "현재 팀 구성으로 다음 결투장에 입장합니다."
    };

    public static void Init()
    {
        Harmony harmony = new("movie.spireduel.ai.bridge");
        PatchLocalization(harmony);
        PatchSpireDuel115TeamSelection(harmony);
        PatchSpireDuel115TeamChoices(harmony);
        if (string.Equals(Environment.GetEnvironmentVariable("SPIRE_DUEL_AI_CLIENT"), "1", StringComparison.Ordinal))
        {
            Environment.SetEnvironmentVariable("SPIRE_ADVISOR_LOCAL_MULTIPLAYER_AI", "1");
        }
    }

    private static void PatchLocalization(Harmony harmony)
    {
        PatchLocalization(harmony, "SpireDuel.PvpChooseTeamEvent", nameof(TeamLocalizationPostfix));
        PatchLocalization(harmony, "SpireDuel.PvpDuelEvent", nameof(DuelLocalizationPostfix));
    }

    // SpireDuel 1.2.3 registered AllowSelection as a prefix for
    // EventSynchronizer.ChooseLocalOption. It was compiled against v0.114's
    // EventSynchronizer.Events : IReadOnlyList<EventModel>; v0.115 returns
    // IEnumerable<EventModel>, so the old prefix cannot even be JIT-compiled.
    // Remove that prefix before it runs and replace it at the actual hook site.
    private static void PatchSpireDuel115TeamSelection(Harmony harmony)
    {
        Type? type = AccessTools.TypeByName("SpireDuel.PvpInitialTeamSelection");
        MethodInfo? obsoletePrefix = type == null
            ? null
            : AccessTools.Method(type, "AllowSelection", new[] { typeof(EventSynchronizer), typeof(int) });
        MethodInfo? hook = AccessTools.Method(typeof(EventSynchronizer), nameof(EventSynchronizer.ChooseLocalOption));
        MethodInfo? replacement = AccessTools.Method(typeof(Entry), nameof(ChooseLocalOption115Prefix));
        if (obsoletePrefix != null && hook != null && replacement != null)
        {
            harmony.Unpatch(hook, obsoletePrefix);
            harmony.Patch(hook, prefix: new HarmonyMethod(replacement));
        }
    }

    private static bool ChooseLocalOption115Prefix(EventSynchronizer __instance, int index)
    {
        EventModel? localEvent = __instance.GetLocalEvent();
        if (localEvent?.GetType().FullName != "SpireDuel.PvpChooseTeamEvent" || localEvent.IsFinished)
        {
            return true;
        }

        EventModel teamEvent = localEvent!;
        Type selectionType = AccessTools.TypeByName("SpireDuel.PvpInitialTeamSelection")!;
        bool resolving = (bool?)AccessTools.Field(selectionType, "_resolving")?.GetValue(null) ?? false;
        IDictionary? choices = AccessTools.Field(selectionType, "Choices")?.GetValue(null) as IDictionary;
        var owner = teamEvent.Owner;
        if (resolving || choices == null || owner == null || choices.Contains(owner.NetId))
        {
            return false;
        }

        return index >= 0
            && index < teamEvent.CurrentOptions.Count
            && !teamEvent.CurrentOptions[index].IsLocked;
    }

    // The three option callbacks immediately call the old ChooseAsync method,
    // which has the same v0.114-only Events getter. Replace them with an
    // equivalent v0.115 flow: collect both choices, assign every player, then
    // finish the corresponding event on every client.
    private static void PatchSpireDuel115TeamChoices(Harmony harmony)
    {
        Type? eventType = AccessTools.TypeByName("SpireDuel.PvpChooseTeamEvent");
        MethodInfo? prefix = AccessTools.Method(typeof(Entry), nameof(ChooseTeam115Prefix));
        if (eventType == null || prefix == null) return;

        foreach (string name in new[] { "ChooseBlue", "ChooseRed", "ChooseSpectator" })
        {
            MethodInfo? original = AccessTools.Method(eventType, name);
            if (original != null) harmony.Patch(original, prefix: new HarmonyMethod(prefix));
        }
    }

    private static bool ChooseTeam115Prefix(object __instance, MethodBase __originalMethod, ref Task __result)
    {
        string side = __originalMethod.Name switch
        {
            "ChooseBlue" => "Left",
            "ChooseRed" => "Right",
            _ => "Spectator"
        };
        __result = ChooseTeam115Async((EventModel)__instance, side);
        return false;
    }

    private static async Task ChooseTeam115Async(EventModel selectedEvent, string sideName)
    {
        Type? selectionType = AccessTools.TypeByName("SpireDuel.PvpInitialTeamSelection");
        Type? teamSideType = AccessTools.TypeByName("SpireDuel.TeamSide");
        Type? assignmentType = AccessTools.TypeByName("SpireDuel.PvpTeamAssignment");
        if (selectionType == null || teamSideType == null || assignmentType == null || selectedEvent.Owner == null) return;

        IDictionary? choices = AccessTools.Field(selectionType, "Choices")?.GetValue(null) as IDictionary;
        FieldInfo? resolvingField = AccessTools.Field(selectionType, "_resolving");
        MethodInfo? assign = AccessTools.Method(assignmentType, "AssignAsync");
        MethodInfo? finish = AccessTools.Method(selectedEvent.GetType(), "FinishSelection");
        MethodInfo? waiting = AccessTools.Method(selectedEvent.GetType(), "RenderWaiting");
        MethodInfo? retry = AccessTools.Method(selectedEvent.GetType(), "RenderRetry");
        if (choices == null || assign == null || finish == null || resolvingField == null) return;

        object side = Enum.Parse(teamSideType, sideName, ignoreCase: true);
        choices[selectedEvent.Owner.NetId] = side;

        EventModel[] teamEvents = RunManager.Instance.EventSynchronizer.Events
            .Where(e => e.GetType().FullName == "SpireDuel.PvpChooseTeamEvent")
            .ToArray();
        if (choices.Count < teamEvents.Length)
        {
            waiting?.Invoke(selectedEvent, null);
            return;
        }

        bool hasLeft = choices.Values.Cast<object>().Any(v => string.Equals(v.ToString(), "Left", StringComparison.OrdinalIgnoreCase));
        bool hasRight = choices.Values.Cast<object>().Any(v => string.Equals(v.ToString(), "Right", StringComparison.OrdinalIgnoreCase));
        if (!hasLeft || !hasRight)
        {
            choices.Clear();
            foreach (EventModel teamEvent in teamEvents) retry?.Invoke(teamEvent, null);
            return;
        }

        resolvingField.SetValue(null, true);
        try
        {
            foreach (EventModel teamEvent in teamEvents)
            {
                if (teamEvent.Owner == null || !choices.Contains(teamEvent.Owner.NetId)) continue;
                object chosenSide = choices[teamEvent.Owner.NetId]!;
                Task assignment = (Task)assign.Invoke(null, new[] { teamEvent.Owner, chosenSide })!;
                await assignment;
                finish.Invoke(teamEvent, new[] { chosenSide });
            }
        }
        finally
        {
            resolvingField.SetValue(null, false);
        }
    }

    private static void PatchLocalization(Harmony harmony, string typeName, string postfixName)
    {
        Type? type = AccessTools.TypeByName(typeName);
        MethodInfo? getter = type == null ? null : AccessTools.PropertyGetter(type, "Localization");
        if (getter != null)
        {
            harmony.Patch(getter, postfix: new HarmonyMethod(AccessTools.Method(typeof(Entry), postfixName)!));
        }
    }

    private static void TeamLocalizationPostfix(ref List<(string, string)> __result) => Translate(__result, TeamKo);
    private static void DuelLocalizationPostfix(ref List<(string, string)> __result) => Translate(__result, DuelKo);

    private static void Translate(List<(string, string)> entries, IReadOnlyDictionary<string, string> table)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            (string key, string value) = entries[i];
            if (table.TryGetValue(key, out string? korean)) entries[i] = (key, korean);
        }
    }
}
