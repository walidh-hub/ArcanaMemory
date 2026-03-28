using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Overlay di debug on-screen visibile sia in Editor che sul device Android.
/// Usa OnGUI() — non richiede Canvas. Attacca a qualsiasi GameObject (es. GameManager).
/// Non dipende da nessun altro script per compilare.
/// </summary>
public class DebugOverlay : MonoBehaviour
{
    // ── Stato statico (scrivibile da qualsiasi script) ───────────────────────

    static string currentState   = "---";
    static string pairsInfo      = "0 / 0";
    static string turnCard1      = "";
    static string turnCard2      = "";
    static readonly List<string> trackedCards = new List<string>();
    static readonly List<string> eventLog    = new List<string>();
    const int MAX_EVENTS = 5;

    // ── API statica ──────────────────────────────────────────────────────────

    public static void SetState(string state)   => currentState = state ?? "---";
    public static void SetPairs(int found, int total) => pairsInfo = $"{found} / {total}";

    public static void SetTurnCards(string c1, string c2)
    {
        turnCard1 = c1 ?? "";
        turnCard2 = c2 ?? "";
    }

    public static void ClearTurn()
    {
        turnCard1 = "";
        turnCard2 = "";
    }

    public static void SetTracked(string targetName, bool isTracked)
    {
        string n = targetName ?? "";
        if (isTracked && !trackedCards.Contains(n))
            trackedCards.Add(n);
        else if (!isTracked)
            trackedCards.Remove(n);
    }

    public static void SetLastEvent(string msg)
    {
        if (string.IsNullOrEmpty(msg)) return;
        string entry = $"[{Time.time:F1}] {msg}";
        eventLog.Insert(0, entry);
        while (eventLog.Count > MAX_EVENTS)
            eventLog.RemoveAt(eventLog.Count - 1);
    }

    // ── Rendering ────────────────────────────────────────────────────────────

    GUIStyle boxStyle;
    GUIStyle labelStyle;
    GUIStyle headerStyle;
    bool stylesBuilt = false;

    void BuildStyles()
    {
        if (stylesBuilt) return;
        stylesBuilt = true;

        var bgTex = new Texture2D(1, 1);
        bgTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.75f));
        bgTex.Apply();

        boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = bgTex;

        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize  = 14;
        labelStyle.normal.textColor = Color.white;
        labelStyle.wordWrap  = true;

        headerStyle = new GUIStyle(labelStyle);
        headerStyle.fontStyle = FontStyle.Bold;
        headerStyle.normal.textColor = Color.yellow;
    }

    void OnGUI()
    {
        BuildStyles();

        float w = 380f;
        float h = 300f;
        Rect box = new Rect(8, 8, w, h);
        GUI.Box(box, "", boxStyle);

        float x = 14f;
        float y = 14f;
        float lineH = 18f;

        GUI.Label(new Rect(x, y, w - 12, lineH), "=== ARCANA MEMORY DEBUG ===", headerStyle);
        y += lineH + 2;

        GUI.Label(new Rect(x, y, w - 12, lineH), $"STATE:   {currentState}", labelStyle);
        y += lineH;

        GUI.Label(new Rect(x, y, w - 12, lineH), $"PAIRS:   {pairsInfo}", labelStyle);
        y += lineH;

        string turn = turnCard1 == "" && turnCard2 == ""
            ? "(nessuna)"
            : $"{turnCard1} | {turnCard2}";
        GUI.Label(new Rect(x, y, w - 12, lineH), $"TURN:    {turn}", labelStyle);
        y += lineH;

        string tracked = trackedCards.Count > 0
            ? string.Join(", ", trackedCards)
            : "(nessuna)";
        GUI.Label(new Rect(x, y, w - 12, lineH * 2), $"TRACKED: {tracked}", labelStyle);
        y += lineH * 2;

        GUI.Label(new Rect(x, y, w - 12, lineH), "--- ULTIMI EVENTI ---", headerStyle);
        y += lineH;

        for (int i = 0; i < eventLog.Count && i < MAX_EVENTS; i++)
        {
            GUI.Label(new Rect(x, y, w - 12, lineH), eventLog[i], labelStyle);
            y += lineH;
        }
    }
}
