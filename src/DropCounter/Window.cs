using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace DropCounter;

/// <summary>Scrollable list of every pseudo-random drop counter, toggled by a key or by a button on the inventory screen.</summary>
internal static class Window
{
    private const int WindowId = 0x44524F50;

    private static bool _open;
    private static int _closedFrame = -1;
    private static Vector2 _scroll;
    private static string _filter = "";
    private static bool _startedOnly = true;
    private static GUIStyle _window, _row, _soon, _head, _hint, _stripe;

    private sealed class Row
    {
        public string Item, Sources, Chance, Next, Since, Drops;
        public int Sort;
    }

    /// <summary>
    /// While true the game blocks movement, camera, the Esc menu and chat, and shows the cursor (it reads
    /// <see cref="TextInput.IsVisible"/>). The closing frame counts too, so the Esc that closed the list does not open the menu.
    /// </summary>
    private static bool Blocking => _open || Time.frameCount == _closedFrame;

    internal static void Close()
    {
        if (!_open)
            return;
        _open = false;
        _closedFrame = Time.frameCount;
    }

    internal static void Update()
    {
        if (Player.m_localPlayer == null)
        {
            Close();
            return;
        }
        if (_open && ZInput.GetKeyDown(KeyCode.Escape))
            Close();
        else if (ZInput.GetKeyDown(Plugin.ToggleKey.Value) && (_open || !Console.IsVisible() && (Chat.instance == null || !Chat.instance.HasFocus())))
        {
            if (_open)
                Close();
            else
                _open = true;
        }
    }

    internal static void OnGUI()
    {
        if (Player.m_localPlayer == null)
            return;
        if (_row == null)
        {
            // The default skin's window is translucent light grey, so its light text vanishes over a bright scene.
            Texture2D panel = Solid(new Color(0.07f, 0.07f, 0.08f, 0.96f));
            _window = new GUIStyle(GUI.skin.window) { fontSize = 16, fontStyle = FontStyle.Bold };
            _window.normal.background = _window.onNormal.background = panel;
            _window.normal.textColor = _window.onNormal.textColor = new Color(1f, 0.82f, 0.45f);
            _row = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = false };
            _row.normal.textColor = new Color(0.93f, 0.93f, 0.93f);
            _soon = new GUIStyle(_row) { fontStyle = FontStyle.Bold };
            _soon.normal.textColor = new Color(0.45f, 0.95f, 0.45f);
            _head = new GUIStyle(_row) { fontStyle = FontStyle.Bold };
            _head.normal.textColor = new Color(1f, 0.82f, 0.45f);
            _hint = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            _hint.normal.textColor = new Color(0.72f, 0.72f, 0.72f);
            _stripe = new GUIStyle { margin = new RectOffset(), padding = new RectOffset() };
            _stripe.normal.background = Solid(new Color(1f, 1f, 1f, 0.06f));
        }
        Matrix4x4 before = GUI.matrix;
        float scale = Mathf.Max(1f, Screen.height / 1080f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        if (!_open && Plugin.ShowInventoryButton.Value && InventoryGui.IsVisible() &&
            GUI.Button(new Rect(12f, 12f, 130f, 28f), Lang.T("Drop counter", "Contador de drops")))
            _open = true;
        if (_open)
        {
            float w = Mathf.Min(900f, Screen.width / scale - 40f), h = Mathf.Min(700f, Screen.height / scale * 0.85f);
            var rect = new Rect((Screen.width / scale - w) / 2f, (Screen.height / scale - h) / 2f, w, h);
            GUILayout.Window(WindowId, rect, Draw, Lang.T("Drop counter", "Contador de drops"), _window);
        }
        GUI.matrix = before;
    }

