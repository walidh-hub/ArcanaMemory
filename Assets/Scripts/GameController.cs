using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameController : MonoBehaviour
{
    public static GameController I { get; private set; }

    public enum GameState { Menu, Setup, Reveal, Play, Check, Win }
    public GameState State { get; private set; }

    [Header("Livelli")]
    public int[]   pairsPerLevel = { 3, 5, 10 };
    public float[] revealSeconds = { 50f, 40f, 30f };

    [Header("Riferimenti")]
    public CardManager cardManager;
    public UIManager   uiManager;

    int   currentLevel   = 0;
    public int CurrentLevel => currentLevel;
    int   pairsFound     = 0;
    int   totalPairs     => pairsPerLevel[currentLevel];
    float revealDuration => revealSeconds[currentLevel];

    readonly HashSet<string> currentTurnCards = new HashSet<string>();
    Dictionary<string, int>  cardToPair       = new Dictionary<string, int>();
    readonly HashSet<string> matchedCards      = new HashSet<string>();

    void Awake()
    {
        if (I != null && I != this)
        {
            Debug.Log($"[{Time.time:F2}] [GC] Singleton: destroying OLD instance ({I.gameObject.name}), replacing with THIS ({gameObject.name})");
            Destroy(I.gameObject);
        }
        else
        {
            Debug.Log($"[{Time.time:F2}] [GC] Singleton: creating new instance on {gameObject.name}");
        }
        I = this;
    }

    void Start()
    {
        Debug.Log($"[{Time.time:F2}] [GC] Start() — scheduling InitMenu coroutine (1 frame delay)");
        StartCoroutine(InitMenu());
    }

    IEnumerator InitMenu()
    {
        yield return null;
        Debug.Log($"[{Time.time:F2}] [GC] InitMenu coroutine fired — transitioning to Menu");
        ChangeState(GameState.Menu);
    }

    // ── API pubblica ──────────────────────────────────────────────────────────

    public void StartLevel(int level)
    {
        currentLevel = Mathf.Clamp(level, 0, pairsPerLevel.Length - 1);
        Debug.Log($"[{Time.time:F2}] [GC] StartLevel({level}) → clamped to {currentLevel}");
        DebugOverlay.SetLastEvent($"StartLevel({currentLevel})");
        ChangeState(GameState.Setup);
    }

    public void GoToMenu()
    {
        Debug.Log($"[{Time.time:F2}] [GC] GoToMenu() called");
        ChangeState(GameState.Menu);
    }

    public void RestartCurrentLevel()
    {
        Debug.Log($"[{Time.time:F2}] [GC] RestartCurrentLevel() → level {currentLevel}");
        StartLevel(currentLevel);
    }

    public void OnCardDetected(string targetName)
    {
        Debug.Log($"[{Time.time:F2}] [GC] OnCardDetected('{targetName}') — State={State}, turnCards={currentTurnCards.Count}, matched={matchedCards.Count}");

        if (State != GameState.Play)
        {
            Debug.LogWarning($"[{Time.time:F2}] [GC] IGNORED: State is {State}, not Play");
            return;
        }

        string name = targetName.ToLower();

        if (matchedCards.Contains(name))
        {
            Debug.Log($"[{Time.time:F2}] [GC] IGNORED: '{name}' already matched");
            return;
        }
        if (currentTurnCards.Contains(name))
        {
            Debug.Log($"[{Time.time:F2}] [GC] IGNORED: '{name}' already in current turn");
            return;
        }

        currentTurnCards.Add(name);
        Debug.Log($"[{Time.time:F2}] [GC] Card added to turn: '{name}' (turn count now: {currentTurnCards.Count})");

        // Update overlay
        var turnList = new List<string>(currentTurnCards);
        DebugOverlay.SetTurnCards(
            turnList.Count > 0 ? turnList[0] : "",
            turnList.Count > 1 ? turnList[1] : "");
        DebugOverlay.SetLastEvent($"card detected: {name}");

        uiManager.OnCardSelected(name);

        if (currentTurnCards.Count == 2)
        {
            Debug.Log($"[{Time.time:F2}] [GC] 2 cards selected — transitioning to Check");
            ChangeState(GameState.Check);
        }
    }

    // ── Macchina a stati ──────────────────────────────────────────────────────

    void ChangeState(GameState next)
    {
        GameState prev = State;
        State = next;
        Debug.Log($"[{Time.time:F2}] [GC] ===== STATE: {prev} → {next} =====");
        DebugOverlay.SetState(next.ToString());

        switch (next)
        {
            case GameState.Menu:   OnMenu();   break;
            case GameState.Setup:  OnSetup();  break;
            case GameState.Reveal: OnReveal(); break;
            case GameState.Play:   OnPlay();   break;
            case GameState.Check:  OnCheck();  break;
            case GameState.Win:    OnWin();    break;
        }
    }

    void OnMenu()
    {
        Debug.Log($"[{Time.time:F2}] [GC] OnMenu()");
        DebugOverlay.SetLastEvent("menu shown");
        DebugOverlay.ClearTurn();
        AudioManager.I?.PlayMusic(AudioManager.I?.musicMenu);
        uiManager.ShowMenu();
    }

    void OnSetup()
    {
        Debug.Log($"[{Time.time:F2}] [GC] OnSetup() — level={currentLevel}, totalPairs={totalPairs}, revealDuration={revealDuration}");
        Debug.Log($"[{Time.time:F2}] [GC]   pairsPerLevel=[{string.Join(", ", pairsPerLevel)}]");
        Debug.Log($"[{Time.time:F2}] [GC]   revealSeconds=[{string.Join(", ", revealSeconds)}]");
        DebugOverlay.SetLastEvent($"setup level {currentLevel}");
        DebugOverlay.SetPairs(0, totalPairs);
        DebugOverlay.ClearTurn();

        AudioManager.I?.PlaySFX(AudioManager.I?.sfxLevelStart);
        pairsFound = 0;
        currentTurnCards.Clear();
        matchedCards.Clear();
        cardToPair = cardManager.SetupLevel(currentLevel, totalPairs);
        ChangeState(GameState.Reveal);
    }

    void OnReveal()
    {
        Debug.Log($"[{Time.time:F2}] [GC] OnReveal() — showing all objects, duration={revealDuration}s");
        DebugOverlay.SetLastEvent($"reveal start ({revealDuration}s)");
        AudioManager.I?.PlayMusic(AudioManager.I?.musicGame);
        cardManager.ShowAllObjects();
        uiManager.ShowReveal(revealDuration);
        Debug.Log($"[{Time.time:F2}] [GC] Starting RevealCountdown coroutine");
        StartCoroutine(RevealCountdown());
    }

    IEnumerator RevealCountdown()
    {
        float t = revealDuration;
        int lastTickSecond = -1;

        while (t > 0f)
        {
            t -= Time.deltaTime;
            uiManager.UpdateRevealTimer(t);

            if (t <= 5f)
            {
                int cur = Mathf.CeilToInt(t);
                if (cur != lastTickSecond)
                {
                    lastTickSecond = cur;
                    Debug.Log($"[{Time.time:F2}] [GC] Countdown tick: {cur}s remaining");
                    AudioManager.I?.PlaySFX(AudioManager.I?.sfxCountdownTick);
                }
            }

            yield return null;
        }

        Debug.Log($"[{Time.time:F2}] [GC] Reveal countdown finished — hiding all objects");
        DebugOverlay.SetLastEvent("reveal ended, hiding objects");
        cardManager.HideAllObjects();
        Debug.Log($"[{Time.time:F2}] [GC] Waiting 0.4s for ScaleOut to finish...");
        yield return new WaitForSeconds(0.4f);
        ChangeState(GameState.Play);
    }

    void OnPlay()
    {
        Debug.Log($"[{Time.time:F2}] [GC] OnPlay() — pairs found: {pairsFound}/{totalPairs}");
        DebugOverlay.SetLastEvent("play phase started");
        DebugOverlay.SetPairs(pairsFound, totalPairs);
        DebugOverlay.ClearTurn();
        currentTurnCards.Clear();
        uiManager.ShowPlay(pairsFound, totalPairs, cardManager.ActiveCards);
    }

    void OnCheck()
    {
        var cards = new List<string>(currentTurnCards);
        Debug.Log($"[{Time.time:F2}] [GC] OnCheck() — checking: '{cards[0]}' vs '{cards[1]}'");

        if (!cardToPair.ContainsKey(cards[0]) || !cardToPair.ContainsKey(cards[1]))
        {
            Debug.LogError($"[{Time.time:F2}] [GC] KEY MISSING! cards[0]='{cards[0]}' cards[1]='{cards[1]}'");
            Debug.LogError($"[{Time.time:F2}] [GC] Valid keys: {string.Join(", ", cardToPair.Keys)}");
            DebugOverlay.SetLastEvent($"ERROR: key missing for {cards[0]} or {cards[1]}");
            cardManager.ResetTurnOnAllCards();
            StartCoroutine(ResolveCheck(false));
            return;
        }

        int pair0 = cardToPair[cards[0]];
        int pair1 = cardToPair[cards[1]];
        bool isMatch = pair0 == pair1;

        Debug.Log($"[{Time.time:F2}] [GC] '{cards[0]}' → pair {pair0}, '{cards[1]}' → pair {pair1} → {(isMatch ? "MATCH!" : "NO MATCH")}");
        DebugOverlay.SetLastEvent(isMatch
            ? $"MATCH! {cards[0]}+{cards[1]} (pair {pair0})"
            : $"MISS: {cards[0]}(p{pair0}) vs {cards[1]}(p{pair1})");

        if (isMatch)
        {
            pairsFound++;
            matchedCards.Add(cards[0]);
            matchedCards.Add(cards[1]);
            cardManager.ShowObjectsForCards(cards);
            AudioManager.I?.PlaySFX(AudioManager.I?.sfxMatchSuccess);
            VFXManager.I?.PlayMatchSuccess(GetCardsMidpoint(cards));
            uiManager.ShowMatchFeedback(true);
            DebugOverlay.SetPairs(pairsFound, totalPairs);
            Debug.Log($"[{Time.time:F2}] [GC] Pairs found: {pairsFound}/{totalPairs}");
        }
        else
        {
            AudioManager.I?.PlaySFX(AudioManager.I?.sfxMatchFail);
            uiManager.ShowMatchFeedback(false);
            Debug.Log($"[{Time.time:F2}] [GC] Starting HideWrongPairAfterDelay coroutine (1.2s)");
            StartCoroutine(HideWrongPairAfterDelay(cards, 1.2f));
        }

        Debug.Log($"[{Time.time:F2}] [GC] Starting ResolveCheck coroutine (1.2s)");
        StartCoroutine(ResolveCheck(isMatch));
    }

    IEnumerator HideWrongPairAfterDelay(List<string> cards, float delay)
    {
        Debug.Log($"[{Time.time:F2}] [GC] HideWrongPairAfterDelay: waiting {delay}s");
        yield return new WaitForSeconds(delay);
        Debug.Log($"[{Time.time:F2}] [GC] HideWrongPairAfterDelay: resetting cards now");
        cardManager.ResetTurnOnCards(cards);
    }

    IEnumerator ResolveCheck(bool success)
    {
        Debug.Log($"[{Time.time:F2}] [GC] ResolveCheck: waiting 1.2s (success={success})");
        yield return new WaitForSeconds(1.2f);
        if (success && pairsFound >= totalPairs)
        {
            Debug.Log($"[{Time.time:F2}] [GC] ResolveCheck: ALL PAIRS FOUND → Win!");
            ChangeState(GameState.Win);
        }
        else
        {
            Debug.Log($"[{Time.time:F2}] [GC] ResolveCheck: back to Play");
            ChangeState(GameState.Play);
        }
    }

    void OnWin()
    {
        Debug.Log($"[{Time.time:F2}] [GC] OnWin() — level {currentLevel} completed with {pairsFound} pairs");
        DebugOverlay.SetLastEvent($"WIN! level {currentLevel}");
        AudioManager.I?.PlaySFX(AudioManager.I?.sfxWin);
        uiManager.ShowWin(currentLevel, pairsFound);
    }

    // ── Helper ────────────────────────────────────────────────────────────────

    Vector3 GetCardsMidpoint(List<string> names)
    {
        Vector3 sum = Vector3.zero;
        int n = 0;
        foreach (var card in cardManager.ActiveCards)
        {
            if (names.Contains(card.TargetName))
            {
                sum += card.transform.position;
                n++;
            }
        }
        return n > 0 ? sum / n : Vector3.zero;
    }

#if UNITY_EDITOR
    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null) return;
        if (kb.f1Key.wasPressedThisFrame)     StartLevel(0);
        if (kb.f2Key.wasPressedThisFrame)     StartLevel(1);
        if (kb.f3Key.wasPressedThisFrame)     StartLevel(2);
        if (kb.escapeKey.wasPressedThisFrame) GoToMenu();
    }
#endif
}
