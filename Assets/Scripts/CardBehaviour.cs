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
        {
            TargetName = itb.TargetName.ToLower();
            Debug.Log($"[{Time.time:F2}] [CB] Awake: '{gameObject.name}' → TargetName='{TargetName}'");
        }
        else
        {
            Debug.LogError($"[{Time.time:F2}] [CB] WARNING: TargetName is empty on {gameObject.name} — Vuforia may not have initialised yet");
        }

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
        {
            TargetName = itb.TargetName.ToLower();
            Debug.Log($"[{Time.time:F2}] [CB] Start fallback: '{gameObject.name}' → TargetName='{TargetName}'");
        }

        if (string.IsNullOrEmpty(TargetName))
            Debug.LogError($"[{Time.time:F2}] [CB] WARNING: TargetName STILL empty after Start() on {gameObject.name}!");

        itb.OnTargetStatusChanged += OnStatusChanged;
        Debug.Log($"[{Time.time:F2}] [CB] '{TargetName}' subscribed to OnTargetStatusChanged");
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

        Debug.Log($"[{Time.time:F2}] [CB] OnStatusChanged: '{TargetName}' status={status.Status} wasTracked={wasTracked} → isTracked={tracked}");

        // Update overlay
        DebugOverlay.SetTracked(TargetName, tracked);

        if (tracked && !wasTracked)
        {
            Debug.Log($"[{Time.time:F2}] [CB] '{TargetName}' GAINED tracking");
            DebugOverlay.SetLastEvent($"tracking gained: {TargetName}");
        }

        if (!tracked && wasTracked)
        {
            Debug.Log($"[{Time.time:F2}] [CB] '{TargetName}' LOST tracking → calling OnCardLost");
            DebugOverlay.SetLastEvent($"tracking lost: {TargetName}");
            OnCardLost();
        }
    }

    void OnCardLost()
    {
        if (IsMatched)
        {
            Debug.Log($"[{Time.time:F2}] [CB] OnCardLost('{TargetName}'): SKIP — card is matched");
            return;
        }
        if (isSelectedThisTurn)
        {
            Debug.Log($"[{Time.time:F2}] [CB] OnCardLost('{TargetName}'): SKIP — selected this turn");
            return;
        }
        Debug.Log($"[{Time.time:F2}] [CB] OnCardLost('{TargetName}'): hiding object");
        HideObject();
    }

    // ── Tap ───────────────────────────────────────────────────────────────────

    public void OnTapped()
    {
        var gc = GameController.I;
        Debug.Log($"[{Time.time:F2}] [CB] OnTapped('{TargetName}') — isTracked={isCurrentlyTracked}, isSelected={isSelectedThisTurn}, isMatched={IsMatched}, state={(gc != null ? gc.State.ToString() : "GC_NULL")}");

        if (gc == null)
        {
            Debug.LogWarning($"[{Time.time:F2}] [CB] OnTapped ABORT: GameController.I is NULL");
            return;
        }
        if (gc.State != GameController.GameState.Play)
        {
            Debug.Log($"[{Time.time:F2}] [CB] OnTapped SKIP: state is {gc.State}, not Play");
            return;
        }
        if (IsMatched)
        {
            Debug.Log($"[{Time.time:F2}] [CB] OnTapped SKIP: already matched");
            return;
        }
        if (isSelectedThisTurn)
        {
            Debug.Log($"[{Time.time:F2}] [CB] OnTapped SKIP: already selected this turn");
            return;
        }
        if (!isCurrentlyTracked)
        {
            Debug.LogWarning($"[{Time.time:F2}] [CB] OnTapped SKIP: '{TargetName}' NOT currently tracked by Vuforia");
            DebugOverlay.SetLastEvent($"tap REJECTED: {TargetName} not tracked");
            return;
        }

        isSelectedThisTurn = true;
        Debug.Log($"[{Time.time:F2}] [CB] OnTapped ACCEPTED: '{TargetName}' — showing object + notifying GC");
        DebugOverlay.SetLastEvent($"tap accepted: {TargetName}");
        AudioManager.I?.PlaySFX(AudioManager.I?.sfxCardFlip);
        ShowObject();
        gc.OnCardDetected(TargetName);
    }

    // ── API pubblica (CardManager / GameController) ───────────────────────────

    public void SetActive(bool active)
    {
        Debug.Log($"[{Time.time:F2}] [CB] SetActive({active}): '{TargetName ?? gameObject.name}'");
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
        Debug.Log($"[{Time.time:F2}] [CB] ResetTurn: '{TargetName}'");
        isSelectedThisTurn = false;
        if (!IsMatched) HideObject();
    }

    public void AssignPrefab(GameObject prefab)
    {
        assignedPrefab = prefab;
        Debug.Log($"[{Time.time:F2}] [CB] AssignPrefab: '{TargetName}' → '{(prefab != null ? prefab.name : "NULL")}'");
    }

    public void ShowObject()
    {
        if (assignedPrefab == null)
        {
            Debug.LogWarning($"[{Time.time:F2}] [CB] ShowObject('{TargetName}'): SKIP — assignedPrefab is null");
            return;
        }
        if (spawnedObject != null)
        {
            Debug.Log($"[{Time.time:F2}] [CB] ShowObject('{TargetName}'): SKIP — already visible");
            return;
        }
        if (isHiding)
        {
            Debug.Log($"[{Time.time:F2}] [CB] ShowObject('{TargetName}'): SKIP — ScaleOut in progress (isHiding=true)");
            return;
        }

        var gc = GameController.I;
        if (gc != null && gc.State == GameController.GameState.Reveal)
        {
            AudioManager.I?.PlaySFX(AudioManager.I?.sfxCardReveal);
            VFXManager.I?.PlayCardReveal(transform.position + Vector3.up * 0.05f);
        }

        Debug.Log($"[{Time.time:F2}] [CB] ShowObject: '{TargetName}' → instantiating prefab '{assignedPrefab.name}'");
        DebugOverlay.SetLastEvent($"show: {TargetName} ({assignedPrefab.name})");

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
        if (spawnedObject == null && !isHiding)
        {
            Debug.Log($"[{Time.time:F2}] [CB] HideObject('{TargetName}'): SKIP — nothing to hide");
            return;
        }
        Debug.Log($"[{Time.time:F2}] [CB] HideObject: '{TargetName}' → starting ScaleOut");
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
