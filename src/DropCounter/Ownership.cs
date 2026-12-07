using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;

namespace DropCounter;

/// <summary>
/// Shows which game simulates each creature with a rare drop. Only the creature's ZDO owner rolls its drops
/// (<c>Character.OnDeath</c> returns early for non-owners), so a kill advances this player's counters only when the
/// owner is this game.
/// </summary>
internal static class Ownership
{
    private static readonly FieldInfo Huds = AccessTools.Field(typeof(EnemyHud), "m_huds");
    private static FieldInfo _hudCharacter, _hudName;
    private static readonly Dictionary<(string prefab, int level), bool> RareCache = new Dictionary<(string, int), bool>();

    /// <summary>True when this creature has a drop that uses a pseudo-random counter at its level.</summary>
    internal static bool HasRareDrop(Character character)
    {
        if (character == null || character.IsPlayer() || !character.TryGetComponent(out CharacterDrop drops))
            return false;
        int level = character.GetLevel();
        var key = (Utils.GetPrefabName(character.gameObject), level);
        if (RareCache.TryGetValue(key, out bool rare))
            return rare;
        rare = false;
        foreach (CharacterDrop.Drop drop in drops.m_drops)
            rare |= Catalog.TryKey(drop, level, out _, out _);
        RareCache[key] = rare;
        return rare;
    }

    /// <summary>Who simulates this ZDO: "you", a player's name, "server", "nobody" or "another player" (Spanish: "tú", "servidor", "nadie", "otro jugador").</summary>
    internal static string OwnerName(ZDO zdo)
    {
        long owner = zdo.GetOwner();
        if (owner == ZDOMan.GetSessionID())
            return Lang.T("you", "tú");
        if (owner == 0)
            return Lang.T("nobody", "nadie");
        if (ZNet.instance != null)
        {
            foreach (ZNet.PlayerInfo info in ZNet.instance.GetPlayerList())
            {
                if (!info.m_characterID.IsNone() && info.m_characterID.UserID == owner)
                    return info.m_name;
            }
            ZNetPeer server = ZNet.instance.GetServerPeer();
            if (server != null && server.m_uid == owner)
                return Lang.T("server", "servidor");
        }
        return Lang.T("another player", "otro jugador");
    }

    /// <summary>Appends the owner to the name over the health bar of creatures with a rare drop.</summary>
    [HarmonyPatch(typeof(EnemyHud), "UpdateHuds")]
    private static class OwnerTag
    {
        private static void Postfix(EnemyHud __instance)
        {
            if (!Plugin.ShowOwnerTag.Value || Huds?.GetValue(__instance) is not IDictionary huds)
                return;
            foreach (object hud in huds.Values)
            {
                if (_hudCharacter == null)
                {
                    _hudCharacter = AccessTools.Field(hud.GetType(), "m_character");
                    _hudName = AccessTools.Field(hud.GetType(), "m_name");
                }
                if (_hudCharacter.GetValue(hud) is not Character character || _hudName.GetValue(hud) is not TMP_Text name ||
                    !HasRareDrop(character))
                    continue;
                ZNetView nview = character.GetComponent<ZNetView>();
                if (nview == null || !nview.IsValid())
                    continue;
                name.text = Localization.instance.Localize(character.GetHoverName()) + $" [{OwnerName(nview.GetZDO())}]";
            }
        }
    }

    /// <summary>
    /// A creature with a rare drop whose ZDO another game destroyed at zero health died on that game: its drops were
    /// rolled there and this player's counters did not move. Runs before <c>ZNetScene.OnZDODestroyed</c> drops the instance.
    /// </summary>
    [HarmonyPatch(typeof(ZNetScene), "OnZDODestroyed")]
    private static class NotYourKill
    {
        private static void Prefix(ZNetScene __instance, ZDO zdo)
        {
            if (!Plugin.ShowNotYoursMessage.Value || Player.m_localPlayer == null || zdo == null ||
                zdo.GetOwner() == ZDOMan.GetSessionID())
                return;
            ZNetView nview = __instance.FindInstance(zdo);
            if (nview == null || !nview.TryGetComponent(out Character character) || !HasRareDrop(character) ||
                character.GetHealth() > 0f)
                return;
            string text = Lang.T($"{Localization.instance.Localize(character.GetHoverName())} is run by {OwnerName(zdo)}: your count did not move",
                           $"{Localization.instance.Localize(character.GetHoverName())} de {OwnerName(zdo)}: tu cuenta no avanzó");
            MessageHud.instance?.ShowMessage(MessageHud.MessageType.Center, text);
        }
    }
}
