using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Vuforia;

/// <summary>
/// Cattura TUTTI i Debug.Log, li scrive su file e li mostra in un pannello
/// on-screen con pulsante CONDIVIDI (Android share intent).
///
/// Setup: aggiungi questo script al GameObject GameManager nella scena.
/// </summary>
public class LogCapture : MonoBehaviour
{
    public static LogCapture I { get; private set; }

    // ── Dati ─────────────────────────────────────────────────────────────────

    struct LogEntry
    {
        public LogType type;
        public string  text;
    }

    readonly List<LogEntry> entries = new List<LogEntry>();
    string  logFilePath;
    bool    panelOpen = false;
    Vector2 scroll    = Vector2.zero;
    const int MAX_ENTRIES = 400;

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);

        logFilePath = Path.Combine(Application.persistentDataPath, "arcana_log.txt");

        try
        {
            File.WriteAllText(logFilePath,
                $"=== ArcanaMemory Log — {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===\n" +
                $"Device: {SystemInfo.deviceModel}\n" +
                $"OS: {SystemInfo.operatingSystem}\n" +
                $"Screen: {Screen.width}x{Screen.height} DPI={Screen.dpi:F0}\n" +
                $"Unity: {Application.unityVersion}\n" +
                $"Path: {Application.persistentDataPath}\n" +
                "══════════════════════════════════════════\n");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[LogCapture] Impossibile creare file di log: {e.Message}");
        }

        Application.logMessageReceived += OnLog;
        Debug.Log("[LogCapture] Avviato. Tap su 📋 LOG per vedere i log. Tap su 📤 CONDIVIDI per inviarli.");
    }

    void Start()
    {
        StartCoroutine(StartupDiagnostic());
    }

    void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
    }

    // ── Cattura log ───────────────────────────────────────────────────────────

    void OnLog(string condition, string stackTrace, LogType type)
    {
        string prefix = type == LogType.Error     ? "[ERR] " :
                        type == LogType.Warning   ? "[WARN]" :
                        type == LogType.Exception ? "[EXC] " : "[LOG] ";

        string line = $"[{Time.time:F2}] {prefix} {condition}";

        entries.Add(new LogEntry { type = type, text = line });
        if (entries.Count > MAX_ENTRIES)
            entries.RemoveAt(0);

        try
        {
            File.AppendAllText(logFilePath, line + "\n");

            // Per errori/eccezioni: aggiungi prima riga dello stack trace
            if ((type == LogType.Error || type == LogType.Exception)
                && !string.IsNullOrEmpty(stackTrace))
            {
                string firstStack = stackTrace.Split('\n')[0].Trim();
                File.AppendAllText(logFilePath, "     > " + firstStack + "\n");
            }
        }
        catch { /* mai crashare dentro il log writer */ }
    }

    // ── Diagnostic automatico all'avvio ───────────────────────────────────────

    IEnumerator StartupDiagnostic()
    {
        // Aspetta che tutti gli Start() siano stati eseguiti
        yield return new WaitForSeconds(2.5f);

        var sb = new StringBuilder();
        sb.AppendLine("══════════ STARTUP DIAGNOSTIC ══════════");

        // ── Singletons ──
        sb.AppendLine("► SINGLETONS:");
        sb.AppendLine($"  GameController : {Check(GameController.I)}");
        sb.AppendLine($"  CardManager    : {Check(CardManager.I)}");
        sb.AppendLine($"  AudioManager   : {Check(AudioManager.I)}");
        sb.AppendLine($"  VFXManager     : {Check(VFXManager.I)}");
        sb.AppendLine($"  LogCapture     : {Check(LogCapture.I)}");

        // Riferimenti interni di GameController
        if (GameController.I != null)
        {
            sb.AppendLine($"  GC.cardManager : {Check(GameController.I.cardManager)}");
            sb.AppendLine($"  GC.uiManager   : {Check(GameController.I.uiManager)}");
        }

        // ── Vuforia ──
        sb.AppendLine("► VUFORIA:");
        var vufs = FindObjectsByType<VuforiaBehaviour>(FindObjectsSortMode.None);
        if (vufs.Length == 0)
            sb.AppendLine("  VuforiaBehaviour: NON TROVATO ← PROBLEMA GRAVE");
        else
        {
            sb.AppendLine($"  VuforiaBehaviour: trovato ({vufs.Length})");
            sb.AppendLine($"    enabled={vufs[0].enabled}  active={vufs[0].gameObject.activeInHierarchy}");
        }

        // ── Carte ──
        sb.AppendLine("► CARD BEHAVIOURS IN SCENA:");
        var cards = FindObjectsByType<CardBehaviour>(FindObjectsSortMode.None);
        if (cards.Length == 0)
        {
            sb.AppendLine("  NESSUNA CARTA TROVATA ← PROBLEMA GRAVE");
        }
        else
        {
            sb.AppendLine($"  Totale trovate: {cards.Length}");
            foreach (var c in cards)
            {
                var itb = c.GetComponent<ImageTargetBehaviour>();
                string itbName = itb != null ? $"'{itb.TargetName}'" : "ITB MANCANTE!";

                sb.AppendLine($"  [{(c.gameObject.activeInHierarchy ? "ON " : "OFF")}] GameObject='{c.gameObject.name}'");
                sb.AppendLine($"       TargetName='{c.TargetName}'  ITB.TargetName={itbName}");

                if (string.IsNullOrEmpty(c.TargetName))
                    sb.AppendLine("       ← ERRORE: TargetName VUOTO");
                if (itb == null)
                    sb.AppendLine("       ← ERRORE: ImageTargetBehaviour mancante");
            }
        }

        // ── GameController state ──
        if (GameController.I != null)
        {
            sb.AppendLine("► GAME CONTROLLER:");
            sb.AppendLine($"  Stato attuale : {GameController.I.State}");
            sb.AppendLine($"  Livello       : {GameController.I.CurrentLevel}");
        }

        // ── ActiveCards ──
        if (CardManager.I != null)
        {
            var active = CardManager.I.ActiveCards;
            sb.AppendLine("► ACTIVE CARDS:");
            if (active == null || active.Count == 0)
                sb.AppendLine("  Nessuna carta attiva (normale se non è ancora iniziato un livello)");
            else
                foreach (var ac in active)
                    sb.AppendLine($"  '{ac.TargetName}'  matched={ac.IsMatched}");
        }

        sb.AppendLine("══════════ END DIAGNOSTIC ══════════");

        Debug.Log(sb.ToString());
    }

    static string Check(object obj)
    {
        return obj != null ? "OK ✓" : "MANCANTE ← PROBLEMA";
    }

    // ── GUI ───────────────────────────────────────────────────────────────────

    void OnGUI()
    {
        // Scala per DPI del device (altrimenti i pulsanti sono minuscoli)
        float scale = Screen.dpi > 120f ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float sw = Screen.width  / scale;
        float sh = Screen.height / scale;

        // ── Pulsante toggle (angolo in alto a destra) ──
        float bw = 82f, bh = 36f;
        float bx = sw - bw - 6f;
        float by = 6f;

        if (GUI.Button(new Rect(bx, by, bw, bh), panelOpen ? "✕  LOG" : "LOG  📋"))
        {
            panelOpen = !panelOpen;
            if (panelOpen)
            {
                // Scorri automaticamente in fondo all'apertura
                scroll = new Vector2(0, entries.Count * 22f);
            }
        }

        if (!panelOpen)
        {
            GUI.matrix = Matrix4x4.identity;
            return;
        }

        // ── Pannello ──
        float pw   = Mathf.Min(sw - 12f, 660f);
        float ph   = sh * 0.70f;
        float px   = (sw - pw) / 2f;
        float py   = bh + by + 4f;
        float btnH = 50f;
        float totalH = ph + 8f + btnH;

        // Sfondo semi-trasparente
        GUI.color = new Color(0f, 0f, 0f, 0.88f);
        GUI.DrawTexture(new Rect(px - 6f, py - 4f, pw + 12f, totalH + 12f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // Titolo
        GUI.Label(new Rect(px, py, pw, 22f), "ArcanaMemory — Debug Log");
        py += 22f;
        ph -= 22f;

        // ── ScrollView ──
        float rowH = 20f;
        float contentH = Mathf.Max(ph, entries.Count * rowH + 4f);
        Rect view    = new Rect(px, py, pw, ph);
        Rect content = new Rect(0f, 0f, pw - 20f, contentH);

        scroll = GUI.BeginScrollView(view, scroll, content);

        for (int i = 0; i < entries.Count; i++)
        {
            LogEntry e = entries[i];
            GUI.color = e.type == LogType.Error     ? new Color(1f, 0.4f, 0.4f) :
                        e.type == LogType.Exception ? new Color(1f, 0.2f, 0.2f) :
                        e.type == LogType.Warning   ? new Color(1f, 0.9f, 0.3f) :
                                                      Color.white;
            GUI.Label(new Rect(4f, i * rowH, content.width - 8f, rowH), e.text);
        }
        GUI.color = Color.white;
        GUI.EndScrollView();

        // ── Pulsanti in basso ──
        float rowY = py + ph + 8f;
        float half = (pw - 8f) / 2f;

        if (GUI.Button(new Rect(px, rowY, half, btnH), "CONDIVIDI  📤"))
            ShareLog();

        if (GUI.Button(new Rect(px + half + 8f, rowY, half, btnH), "PULISCI  🗑"))
        {
            entries.Clear();
            try { File.WriteAllText(logFilePath, $"=== Log pulito {DateTime.Now:HH:mm:ss} ===\n"); }
            catch { }
            Debug.Log("[LogCapture] Log pulito.");
        }

        GUI.matrix = Matrix4x4.identity;
    }

    // ── Android Share Intent ──────────────────────────────────────────────────

    void ShareLog()
    {
        // Legge il file completo; fallback al buffer in-memory
        string content;
        try   { content = File.ReadAllText(logFilePath); }
        catch
        {
            var sb2 = new StringBuilder();
            foreach (var e in entries) sb2.AppendLine(e.text);
            content = sb2.ToString();
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            AndroidJavaClass  intentClass  = new AndroidJavaClass("android.content.Intent");
            AndroidJavaObject intentObject = new AndroidJavaObject("android.content.Intent");

            intentObject.Call<AndroidJavaObject>("setAction",
                intentClass.GetStatic<string>("ACTION_SEND"));
            intentObject.Call<AndroidJavaObject>("setType", "text/plain");
            intentObject.Call<AndroidJavaObject>("putExtra",
                intentClass.GetStatic<string>("EXTRA_SUBJECT"),
                "ArcanaMemory Debug Log " + DateTime.Now.ToString("HH:mm:ss"));
            intentObject.Call<AndroidJavaObject>("putExtra",
                intentClass.GetStatic<string>("EXTRA_TEXT"),
                content);

            AndroidJavaClass  unity    = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            AndroidJavaObject activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            AndroidJavaObject chooser  = intentClass.CallStatic<AndroidJavaObject>(
                "createChooser", intentObject, "Condividi log ArcanaMemory");

            activity.Call("startActivity", chooser);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[LogCapture] Share fallito: {ex.Message}");
        }
#else
        // In Editor: copia negli appunti
        GUIUtility.systemCopyBuffer = content;
        Debug.Log("[LogCapture] (Editor) Log copiato negli appunti — incolla dove vuoi.");
#endif
    }
}
