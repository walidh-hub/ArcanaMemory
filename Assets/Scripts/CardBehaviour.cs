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

    // ── Setup ─────────────────────────────────────────────────────────────────

    void Awake()
    {
        itb        = GetComponent<ImageTargetBehaviour>();
        TargetName = itb.TargetName.ToLower();

        // Anchor per l'oggetto 3D
        Transform found = transform.Find("ObjectAnchor");
        if (found != null)
            anchor = found;
        else
        {
            anchor = new GameObject("ObjectAnchor").transform;
            anchor.SetParent(transform, false);
            anchor.localPosition = new Vector3(0, objectHeightOffset, 0);
        }

        // Collider piatto sulla carta per intercettare il raycast del tap.
        // Vuforia scala l'ImageTarget in base alla Width impostata nell'Inspector,
        // quindi un BoxCollider 1×1×0.01 copre esattamente la carta.
        cardCollider = GetComponent<BoxCollider>();
        if (cardCollider == null)
        {
            cardCollider = gameObject.AddComponent<BoxCollider>();
            cardCollider.size   = new Vector3(1f, 0.01f, 1f);
            cardCollider.center = Vector3.zero;
        }
        // Il collider è attivo solo quando la carta è tracciata (lo gestiamo sotto)
        cardCollider.enabled = false;
    }

    void Start()
    {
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

        // NUOVO: se siamo in Reveal e la carta viene rilevata, mostra l'oggetto
        if (tracked && !wasTracked)
        {
            var gc = GameController.I;
            if (gc != null && gc.State == GameController.GameState.Reveal)
                ShowObject();
        }

        if (!tracked && wasTracked)
            OnCardLost();
    }

    void OnCardLost()
    {
        // Se la carta è abbinata, l'oggetto rimane visibile
        if (IsMatched) return;
        // Se è stata selezionata in questo turno, rimane visibile
        if (isSelectedThisTurn) return;
        // Altrimenti nascondi (la carta è uscita dalla camera prima di essere tappata)
        HideObject();
    }

    // ── Tap ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// Chiamato da InputHandler quando l'utente tocca questa carta.
    /// </summary>
    public void OnTapped()
    {
        var gc = GameController.I;
        if (gc == null) return;
        if (gc.State != GameController.GameState.Play) return;

        // Carta già abbinata o già selezionata in questo turno: ignora
        if (IsMatched) return;
        if (isSelectedThisTurn) return;

        // La carta deve essere visibile dalla camera per poter essere tappata
        if (!isCurrentlyTracked) return;

        // Scopri la carta
        isSelectedThisTurn = true;
        ShowObject();

        // Notifica il controller — lui conta le carte e gestisce CHECK
        gc.OnCardDetected(TargetName);
    }

    // ── API pubblica (CardManager / GameController) ───────────────────────────

    public void SetActive(bool active)
    {
        gameObject.SetActive(active);
        IsMatched          = false;
        isSelectedThisTurn = false;
        isCurrentlyTracked = false;
        cardCollider.enabled = false;
        if (spawnedObject != null) { Destroy(spawnedObject); spawnedObject = null; }
    }

    public void ResetTurn()
    {
        isSelectedThisTurn = false;
        if (!IsMatched) HideObject();
    }

    public void AssignPrefab(GameObject prefab) => assignedPrefab = prefab;

    public void ShowObject()
    {
        if (assignedPrefab == null) return;
        if (spawnedObject  != null) return; // già visibile

        spawnedObject = Instantiate(
            assignedPrefab,
            anchor.position,
            anchor.rotation,
            anchor);

        spawnedObject.transform.localPosition = Vector3.zero;
        spawnedObject.transform.localScale    = Vector3.zero;

        if (spawnedObject.GetComponent<ObjectPresenter>() == null)
            spawnedObject.AddComponent<ObjectPresenter>();

        StartCoroutine(ScaleIn(spawnedObject));
    }

    public void HideObject()
    {
        if (spawnedObject == null) return;
        var obj = spawnedObject;
        spawnedObject = null;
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
        Vector3 start = obj.transform.localScale;
        while (t < dur)
        {
            if (obj == null) yield break;
            t += Time.deltaTime;
            obj.transform.localScale = start * Mathf.Pow(1f - t / dur, 2f);
            yield return null;
        }
        if (obj != null) Destroy(obj);
    }
}
