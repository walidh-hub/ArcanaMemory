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
    bool isHiding           = false;   // FIX BUG #2: blocca ShowObject() durante ScaleOut

    // ── Setup ─────────────────────────────────────────────────────────────────

    void Awake()
    {
        itb = GetComponent<ImageTargetBehaviour>();

        // FIX BUG #1: lettura null-safe — Vuforia potrebbe non aver ancora
        // inizializzato TargetName se l'oggetto era disattivo al load.
        // Il fallback definitivo è in Start().
        if (itb != null && !string.IsNullOrEmpty(itb.TargetName))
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
        // FIX BUG #1: secondo tentativo lettura TargetName prima di sottoscrivere
        // l'evento (necessario se Awake() è girato con l'oggetto ancora disattivo)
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

        // FIX BUG #2: rimosso l'auto-show durante Reveal — era ridondante
        // (ShowAllObjects() lo gestisce già) e causava race condition con ScaleOut.
        // ShowObject() viene chiamato esclusivamente da ShowAllObjects() e OnTapped().

        if (!tracked && wasTracked)
            OnCardLost();
    }

    void OnCardLost()
    {
        if (IsMatched) return;
        if (isSelectedThisTurn) return;
        HideObject();
    }

    // ── Tap ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// Chiamato dal bottone UI quando l'utente tocca questa carta.
    /// Richiede che la carta sia attualmente tracciata da Vuforia.
    /// </summary>
    public void OnTapped()
    {
        var gc = GameController.I;
        if (gc == null) return;
        if (gc.State != GameController.GameState.Play) return;

        if (IsMatched) return;
        if (isSelectedThisTurn) return;
        if (!isCurrentlyTracked) return;

        isSelectedThisTurn = true;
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
        isHiding             = false;   // FIX BUG #2: reset al cambio di stato livello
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
        if (spawnedObject  != null) return;
        if (isHiding)              return;   // FIX BUG #2: ScaleOut ancora in corso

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
        if (spawnedObject == null && !isHiding) return;
        var obj = spawnedObject;
        spawnedObject = null;
        isHiding = true;   // FIX BUG #2: blocca ShowObject() finché ScaleOut non finisce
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
        isHiding = false;   // FIX BUG #2: animazione terminata, ora ShowObject() può girare
    }
}