    private static List<Row> Rows()
    {
        IReadOnlyDictionary<int, CounterInfo> catalog = Catalog.ByKey;
        IReadOnlyDictionary<int, Tally> tallies = Tracker.Tallies;
        var keys = new HashSet<int>(_startedOnly ? CharacterDrop.s_pseudoCounter.Keys.Concat(tallies.Keys) : catalog.Keys);
        string filter = _filter.Trim();
        var rows = new List<Row>();
        foreach (int key in keys)
        {
            catalog.TryGetValue(key, out CounterInfo info);
            string item = info?.ItemName ?? Lang.T($"unknown ({key})", $"desconocido ({key})");
            string sources = info != null ? Catalog.SourcesText(info) : "";
            if (filter.Length > 0 && item.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0 &&
                sources.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            tallies.TryGetValue(key, out Tally tally);
            bool started = CharacterDrop.s_pseudoCounter.TryGetValue(key, out int stored);
            int next = Mathf.Max(1, stored);
            int firstMax = info != null ? (int)(1f / info.Chance * 2f) : 0;
            rows.Add(new Row
            {
                Item = item,
                Sources = sources,
                Chance = info != null ? $"{info.Chance * 100f:0.#}%" : "?",
                Next = started ? (next == 1 ? Lang.T("next kill", "próxima muerte") : Lang.T($"in {next} kills", $"en {next} muertes")) : (firstMax > 0 ? $"1-{firstMax}" : "?"),
                Since = tally?.KillsSinceDrop.ToString() ?? "-",
                Drops = tally?.Drops.ToString() ?? "-",
                Sort = started ? next : int.MaxValue,
            });
        }
        return rows.OrderBy(r => r.Sort).ThenBy(r => r.Item).ToList();
    }

    private static void Draw(int id)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(Lang.T("Filter", "Filtro"), GUILayout.Width(45f));
        _filter = GUILayout.TextField(_filter, GUILayout.Width(220f));
        _startedOnly = GUILayout.Toggle(_startedOnly, Lang.T(" Only started counters", " Solo contadores iniciados"));
        GUILayout.FlexibleSpace();
        if (GUILayout.Button(Lang.T("Close", "Cerrar"), GUILayout.Width(70f)))
            Close();
        GUILayout.EndHorizontal();
        if (Tracker.PseudoDisabled)
            GUILayout.Label(Lang.T("This world has NoPseudoDrops: every drop rolls plainly, these counters are not used.",
                "Este mundo tiene NoPseudoDrops: cada drop sale al azar, estos contadores no se usan."), _hint);

        GUILayout.BeginHorizontal();
        Cells(_head, _head, Lang.T("Item", "Objeto"), Lang.T("Dropped by", "Lo suelta"), Lang.T("Chance", "Prob."),
            Lang.T("Drops", "Drop"), Lang.T("Kills since", "Muertes desde"), Lang.T("Drops seen", "Drops vistos"));
        GUILayout.EndHorizontal();
        _scroll = GUILayout.BeginScrollView(_scroll);
        List<Row> rows = Rows();
        if (rows.Count == 0)
            GUILayout.Label(Lang.T("No counters yet. Kill a creature with a rare drop (30% or less) and it shows up here.",
                "Aún no hay contadores. Mata a una criatura con un drop raro (30% o menos) y aparece aquí."), _hint);
        for (int i = 0; i < rows.Count; i++)
        {
            Row r = rows[i];
            if (i % 2 == 1)
                GUILayout.BeginHorizontal(_stripe);
            else
                GUILayout.BeginHorizontal();
            Cells(_row, r.Sort == 1 ? _soon : _row, r.Item, r.Sources, r.Chance, r.Next, r.Since, r.Drops);
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
        GUILayout.Label(Lang.T("Drops: the kill on which the item drops, counted only on kills your game handles. " +
                               "1-N: not started, decided at random on the first kill. Kills since / drops seen count from install. " +
                               $"{Plugin.ToggleKey.Value} or Esc closes.",
                               "Drop: la muerte en la que cae el objeto, solo cuenta las muertes que maneja tu juego. " +
                               "1-N: sin iniciar, se decide al azar en la primera muerte. Muertes desde / drops vistos cuentan desde la instalación. " +
                               $"{Plugin.ToggleKey.Value} o Esc cierra."), _hint);
    }

    private static void Cells(GUIStyle style, GUIStyle nextStyle, string item, string sources, string chance, string next, string since, string drops)
    {
        GUILayout.Label(item, style, GUILayout.Width(240f));
        GUILayout.Label(sources, style, GUILayout.Width(230f));
        GUILayout.Label(chance, style, GUILayout.Width(70f));
        GUILayout.Label(next, nextStyle, GUILayout.Width(110f));
        GUILayout.Label(since, style, GUILayout.Width(100f));
        GUILayout.Label(drops, style, GUILayout.Width(100f));
    }

    private static Texture2D Solid(Color color)
    {
        var tex = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }

    [HarmonyPatch(typeof(TextInput), nameof(TextInput.IsVisible))]
    private static class BlockInput
    {
        private static void Postfix(ref bool __result)
        {
            if (Blocking)
                __result = true;
        }
    }
}
