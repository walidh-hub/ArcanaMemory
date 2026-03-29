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
        if (I != null && I != this) Destroy(I.gameObject);
        I = this;
    }

    void Start()
    {
        StartCoroutine(InitMenu());
    }

    IEnumerator InitMenu()
    {
        yield return null;
        ChangeState(GameState.Menu);
    }

    // ── API pubblica ──────────────────────────────────────────────────────────

    public void StartLevel(int level)
    {
        currentLevel = Mathf.Clamp(level, 0, pairsPerLevel.Length - 1);
        ChangeState(GameState.Setup);
    }

    public void GoToMenu()
    {
        ChangeState(GameState.Menu);
    }

    public void RestartCurrentLevel()
    {
        StartLevel(currentLevel);
    }

    public void OnCardDetected(string targetName)
    {
        if (State != GameState.Play) return;

        string name = targetName.ToLower();
        if (matchedCards.Contains(name)) return;
        if (currentTurnCards.Contains(name)) return;

        currentTurnCards.Add(name);
        uiManager.OnCardSelected(name);

        if (currentTurnCards.Count == 2)
            ChangeState(GameState.Check);
    }

    // ── Macchina a stati ──────────────────────────────────────────────────────

    void ChangeState(GameState next)
    {
        State = next;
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
        AudioManager.I?.PlayMusic(AudioManager.I?.musicMenu);
        uiManager.ShowMenu();
    }

    void OnSetup()
    {
        AudioManager.I?.PlaySFX(AudioManager.I?.sfxLevelStart);
        pairsFound = 0;
        currentTurnCards.Clear();
        matchedCards.Clear();
        cardToPair = cardManager.SetupLevel(currentLevel, totalPairs);
        ChangeState(GameState.Reveal);
    }

    void OnReveal()
    {
        AudioManager.I?.PlayMusic(AudioManager.I?.musicGame);
        cardManager.ShowAllObjects();
        uiManager.ShowReveal(revealDuration);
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
                    AudioManager.I?.PlaySFX(AudioManager.I?.sfxCountdownTick);
                }
            }

            yield return null;
        }

        cardManager.HideAllObjects();
        yield return new WaitForSeconds(0.4f);
        ChangeState(GameState.Play);
    }

    void OnPlay()
    {
        currentTurnCards.Clear();
        uiManager.ShowPlay(pairsFound, totalPairs, cardManager.ActiveCards);
    }

    void OnCheck()
    {
        var cards = new List<string>(currentTurnCards);

        if (!cardToPair.ContainsKey(cards[0]) || !cardToPair.ContainsKey(cards[1]))
        {
            cardManager.ResetTurnOnAllCards();
            StartCoroutine(ResolveCheck(false));
            return;
        }

        int pair0 = cardToPair[cards[0]];
        int pair1 = cardToPair[cards[1]];
        bool isMatch = pair0 == pair1;

        if (isMatch)
        {
            pairsFound++;
            matchedCards.Add(cards[0]);
            matchedCards.Add(cards[1]);
            cardManager.ShowObjectsForCards(cards);
            AudioManager.I?.PlaySFX(AudioManager.I?.sfxMatchSuccess);
            VFXManager.I?.PlayMatchSuccess(GetCardsMidpoint(cards));
            uiManager.ShowMatchFeedback(true);
        }
        else
        {
            AudioManager.I?.PlaySFX(AudioManager.I?.sfxMatchFail);
            uiManager.ShowMatchFeedback(false);
            StartCoroutine(HideWrongPairAfterDelay(cards, 1.2f));
        }

        StartCoroutine(ResolveCheck(isMatch));
    }

    IEnumerator HideWrongPairAfterDelay(List<string> cards, float delay)
    {
        yield return new WaitForSeconds(delay);
        cardManager.ResetTurnOnCards(cards);
    }

    IEnumerator ResolveCheck(bool success)
    {
        yield return new WaitForSeconds(1.2f);
        if (success && pairsFound >= totalPairs)
            ChangeState(GameState.Win);
        else
            ChangeState(GameState.Play);
    }

    void OnWin()
    {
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
