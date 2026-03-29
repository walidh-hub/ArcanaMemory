using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CardManager : MonoBehaviour
{
    [Header("Oggetti 3D (Prefab dal Mega Fantasy Pack)")]
    public List<GameObject> objectPrefabs = new List<GameObject>();

    [Header("ImageTarget — tutti e 20")]
    public List<CardBehaviour> allCards = new List<CardBehaviour>();

    // ── Stato interno ─────────────────────────────────────────────────────────
    Dictionary<string, int>     cardToPairMap = new Dictionary<string, int>();
    Dictionary<int, GameObject> pairToPrefab  = new Dictionary<int, GameObject>();
    List<CardBehaviour>         activeCards   = new List<CardBehaviour>();

    public IReadOnlyList<CardBehaviour> ActiveCards => activeCards;

    static readonly int[] cardsPerLevel = { 6, 10, 20 };

    // ── Awake ─────────────────────────────────────────────────────────────────

    void Awake()
    {
        Debug.Log($"[{Time.time:F2}] [CM] Awake — allCards.Count={allCards.Count}, objectPrefabs.Count={objectPrefabs.Count}");

        if (allCards == null || allCards.Count == 0)
        {
            allCards = new List<CardBehaviour>(FindObjectsByType<CardBehaviour>(FindObjectsSortMode.None));
            Debug.LogWarning($"[{Time.time:F2}] [CM] allCards was empty! FindObjectsByType found {allCards.Count} CardBehaviours");
        }

        // Log each card found
        for (int i = 0; i < allCards.Count; i++)
        {
            var c = allCards[i];
            Debug.Log($"[{Time.time:F2}] [CM]   allCards[{i}] = {(c != null ? c.gameObject.name : "NULL")}");
        }
    }

    // ── API pubblica ──────────────────────────────────────────────────────────

    public Dictionary<string, int> SetupLevel(int levelIndex, int numPairs)
    {
        int numCards = cardsPerLevel[Mathf.Clamp(levelIndex, 0, 2)];
        Debug.Log($"[{Time.time:F2}] [CM] ═══ SetupLevel(level={levelIndex}, numPairs={numPairs}, numCards={numCards}) ═══");

        if (allCards.Count == 0)
        {
            Debug.LogError($"[{Time.time:F2}] [CM] ERROR: allCards is EMPTY! Cannot setup level. Returning empty map.");
            DebugOverlay.SetLastEvent("ERROR: allCards empty!");
            return new Dictionary<string, int>();
        }

        Debug.Log($"[{Time.time:F2}] [CM] Deactivating all {allCards.Count} cards...");
        foreach (var card in allCards)
            card.SetActive(false);

        activeCards = allCards.Take(numCards).ToList();
        Debug.Log($"[{Time.time:F2}] [CM] Activating {activeCards.Count} cards for level {levelIndex}");
        foreach (var card in activeCards)
            card.SetActive(true);

        // Log cards with empty TargetName
        int emptyCount = 0;
        foreach (var c in activeCards)
        {
            if (string.IsNullOrEmpty(c.TargetName))
            {
                emptyCount++;
                Debug.LogError($"[{Time.time:F2}] [CM] ERROR: TargetName vuoto su '{c.gameObject.name}'");
            }
        }
        if (emptyCount > 0)
            DebugOverlay.SetLastEvent($"ERROR: {emptyCount} cards with empty TargetName!");

        var shuffled = activeCards
            .Where(c => !string.IsNullOrEmpty(c.TargetName))
            .OrderBy(_ => Random.value)
            .ToList();

        Debug.Log($"[{Time.time:F2}] [CM] Cards with valid TargetName: {shuffled.Count}/{activeCards.Count}");

        cardToPairMap.Clear();
        Debug.Log($"[{Time.time:F2}] [CM] ─── PAIR MAP ───");
        for (int i = 0; i < shuffled.Count; i++)
        {
            string key = shuffled[i].TargetName;
            cardToPairMap[key] = i / 2;
            Debug.Log($"[{Time.time:F2}] [CM]   {key,-20} → pair {i / 2}");
        }

        var shuffledPrefabs = objectPrefabs
            .OrderBy(_ => Random.value)
            .Take(numPairs)
            .ToList();

        pairToPrefab.Clear();
        Debug.Log($"[{Time.time:F2}] [CM] ─── PREFAB MAP ───");
        for (int p = 0; p < numPairs; p++)
        {
            pairToPrefab[p] = shuffledPrefabs[p];
            Debug.Log($"[{Time.time:F2}] [CM]   pair {p} → prefab '{shuffledPrefabs[p].name}'");
        }

        Debug.Log($"[{Time.time:F2}] [CM] Assigning prefabs to cards...");
        foreach (var card in activeCards)
        {
            if (string.IsNullOrEmpty(card.TargetName)) continue;
            int pairId = cardToPairMap[card.TargetName];
            var prefab = pairToPrefab[pairId];
            card.AssignPrefab(prefab);
            Debug.Log($"[{Time.time:F2}] [CM]   {card.TargetName} → pair {pairId} → prefab '{prefab.name}'");
        }

        DebugOverlay.SetLastEvent($"level {levelIndex} setup: {shuffled.Count} cards, {numPairs} pairs");
        Debug.Log($"[{Time.time:F2}] [CM] ═══ SetupLevel complete ═══");
        return cardToPairMap;
    }

    public void ShowAllObjects()
    {
        Debug.Log($"[{Time.time:F2}] [CM] ShowAllObjects() — {activeCards.Count} active cards");
        DebugOverlay.SetLastEvent($"show all objects ({activeCards.Count} cards)");
        foreach (var card in activeCards)
            card.ShowObject();
    }

    public void HideAllObjects()
    {
        int count = activeCards.Count(c => !c.IsMatched);
        Debug.Log($"[{Time.time:F2}] [CM] HideAllObjects() — hiding {count} unmatched cards");
        DebugOverlay.SetLastEvent($"hide all objects ({count} unmatched)");
        foreach (var card in activeCards)
            if (!card.IsMatched)
                card.HideObject();
    }

    public void ShowObjectsForCards(List<string> targetNames)
    {
        Debug.Log($"[{Time.time:F2}] [CM] ShowObjectsForCards: [{string.Join(", ", targetNames)}]");
        var namesLower = targetNames.Select(n => n.ToLower()).ToList();
        foreach (var card in activeCards)
            if (namesLower.Contains(card.TargetName.ToLower()))
            {
                card.IsMatched = true;
                card.ShowObject();
                Debug.Log($"[{Time.time:F2}] [CM]   marked as matched + showing: {card.TargetName}");
            }
    }

    public void ResetTurnOnCards(List<string> targetNames)
    {
        Debug.Log($"[{Time.time:F2}] [CM] ResetTurnOnCards: [{string.Join(", ", targetNames)}]");
        var namesLower = targetNames.Select(n => n.ToLower()).ToList();
        foreach (var card in activeCards)
            if (namesLower.Contains(card.TargetName.ToLower()))
            {
                card.ResetTurn();
                Debug.Log($"[{Time.time:F2}] [CM]   reset: {card.TargetName}");
            }
    }

    public void ResetTurnOnAllCards()
    {
        Debug.Log($"[{Time.time:F2}] [CM] ResetTurnOnAllCards() — {activeCards.Count} cards");
        foreach (var card in activeCards)
            card.ResetTurn();
    }
}
