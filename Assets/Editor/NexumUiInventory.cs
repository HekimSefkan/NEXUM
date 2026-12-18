using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 3.6 envanteri: build'deki iki sahnenin bütün panellerini ve geri/kapat
/// düğmelerini SALT OKUNUR tarar ve <c>docs/UI_CONSISTENCY.md</c> tablosunun
/// ham satırlarını üretir. Hiçbir şeyi kaydetmez.
///
/// Yerleşim 1080×1920 referans canvas'ında SAHNEDE KAYITLI değerlerden
/// hesaplanır (AspectRatioFitter ve LayoutGroup çalışma zamanında sürdüğü
/// için bu rect'ler bayat olabilir; "SÜRÜLÜR" bayrağı bunu işaretler).
///
/// Batch: -executeMethod NexumUiInventory.Run  (çıktı: Logs/ui_inventory.md)
/// </summary>
public static class NexumUiInventory
{
    private const string Tag = "NEXUM_UIINVENTORY";
    private static readonly string[] Scenes =
    {
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/Game.unity",
    };
    private static readonly Vector2 Ref = new Vector2(1080f, 1920f);

    [MenuItem("NEXUM/UI Envanteri Yaz")]
    public static void Run()
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        var tree = new StringBuilder();
        foreach (string scenePath in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            string sceneName = Path.GetFileNameWithoutExtension(scenePath);
            var rts = new List<RectTransform>();
            foreach (GameObject root in scene.GetRootGameObjects())
                rts.AddRange(root.GetComponentsInChildren<RectTransform>(true));

            sb.AppendLine($"## {sceneName}");
            sb.AppendLine();
            sb.AppendLine("### Paneller");
            sb.AppendLine("| yol | boyut (1080×1920) | çapa | ofset | SafeArea içinde | sürülür |");
            sb.AppendLine("|---|---|---|---|---|---|");
            foreach (RectTransform rt in rts)
                if (IsPanel(rt)) sb.AppendLine(PanelRow(rt));
            sb.AppendLine();
            sb.AppendLine("### Geri / kapat düğmeleri");
            sb.AppendLine("| yol | boyut | çapa | konum | sprite | TouchArea | SafeArea içinde | renk | aktif |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (RectTransform rt in rts)
                if (IsBack(rt)) sb.AppendLine(BackRow(rt));
            sb.AppendLine();

            tree.AppendLine($"# {sceneName}");
            foreach (RectTransform rt in rts)
            {
                int d = Depth(rt);
                if (d > 4) continue;
                tree.AppendLine(new string(' ', d * 2) + rt.name + (rt.gameObject.activeSelf ? "" : " (kapalı)"));
            }
        }

        Directory.CreateDirectory("Logs");
        var arf = new StringBuilder();
        foreach (string scenePath in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (AspectRatioFitter f in root.GetComponentsInChildren<AspectRatioFitter>(true))
                {
                    Image im = f.GetComponent<Image>();
                    arf.AppendLine($"{Path.GetFileNameWithoutExtension(scenePath)} | {Path_(f.transform)} | {f.aspectMode} | {f.aspectRatio:0.####} | enabled={f.enabled} | sprite={(im != null && im.sprite != null ? im.sprite.name : "-")}");
                }
        }
        File.WriteAllText("Logs/ui_arf.txt", arf.ToString());
        File.WriteAllText("Logs/ui_inventory.md", sb.ToString());
        File.WriteAllText("Logs/ui_tree.txt", tree.ToString());
        Debug.Log($"{Tag}: Logs/ui_inventory.md yazıldı");
    }

