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
    Dictionary<string, int>  cardToPairMap = new Dictionary<string, int>();
    Dictionary<int, GameObject> pairToPrefab = new Dictionary<int, GameObject>();
    List<CardBehaviour> activeCards = new List<CardBehaviour>();

    public IReadOnlyList<CardBehaviour> ActiveCards => activeCards;

    static readonly int[] cardsPerLevel = { 6, 10, 20 };

    // ── API pubblica ──────────────────────────────────────────────────────────

    public Dictionary<string, int> SetupLevel(int levelIndex, int numPairs)
    {
        int numCards = cardsPerLevel[Mathf.Clamp(levelIndex, 0, 2)];

        foreach (var card in allCards)
            card.SetActive(false);

        activeCards = allCards.Take(numCards).ToList();
        foreach (var card in activeCards)
            card.SetActive(true);

        var shuffled = activeCards.OrderBy(_ => Random.value).ToList();
        cardToPairMap.Clear();
        for (int i = 0; i < shuffled.Count; i++)
        {
            // BUG FIX: chiave sempre lowercase per combaciare con OnCardDetected
            string key = shuffled[i].TargetName.ToLower();
            cardToPairMap[key] = i / 2;
            Debug.Log($"[CardManager] Coppia assegnata: {key} → pair {i / 2}");
        }

        var shuffledPrefabs = objectPrefabs
            .OrderBy(_ => Random.value)
            .Take(numPairs)
            .ToList();

        pairToPrefab.Clear();
        for (int p = 0; p < numPairs; p++)
            pairToPrefab[p] = shuffledPrefabs[p];

        foreach (var card in activeCards)
        {
            string key    = card.TargetName.ToLower();
            int pairId    = cardToPairMap[key];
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

    // Nasconde gli oggetti di una coppia sbagliata e resetta lo stato del turno
    public void ResetTurnOnCards(List<string> targetNames)
    {
        var namesLower = targetNames.Select(n => n.ToLower()).ToList();
        foreach (var card in activeCards)
            if (namesLower.Contains(card.TargetName.ToLower()))
                card.ResetTurn();
    }

    // Reset di tutte le carte attive (usato in caso di errore)
    public void ResetTurnOnAllCards()
    {
        foreach (var card in activeCards)
            card.ResetTurn();
    }
}
