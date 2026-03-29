using System.Collections;
using UnityEngine;
using Vuforia;

[RequireComponent(typeof(ImageTargetBehaviour))]
public class CardBehaviour : MonoBehaviour
{
    public string TargetName { get; private set; }
    public bool   IsMatched  { get; set; } = false;

    [Header("Oggetto 3D")]
    public float objectHeightOffset = 0.04f;
    public float objectScale        = 0.06f;
    public float spawnDuration      = 0.35f;

    ImageTargetBehaviour itb;
    GameObject           spawnedObject;
    GameObject           assignedPrefab;
    Transform            anchor;
    BoxCollider          cardCollider;

    bool isCurrentlyTracked = false;
    bool isSelectedThisTurn = false;
    bool isHiding           = false;

    // ── Setup ─────────────────────────────────────────────────────────────────

    void Awake()
    {
        itb = GetComponent<ImageTargetBehaviour>();

        if (itb != null && !string.IsNullOrEmpty(itb.TargetName))
            TargetName = itb.TargetName.ToLower();

        Transform found = transform.Find("ObjectAnchor");
        if (found != null)
            anchor = found;
        else
        {
            anchor = new GameObject("ObjectAnchor").transform;
            anchor.SetParent(transform, false);
            anchor.localPosition = new Vector3(0, objectHeightOffset, 0);
        }

        cardCollider = GetComponent<BoxCollider>();
        if (cardCollider == null)
        {
            cardCollider = gameObject.AddComponent<BoxCollider>();
            cardCollider.size   = new Vector3(1f, 0.01f, 1f);
            cardCollider.center = Vector3.zero;
        }
        cardCollider.enabled = false;
    }

    void Start()
    {
        if (string.IsNullOrEmpty(TargetName) && itb != null)
            TargetName = itb.TargetName.ToLower();

        itb.OnTargetStatusChanged += OnStatusChanged;
    }

    void OnDestroy()
    {
        if (itb != null)
            itb.OnTargetStatusChanged -= OnStatusChanged;
    }

    // ── Tracking Vuforia ──────────────────────────────────────────────────────

    void OnStatusChanged(ObserverBehaviour sender, TargetStatus status)
    {
        bool tracked = status.Status == Status.TRACKED
                    || status.Status == Status.EXTENDED_TRACKED;

        bool wasTracked    = isCurrentlyTracked;
        isCurrentlyTracked = tracked;
        cardCollider.enabled = tracked;

        if (tracked && !wasTracked)
            OnCardGained();

        if (!tracked && wasTracked)
            OnCardLost();
    }

    void OnCardGained()
    {
        // Durante Reveal: se l'oggetto è stato distrutto (o non ancora spawnato),
        // rispawnalo. Copre anche il caso in cui Vuforia disabiliti i figli dell'ImageTarget.
        // NOTA: usiamo State == Reveal esatto — non rientra nel gap Reveal→Play (0.4s)
        // perché in quel gap HideAllObjects() ha già distrutto gli oggetti e lo stato
        // cambia subito dopo; ma aggiungiamo il guard IsMatched per non rispawnare
        // carte già abbinate durante Play.
        var gc = GameController.I;
        if (gc == null) return;
        if (gc.State != GameController.GameState.Reveal) return;
        if (IsMatched) return;
        if (assignedPrefab != null && spawnedObject == null && !isHiding)
            ShowObject();
    }

    void OnCardLost()
    {
        if (IsMatched) return;
        if (isSelectedThisTurn) return;

        // Durante Reveal l'oggetto deve restare vivo: l'utente deve poter
        // allontanare la camera e tornare sulla carta senza perdere l'oggetto.
        var gc = GameController.I;
        if (gc != null && gc.State == GameController.GameState.Reveal) return;

        HideObject();
    }

    // ── Tap ───────────────────────────────────────────────────────────────────

    public void OnTapped()
    {
        var gc = GameController.I;
        if (gc == null) return;
        if (gc.State != GameController.GameState.Play) return;
        if (IsMatched) return;
        if (isSelectedThisTurn) return;

        isSelectedThisTurn = true;
        AudioManager.I?.PlaySFX(AudioManager.I?.sfxCardFlip);
        ShowObject();
        gc.OnCardDetected(TargetName);
    }

    // ── API pubblica (CardManager / GameController) ───────────────────────────

    public void SetActive(bool active)
    {
        gameObject.SetActive(active);
        IsMatched            = false;
        isSelectedThisTurn   = false;
        isCurrentlyTracked   = false;
        isHiding             = false;
        cardCollider.enabled = false;
        if (spawnedObject != null) { Destroy(spawnedObject); spawnedObject = null; }
    }

    public void ResetTurn()
    {
        isSelectedThisTurn = false;
        if (!IsMatched) HideObject();
    }

    public void AssignPrefab(GameObject prefab)
    {
        assignedPrefab = prefab;
    }

    public void ShowObject()
    {
        if (assignedPrefab == null) return;
        if (spawnedObject != null) return;
        if (isHiding)
        {
            // Lascia che ScaleOut si auto-concluda; segniamo solo il flag
            // per evitare di avviare due ScaleOut sovrapposti.
            isHiding = false;
        }

        var gc = GameController.I;
        if (gc != null && gc.State == GameController.GameState.Reveal)
        {
            AudioManager.I?.PlaySFX(AudioManager.I?.sfxCardReveal);
            VFXManager.I?.PlayCardReveal(transform.position + Vector3.up * 0.05f);
        }

        spawnedObject = Instantiate(assignedPrefab, anchor.position, anchor.rotation, anchor);
        spawnedObject.transform.localPosition = Vector3.zero;
        spawnedObject.transform.localScale    = Vector3.zero;

        if (spawnedObject.GetComponent<ObjectPresenter>() == null)
            spawnedObject.AddComponent<ObjectPresenter>();

        StartCoroutine(ScaleIn(spawnedObject));
    }

    public void HideObject()
    {
        if (spawnedObject == null && !isHiding) return;
        var obj = spawnedObject;
        spawnedObject = null;
        isHiding = true;
        StartCoroutine(ScaleOut(obj));
    }

    // ── Animazioni ────────────────────────────────────────────────────────────

    IEnumerator ScaleIn(GameObject obj)
    {
        float t = 0f;
        Vector3 target = Vector3.one * objectScale;
        while (t < spawnDuration)
        {
            if (obj == null) yield break;
            t += Time.deltaTime;
            obj.transform.localScale = target * (1f - Mathf.Pow(1f - t / spawnDuration, 3f));
            yield return null;
        }
        if (obj != null) obj.transform.localScale = target;
    }

    IEnumerator ScaleOut(GameObject obj)
    {
        float t = 0f, dur = spawnDuration * 0.6f;
        Vector3 start = obj != null ? obj.transform.localScale : Vector3.zero;
        while (t < dur)
        {
            if (obj == null) { isHiding = false; yield break; }
            t += Time.deltaTime;
            obj.transform.localScale = start * Mathf.Pow(1f - t / dur, 2f);
            yield return null;
        }
        if (obj != null) Destroy(obj);
        isHiding = false;
    }
}