    /// <summary>
    /// Bir alt ağacın ayrıntılı dökümü (yerleşim sorunu ölçmek için).
    /// NEXUM_DUMP="Game|Canvas/TutorialPanel" -executeMethod NexumUiInventory.Dump
    /// </summary>
    public static void Dump()
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        string[] parts = (Environment.GetEnvironmentVariable("NEXUM_DUMP") ?? "").Split('|');
        if (parts.Length != 2) { Debug.LogError($"{Tag}: NEXUM_DUMP=\"Sahne|Yol\""); return; }
        var scene = EditorSceneManager.OpenScene($"Assets/Scenes/{parts[0]}.unity", OpenSceneMode.Single);
        Transform root = null;
        foreach (GameObject g in scene.GetRootGameObjects())
        {
            root = g.transform.name == parts[1].Split('/')[0] ? g.transform : null;
            if (root == null) continue;
            foreach (string seg in parts[1].Split('/').Skip(1)) { root = root != null ? root.Find(seg) : null; }
            if (root != null) break;
        }
        if (root == null) { Debug.LogError($"{Tag}: bulunamadı {parts[1]}"); return; }
        var sb = new StringBuilder();
        foreach (RectTransform rt in root.GetComponentsInChildren<RectTransform>(true))
        {
            string comps = string.Join(",", rt.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name));
            Image im = rt.GetComponent<Image>();
            TMPro.TMP_Text tx = rt.GetComponent<TMPro.TMP_Text>();
            Rect r = Resolve(rt);
            string extra = "";
            if (im != null) extra += $" img[{(im.sprite != null ? im.sprite.name : "-")} #{ColorUtility.ToHtmlStringRGBA(im.color)} {im.type}]";
            if (tx != null) extra += $" txt[{tx.font?.name} {tx.fontSize} auto={tx.enableAutoSizing} wrap={tx.enableWordWrapping} ovf={tx.overflowMode} #{ColorUtility.ToHtmlStringRGBA(tx.color)} '{(tx.text.Length > 40 ? tx.text.Substring(0, 40) : tx.text).Replace("\n", "\\n")}']";
            sb.AppendLine($"{new string(' ', (Depth(rt) - Depth(root)) * 2)}{rt.name}{(rt.gameObject.activeSelf ? "" : " (kapalı)")} {Fmt(r.size)} a{Anchor(rt)} pos{Fmt(rt.anchoredPosition)} [{comps}]{extra}");
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/ui_dump.txt", sb.ToString());
    }

    // ------------------------------------------------------------ sınıflama

    private static bool IsPanel(RectTransform rt)
    {
        string n = rt.name;
        if (n == "Canvas" || n == "SafeAreaRoot") return false;
        bool ad = n.EndsWith("Panel", StringComparison.Ordinal) || n.EndsWith("Card", StringComparison.Ordinal)
                  || n == "ConfirmCard" || n == "Popup";
        if (!ad) return false;
        // yalnızca panelin KENDİSİ: bir başka panel/kart adlı atanın çocuğu da sayılır (iç kartlar), ama
        // 4. seviyeden derinleri alma
        return Depth(rt) <= 5;
    }

    private static bool IsBack(RectTransform rt)
    {
        string n = rt.name;
        if (rt.GetComponent<Button>() == null && rt.GetComponent<Image>() == null) return false;
        if (n == "TouchArea") return false;
        string low = n.ToLowerInvariant();
        if (low.Contains("back") || low.Contains("geri") || low.Contains("close") || low.Contains("kapat") ||
            low.Contains("cancel") || low.Contains("vazgec") || low.Contains("vazgeç")) return true;
        Image im = rt.GetComponent<Image>();
        return im != null && im.sprite != null && im.sprite.name.ToLowerInvariant().Contains("back");
    }

    private static int Depth(Transform t)
    {
        int d = 0;
        while (t.parent != null) { d++; t = t.parent; }
        return d;
    }

    private static string Path_(Transform t)
    {
        var parts = new List<string>();
        while (t != null) { parts.Add(t.name); t = t.parent; }
        parts.Reverse();
        return string.Join("/", parts);
    }

    private static bool InsideSafeArea(Transform t)
    {
        while (t != null) { if (t.GetComponent<SafeArea>() != null) return true; t = t.parent; }
        return false;
    }

    private static bool Driven(RectTransform rt)
    {
        for (Transform t = rt; t != null; t = t.parent)
        {
            if (t.GetComponent<AspectRatioFitter>() != null) return true;
            if (t.GetComponent<LayoutGroup>() != null && t != rt) return true;
            if (t.GetComponent<ContentSizeFitter>() != null) return true;
        }
        return false;
    }

    // ------------------------------------------------------------ geometri

    /// <summary>Referans canvas'ta (1080×1920, güvenli alan = tüm ekran) rect: (min, size), canvas sol-alt köşesinden.</summary>
    private static Rect Resolve(RectTransform rt)
    {
        if (rt.parent == null || rt.parent as RectTransform == null)
            return new Rect(Vector2.zero, Ref);
        Rect p = Resolve((RectTransform)rt.parent);
        Vector2 aMin = p.min + Vector2.Scale(rt.anchorMin, p.size);
        Vector2 aMax = p.min + Vector2.Scale(rt.anchorMax, p.size);
        Vector2 size = (aMax - aMin) + rt.sizeDelta;
        // Unity: anchoredPosition = pivotun, anchor dikdörtgeninin pivot noktasına göre ofseti
        Vector2 anchorPivot = aMin + Vector2.Scale(rt.pivot, aMax - aMin);
        Vector2 pivotWorld = anchorPivot + rt.anchoredPosition;
        Vector2 min = pivotWorld - Vector2.Scale(rt.pivot, size);
        return new Rect(min, size);
    }

    private static string Fmt(Vector2 v) { return $"{v.x:0.#}×{v.y:0.#}"; }
    private static string Anchor(RectTransform rt)
    {
        return $"({rt.anchorMin.x:0.##},{rt.anchorMin.y:0.##})–({rt.anchorMax.x:0.##},{rt.anchorMax.y:0.##}) p({rt.pivot.x:0.##},{rt.pivot.y:0.##})";
    }

    private static string PanelRow(RectTransform rt)
    {
        Rect r = Resolve(rt);
        return $"| {Path_(rt)}{(rt.gameObject.activeSelf ? "" : " ·kapalı")} | {Fmt(r.size)} | {Anchor(rt)} | {Fmt(rt.anchoredPosition)} / Δ{Fmt(rt.sizeDelta)} | {(InsideSafeArea(rt) ? "evet" : "hayır")} | {(Driven(rt) ? "SÜRÜLÜR" : "")} |";
    }

    private static string BackRow(RectTransform rt)
    {
        Rect r = Resolve(rt);
        Image im = rt.GetComponent<Image>();
        string sprite = im != null && im.sprite != null ? im.sprite.name : "—";
        string color = im != null ? ColorUtility.ToHtmlStringRGBA(im.color) : "—";
        Transform ta = rt.Find("TouchArea");
        string touch = "yok";
        if (ta != null)
        {
            Rect tr = Resolve((RectTransform)ta);
            touch = Fmt(tr.size);
        }
        // sol üst köşeden uzaklık (referans canvas'ta)
        string konum = $"sol {r.xMin:0.#} · üst {Ref.y - r.yMax:0.#}";
        return $"| {Path_(rt)} | {Fmt(r.size)} | {Anchor(rt)} | {konum} | {sprite} | {touch} | {(InsideSafeArea(rt) ? "evet" : "hayır")} | #{color} | {(rt.gameObject.activeSelf ? "evet" : "hayır")} |";
    }
}
