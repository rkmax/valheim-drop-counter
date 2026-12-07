using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DropCounter;

/// <summary>One pseudo-random drop counter: an item at one effective chance, and the creatures that roll it.</summary>
internal sealed class CounterInfo
{
    public int Key;
    public string ItemPrefab;
    public string ItemName;
    public float Chance;
    public readonly SortedSet<string> Sources = new SortedSet<string>();
}

/// <summary>
/// Maps <see cref="CharacterDrop.s_pseudoCounter"/> keys back to items. The game keys each counter by
/// <c>prefab.name.GetStableHashCode() + (int)(chance * 1000f)</c>, where chance is the drop chance times the creature's
/// level multiplier, and only drops at or under 30% use a counter (<c>CharacterDrop.GenerateDropList</c>).
/// </summary>
internal static class Catalog
{
    internal const float PseudoMaxChance = 0.3f;
    private const int MaxLevel = 3;

    private static ZNetScene _builtFor;
    private static Dictionary<int, CounterInfo> _byKey = new Dictionary<int, CounterInfo>();

    internal static IReadOnlyDictionary<int, CounterInfo> ByKey
    {
        get
        {
            if (ZNetScene.instance != null && ZNetScene.instance != _builtFor)
                Build(ZNetScene.instance);
            return _byKey;
        }
    }

    /// <summary>The level multiplier <c>CharacterDrop.GenerateDropList</c> applies: 2^(level - 1), at least 1.</summary>
    internal static int LevelMultiplier(int level) => Mathf.Max(1, (int)Mathf.Pow(2f, level - 1));

    /// <summary>The effective chance and counter key of a drop at a level, as the game computes them; false when it rolls plainly.</summary>
    internal static bool TryKey(CharacterDrop.Drop drop, int level, out int key, out float chance)
    {
        chance = drop.m_chance;
        if (drop.m_levelMultiplier)
            chance *= LevelMultiplier(level);
        key = 0;
        if (drop.m_prefab == null || chance > PseudoMaxChance)
            return false;
        key = drop.m_prefab.name.GetStableHashCode() + (int)(chance * 1000f);
        return true;
    }

    private static void Build(ZNetScene scene)
    {
        var byKey = new Dictionary<int, CounterInfo>();
        foreach (GameObject prefab in scene.m_prefabs)
        {
            if (prefab == null || !prefab.TryGetComponent(out CharacterDrop drops))
                continue;
            string creature = prefab.TryGetComponent(out Character character) ? Localize(character.m_name) : prefab.name;
            foreach (CharacterDrop.Drop drop in drops.m_drops)
            {
                for (int level = 1; level <= MaxLevel; level++)
                {
                    if (!TryKey(drop, level, out int key, out float chance))
                        continue;
                    if (!byKey.TryGetValue(key, out CounterInfo info))
                    {
                        info = new CounterInfo { Key = key, ItemPrefab = drop.m_prefab.name, ItemName = ItemName(drop.m_prefab), Chance = chance };
                        byKey[key] = info;
                    }
                    info.Sources.Add(level == 1 ? creature : $"{creature} {new string('*', level - 1)}");
                    if (!drop.m_levelMultiplier)
                        break;
                }
            }
        }
        _byKey = byKey;
        _builtFor = scene;
        Plugin.Log.LogInfo($"Catalogued {byKey.Count} pseudo-random drop counters.");
    }

    private static string ItemName(GameObject prefab)
    {
        ItemDrop item = prefab.GetComponent<ItemDrop>();
        return item != null ? Localize(item.m_itemData.m_shared.m_name) : prefab.name;
    }

    private static string Localize(string token) =>
        Localization.instance != null ? Localization.instance.Localize(token) : token;

    internal static string SourcesText(CounterInfo info) => string.Join(", ", info.Sources.Take(4)) + (info.Sources.Count > 4 ? $" +{info.Sources.Count - 4}" : "");
}
