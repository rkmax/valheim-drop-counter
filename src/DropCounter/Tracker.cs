using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace DropCounter;

/// <summary>Kills since the last drop and drops seen, per counter key, kept in the local character's custom data.</summary>
internal sealed class Tally
{
    public int KillsSinceDrop;
    public int Drops;
}

internal static class Tracker
{
    private const string DataKey = "rkmax.DropCounter.tally";

    private static readonly AccessTools.FieldRef<CharacterDrop, Character> CharacterOf =
        AccessTools.FieldRefAccess<CharacterDrop, Character>("m_character");

    private static Player _loadedFor;
    private static Dictionary<int, Tally> _tally = new Dictionary<int, Tally>();

    internal static bool PseudoDisabled =>
        ZoneSystem.instance != null && ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoPseudoDrops);

    internal static IReadOnlyDictionary<int, Tally> Tallies
    {
        get
        {
            EnsureLoaded();
            return _tally;
        }
    }

    private static void EnsureLoaded()
    {
        Player player = Player.m_localPlayer;
        if (player == _loadedFor)
            return;
        _loadedFor = player;
        _tally = new Dictionary<int, Tally>();
        if (player == null || !player.m_customData.TryGetValue(DataKey, out string text))
            return;
        foreach (string row in text.Split(';'))
        {
            string[] parts = row.Split(',');
            if (parts.Length == 3 && int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int key) &&
                int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int since) &&
                int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int drops))
                _tally[key] = new Tally { KillsSinceDrop = since, Drops = drops };
        }
    }

    private static void Save()
    {
        if (_loadedFor == null)
            return;
        var text = new StringBuilder();
        foreach (KeyValuePair<int, Tally> kv in _tally)
        {
            if (text.Length > 0)
                text.Append(';');
            text.Append(kv.Key.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(kv.Value.KillsSinceDrop.ToString(CultureInfo.InvariantCulture)).Append(',')
                .Append(kv.Value.Drops.ToString(CultureInfo.InvariantCulture));
        }
        _loadedFor.m_customData[DataKey] = text.ToString();
    }

    private static int LevelOf(CharacterDrop drop)
    {
        Character character = CharacterOf(drop);
        return character != null ? character.GetLevel() : 1;
    }

    /// <summary>
    /// Records one roll per pseudo-random drop of this creature. The game drops when the stored counter is 1 or less
    /// (it subtracts one first); a counter seen for the first time rolls without the subtraction, so then the drop
    /// list says whether it hit.
    /// </summary>
    [HarmonyPatch(typeof(CharacterDrop), nameof(CharacterDrop.GenerateDropList))]
    private static class OnRoll
    {
        private static void Prefix(CharacterDrop __instance, out List<(int key, GameObject prefab, int before)> __state)
        {
            __state = null;
            if (Player.m_localPlayer == null || PseudoDisabled || (Terminal.m_showTests && Terminal.m_testList.ContainsKey("pseudo")))
                return;
            int level = LevelOf(__instance);
            __state = new List<(int, GameObject, int)>();
            foreach (CharacterDrop.Drop drop in __instance.m_drops)
            {
                if (Catalog.TryKey(drop, level, out int key, out _))
                    __state.Add((key, drop.m_prefab, CharacterDrop.s_pseudoCounter.TryGetValue(key, out int v) ? v : int.MinValue));
            }
        }

        private static void Postfix(List<(int key, GameObject prefab, int before)> __state, List<KeyValuePair<GameObject, int>> __result)
        {
            if (__state == null || __state.Count == 0)
                return;
            EnsureLoaded();
            foreach ((int key, GameObject prefab, int before) in __state)
            {
                bool hit = before == int.MinValue ? __result.Any(kv => kv.Key == prefab) : before <= 1;
                if (!_tally.TryGetValue(key, out Tally tally))
                    _tally[key] = tally = new Tally();
                if (hit)
                {
                    tally.Drops++;
                    tally.KillsSinceDrop = 0;
                }
                else
                {
                    tally.KillsSinceDrop++;
                }
            }
            Save();
        }
    }
}
