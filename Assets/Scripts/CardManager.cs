using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CardManager : MonoBehaviour
{
    [Header("Oggetti 3D (Prefab dal Mega Fantasy Pack)")]
    public List<GameObject> objectPrefabs = new List<GameObject>();

    [Header("ImageTarget — tutti e 20")]
    public List<CardBehaviour> allCards = new List<CardBehaviour>();

    Dictionary<string, int>     cardToPairMap = new Dictionary<string, int>();
    Dictionary<int, GameObject> pairToPrefab  = new Dictionary<int, GameObject>();
    List<CardBehaviour>         activeCards   = new List<CardBehaviour>();

    public IReadOnlyList<CardBehaviour> ActiveCards => activeCards;

    static readonly int[] cardsPerLevel = { 6, 10, 20 };

    void Awake()
    {
        if (allCards == null || allCards.Count == 0)
            allCards = new List<CardBehaviour>(FindObjectsByType<CardBehaviour>(FindObjectsSortMode.None));
    }

    // ── API pubblica ──────────────────────────────────────────────────────────

    public Dictionary<string, int> SetupLevel(int levelIndex, int numPairs)
    {
        int numCards = cardsPerLevel[Mathf.Clamp(levelIndex, 0, 2)];

        foreach (var card in allCards)
            card.SetActive(false);

        activeCards = allCards.Take(numCards).ToList();
        foreach (var card in activeCards)
            card.SetActive(true);

        var shuffled = activeCards
            .Where(c => !string.IsNullOrEmpty(c.TargetName))
            .OrderBy(_ => Random.value)
            .ToList();

        cardToPairMap.Clear();
        for (int i = 0; i < shuffled.Count; i++)
            cardToPairMap[shuffled[i].TargetName] = i / 2;

        var shuffledPrefabs = objectPrefabs
            .OrderBy(_ => Random.value)
            .Take(numPairs)
            .ToList();

        pairToPrefab.Clear();
        for (int p = 0; p < numPairs; p++)
            pairToPrefab[p] = shuffledPrefabs[p];

        foreach (var card in activeCards)
        {
            if (string.IsNullOrEmpty(card.TargetName)) continue;
            int pairId = cardToPairMap[card.TargetName];
            card.AssignPrefab(pairToPrefab[pairId]);
        }

        return cardToPairMap;
    }

    public void ShowAllObjects()
    {
        foreach (var card in activeCards)
            card.ShowObject();
    }

    public void HideAllObjects()
    {
        foreach (var card in activeCards)
            if (!card.IsMatched)
                card.HideObject();
    }

    public void ShowObjectsForCards(List<string> targetNames)
    {
        var namesLower = targetNames.Select(n => n.ToLower()).ToList();
        foreach (var card in activeCards)
            if (namesLower.Contains(card.TargetName.ToLower()))
            {
                card.IsMatched = true;
                card.ShowObject();
            }
    }

    public void ResetTurnOnCards(List<string> targetNames)
    {
        var namesLower = targetNames.Select(n => n.ToLower()).ToList();
        foreach (var card in activeCards)
            if (namesLower.Contains(card.TargetName.ToLower()))
                card.ResetTurn();
    }

    public void ResetTurnOnAllCards()
    {
        foreach (var card in activeCards)
            card.ResetTurn();
    }
}
