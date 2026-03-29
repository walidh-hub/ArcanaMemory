using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("Pannelli")]
    public GameObject panelMenu;
    public GameObject panelReveal;
    public GameObject panelPlay;
    public GameObject panelFeedback;
    public GameObject panelWin;

    [Header("Menu")]
    public Button btnLevel1;
    public Button btnLevel2;
    public Button btnLevel3;

    [Header("Reveal")]
    public TextMeshProUGUI txtRevealTimer;
    public TextMeshProUGUI txtRevealLabel;

    [Header("Play")]
    public TextMeshProUGUI txtPairsFound;
    public TextMeshProUGUI txtInstruction;

    [Header("Feedback coppia")]
    public Image           imgFeedbackBg;
    public TextMeshProUGUI txtFeedback;
    public Color colorMatch = new Color(0.18f, 0.7f, 0.42f, 0.85f);
    public Color colorMiss  = new Color(0.85f, 0.25f, 0.22f, 0.85f);

    [Header("Card Buttons Panel")]
    public GameObject panelCardButtons;

    List<GameObject> spawnedButtons = new List<GameObject>();

    [Header("Win")]
    public TextMeshProUGUI txtWinTitle;
    public TextMeshProUGUI txtWinSub;
    public Button          btnNextLevel;
    public Button          btnReplay;
    public Button          btnMenu;

    void Awake()
    {
        HideAll();
    }

    void Start()
    {
        // Se i riferimenti ai bottoni livello non sono assegnati nell'Inspector,
        // li cerchiamo automaticamente tra i figli di panelMenu.
        AutoFindLevelButtons();

        // Wiring listener con null-safety su GameController.I
        Wire(btnLevel1,    () => { PlayClick(); GameController.I?.StartLevel(0); });
        Wire(btnLevel2,    () => { PlayClick(); GameController.I?.StartLevel(1); });
        Wire(btnLevel3,    () => { PlayClick(); GameController.I?.StartLevel(2); });
        Wire(btnReplay,    () => { PlayClick(); GameController.I?.RestartCurrentLevel(); });
        Wire(btnNextLevel, OnNextLevel);
        Wire(btnMenu,      () => { PlayClick(); GameController.I?.GoToMenu(); });
    }

    // Registra il listener rimuovendo prima eventuali duplicati runtime.
    void Wire(Button btn, UnityEngine.Events.UnityAction action)
    {
        if (btn == null) return;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(action);
    }

    // Prova a trovare i bottoni livello cercando tra i figli di panelMenu
    // prima per testo del label TMP, poi per nome del GameObject.
    void AutoFindLevelButtons()
    {
        if (panelMenu == null) return;
        if (btnLevel1 != null && btnLevel2 != null && btnLevel3 != null) return;

        foreach (var b in panelMenu.GetComponentsInChildren<Button>(true))
        {
            // controlla testo label
            var lbl = b.GetComponentInChildren<TextMeshProUGUI>();
            string txt  = lbl  != null ? lbl.text.ToLower().Trim() : "";
            string gname = b.name.ToLower();

            if (btnLevel1 == null && MatchesLevel(txt, gname, "1")) { btnLevel1 = b; continue; }
            if (btnLevel2 == null && MatchesLevel(txt, gname, "2")) { btnLevel2 = b; continue; }
            if (btnLevel3 == null && MatchesLevel(txt, gname, "3")) { btnLevel3 = b; continue; }
        }
    }

    bool MatchesLevel(string labelText, string goName, string n)
    {
        // Matches: "1", "level 1", "livello 1", "lv1", "lv 1", "btn_level1" …
        return labelText == n
            || labelText.EndsWith(" " + n)
            || goName.Contains("level" + n)
            || goName.Contains("livello" + n)
            || goName.Contains("lv" + n)
            || goName.EndsWith(n);
    }

    // ── Helper audio ──────────────────────────────────────────────────────────

    void PlayClick() => AudioManager.I?.PlaySFX(AudioManager.I?.sfxButtonClick);

    // ── API pubblica ──────────────────────────────────────────────────────────

    public void ShowMenu()
    {
        HideAll();
        panelMenu?.SetActive(true);
    }

    public void ShowReveal(float duration)
    {
        HideAll();
        panelReveal?.SetActive(true);
        if (txtRevealLabel != null)
            txtRevealLabel.text = "Memorizza gli oggetti!";
    }

    public void UpdateRevealTimer(float secondsLeft)
    {
        if (txtRevealTimer == null) return;
        txtRevealTimer.text  = Mathf.CeilToInt(secondsLeft).ToString();
        txtRevealTimer.color = secondsLeft <= 5f ? Color.red : Color.white;
    }

    public void ShowPlay(int found, int total, IReadOnlyList<CardBehaviour> cards)
    {
        HideAll();
        panelPlay?.SetActive(true);
        UpdatePairsCount(found, total);
        if (txtInstruction != null)
            txtInstruction.text = "Premi il tasto della carta da scoprire";
        CreateCardButtons(cards);
    }

    void CreateCardButtons(IReadOnlyList<CardBehaviour> cards)
    {
        ClearCardButtons();
        if (panelCardButtons == null) return;
        panelCardButtons.SetActive(true);

        var glg = panelCardButtons.GetComponent<GridLayoutGroup>()
               ?? panelCardButtons.AddComponent<GridLayoutGroup>();
        glg.constraint      = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = cards.Count <= 6 ? 3 : 5;
        glg.cellSize        = new Vector2(180f, 180f);
        glg.spacing         = new Vector2(20f, 20f);
        glg.childAlignment  = TextAnchor.MiddleCenter;

        foreach (var card in cards)
        {
            var btnGO = new GameObject($"Btn_{card.TargetName}");
            btnGO.transform.SetParent(panelCardButtons.transform, false);

            var img   = btnGO.AddComponent<Image>();
            img.color = new Color(0.25f, 0.45f, 0.85f, 0.85f);

            var btn = btnGO.AddComponent<Button>();
            CardBehaviour captured = card;
            btn.onClick.AddListener(() => { PlayClick(); captured.OnTapped(); });

            spawnedButtons.Add(btnGO);
        }
    }

    void ClearCardButtons()
    {
        foreach (var go in spawnedButtons)
            if (go != null) Destroy(go);
        spawnedButtons.Clear();
        panelCardButtons?.SetActive(false);
    }

    public void OnCardSelected(string targetName)
    {
        if (txtInstruction != null)
            txtInstruction.text = "Ora trova la carta abbinata";
    }

    public void ShowMatchFeedback(bool success)
    {
        if (panelFeedback == null) return;
        panelFeedback.SetActive(true);
        if (imgFeedbackBg != null)
            imgFeedbackBg.color = success ? colorMatch : colorMiss;
        if (txtFeedback != null)
            txtFeedback.text = success ? "Coppia trovata!" : "Riprova!";
        StopAllCoroutines();
        StartCoroutine(HideFeedbackAfter(1.0f));
    }

    public void ShowWin(int level, int pairs)
    {
        HideAll();
        panelWin?.SetActive(true);
        if (txtWinTitle  != null) txtWinTitle.text = "Livello completato!";
        if (txtWinSub    != null) txtWinSub.text   = $"Hai trovato tutte le {pairs} coppie!";
        if (btnNextLevel != null) btnNextLevel.gameObject.SetActive(level < 2);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    void UpdatePairsCount(int found, int total)
    {
        if (txtPairsFound != null)
            txtPairsFound.text = $"{found} / {total}";
    }

    void HideAll()
    {
        panelMenu?.SetActive(false);
        panelReveal?.SetActive(false);
        panelPlay?.SetActive(false);
        panelFeedback?.SetActive(false);
        panelWin?.SetActive(false);
        ClearCardButtons();
    }

    IEnumerator HideFeedbackAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        panelFeedback?.SetActive(false);
    }

    void OnNextLevel()
    {
        PlayClick();
        var gc = GameController.I;
        if (gc == null) return;
        int next = gc.CurrentLevel + 1;
        if (next <= 2) gc.StartLevel(next);
    }
}
