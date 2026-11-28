using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// MapNodeView / MapProgressVisuals より先に、解放演出待ちの表示を準備する。
[DefaultExecutionOrder(-200)]
public class MapUnlockSequence : MonoBehaviour
{
    [Serializable]
    private class UnlockEntry
    {
        public MapNode node;
        [Tooltip("このステージを覆う雲だけをまとめた UI オブジェクト。ノード自体は含めません。")]
        public RectTransform cloudRoot;
        [Tooltip("空なら Node に付いている MapNodeView を使います。")]
        public MapNodeView nodeView;
        [Tooltip("雲が消えながら動く距離。UI の座標単位です。")]
        public Vector2 cloudDrift = new Vector2(0f, 24f);

        [NonSerialized] public CanvasGroup group;
        [NonSerialized] public Vector2 cloudStartPosition;
        [NonSerialized] public bool cached;
    }

    [Header("Cinemachine の追従先")]
    [Tooltip("Cinemachine の Tracking Target / Follow に設定した視点用オブジェクトです。")]
    [SerializeField] private MapCameraTarget cameraTarget;
    [SerializeField] private MapMover mapMover;

    [Header("解放演出（上から順番に再生）")]
    [SerializeField] private List<UnlockEntry> unlocks = new List<UnlockEntry>();
    [SerializeField, Min(0f)] private float entryDelay = 0.35f;
    [SerializeField, Min(0f)] private float panSeconds = 0.8f;
    [SerializeField, Min(0f)] private float focusHoldSeconds = 0.2f;
    [SerializeField, Min(0f)] private float cloudFadeSeconds = 1.2f;
    [SerializeField, Min(0f)] private float revealHoldSeconds = 0.5f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip unlockSound;

    private readonly List<UnlockEntry> validEntries = new List<UnlockEntry>();
    private readonly List<UnlockEntry> pending = new List<UnlockEntry>();
    private Coroutine routine;
    private bool controlsLocked;
    private bool previousInputLock;
    private bool cameraOverrideStarted;

    public bool IsPlaying => controlsLocked;

    private void OnEnable()
    {
        if (mapMover == null) mapMover = FindFirstObjectByType<MapMover>();
        if (!ValidateReferences())
        {
            enabled = false;
            return;
        }

        validEntries.Clear();
        pending.Clear();
        HashSet<int> ids = new HashSet<int>();

        foreach (UnlockEntry entry in unlocks)
        {
            if (entry == null || entry.node == null || entry.cloudRoot == null)
            {
                Debug.LogWarning("MapUnlockSequence: Unlocks の Node と Cloud Root が未設定です。", this);
                continue;
            }

            bool overlaps = false;
            foreach (UnlockEntry other in validEntries)
            {
                if (entry.cloudRoot.IsChildOf(other.cloudRoot) || other.cloudRoot.IsChildOf(entry.cloudRoot))
                    overlaps = true;
            }
            if (entry.node.nodeId < 0 || ids.Contains(entry.node.nodeId) || overlaps ||
                entry.node.transform.IsChildOf(entry.cloudRoot) ||
                transform.IsChildOf(entry.cloudRoot))
            {
                Debug.LogError("MapUnlockSequence: Node Id の重複、Cloud Root の重複、親子関係を確認してください。雲の中にノードや演出管理オブジェクトを入れないでください。", entry.node);
                continue;
            }

            ids.Add(entry.node.nodeId);
            if (entry.nodeView == null) entry.nodeView = entry.node.GetComponent<MapNodeView>();
            if (!entry.cached)
            {
                entry.cloudStartPosition = entry.cloudRoot.anchoredPosition;
                entry.cached = true;
            }
            entry.group = entry.cloudRoot.GetComponent<CanvasGroup>();
            if (entry.group == null) entry.group = entry.cloudRoot.gameObject.AddComponent<CanvasGroup>();
            entry.group.blocksRaycasts = false;
            entry.group.interactable = false;
            foreach (Graphic graphic in entry.cloudRoot.GetComponentsInChildren<Graphic>(true))
            {
                graphic.raycastTarget = false;
                graphic.enabled = true;
            }

            validEntries.Add(entry);
            bool shouldPlay = entry.node.IsUnlocked && HasRequirements(entry.node) &&
                !entry.node.IsCleared && !GameProgress.HasShownMapUnlock(entry.node.nodeId);
            if (entry.nodeView != null) entry.nodeView.SetUnlockPresentationPending(shouldPlay);
            SetCloud(entry, !entry.node.IsUnlocked || shouldPlay);
            if (shouldPlay) pending.Add(entry);
        }

        if (pending.Count == 0) return;
        LockControls();
        routine = StartCoroutine(PlayPending());
    }

    private bool ValidateReferences()
    {
        if (cameraTarget == null)
            return ReferenceError("Camera Target が未設定です。MapCameraTarget付きのオブジェクトを指定してください。");
        if (!cameraTarget.IsConfigured)
            return ReferenceError("参照先「" + cameraTarget.name + "」の Player が未設定、または追従先自身・その子が指定されています。元の主人公側のTransformを指定してください。");

        // このOnEnableは実行順-200、MapCameraTargetは-150。
        // isActiveAndEnabledは相手のOnEnable前にはfalseになるため使用しない。
        // 設定とHierarchy上の有効状態をそれぞれ直接調べる。
        if (!cameraTarget.enabled)
            return ReferenceError("参照先「" + cameraTarget.name + "」のMapCameraTargetコンポーネントがOFFです。");
        if (!cameraTarget.gameObject.activeInHierarchy)
            return ReferenceError("参照先「" + cameraTarget.name + "」自身、またはその親オブジェクトが非アクティブです。");
        if (mapMover == null)
            return ReferenceError("Map Mover が未設定で、有効なMapMoverも見つかりませんでした。対象をInspectorで指定してください。");
        return true;
    }

    private bool ReferenceError(string message)
    {
        // 同じスクリプトが複数配置されている場合も、エラー元を特定できるようにする。
        string path = name;
        for (Transform ancestor = transform.parent; ancestor != null; ancestor = ancestor.parent)
            path = ancestor.name + "/" + path;
        Debug.LogError("MapUnlockSequence [" + gameObject.scene.name + ":/" + path + "]: " + message, this);
        return false;
    }

    private static bool HasRequirements(MapNode node)
    {
        if (node.requiredNodes == null) return false;
        foreach (MapNode required in node.requiredNodes)
            if (required != null) return true;
        return false;
    }

    // MapProgressVisuals は、この演出が管理する雲を即座に切り替えない。
    public bool OwnsCloud(Transform target)
    {
        if (target == null) return false;
        foreach (UnlockEntry entry in validEntries)
            if (entry.cloudRoot != null && target.IsChildOf(entry.cloudRoot)) return true;
        return false;
    }

    private IEnumerator PlayPending()
    {
        // 他の Start（キャラクター位置復元など）と UI レイアウト更新を待つ。
        yield return null;
        Canvas.ForceUpdateCanvases();
        if (entryDelay > 0f) yield return new WaitForSecondsRealtime(entryDelay);
        if (!cameraTarget.BeginOverride())
        {
            Debug.LogWarning("MapUnlockSequence: 視点が別の演出で使用中です。", this);
            enabled = false;
            yield break;
        }
        cameraOverrideStarted = true;

        foreach (UnlockEntry entry in pending)
        {
            if (entry.node == null || entry.cloudRoot == null) continue;
            yield return PanTo(GetFocusPosition(entry.node));
            if (focusHoldSeconds > 0f) yield return new WaitForSecondsRealtime(focusHoldSeconds);
            if (audioSource != null && unlockSound != null) audioSource.PlayOneShot(unlockSound);
            yield return ClearCloud(entry);

            if (entry.nodeView != null) entry.nodeView.SetUnlockPresentationPending(false);
            SetCloud(entry, false);
            GameProgress.MarkMapUnlockShown(entry.node.nodeId);
            if (revealHoldSeconds > 0f) yield return new WaitForSecondsRealtime(revealHoldSeconds);
        }

        // 主人公は動かさず、視点だけ元の追従先へ戻す。
        yield return PanTo(cameraTarget.PlayerPosition);
        cameraTarget.EndOverride();
        cameraOverrideStarted = false;
        if (focusHoldSeconds > 0f) yield return new WaitForSecondsRealtime(focusHoldSeconds);
        RestoreControls();
        routine = null;
    }

    private Vector3 GetFocusPosition(MapNode node)
    {
        Vector3 point = node.transform.position;
        // 2D マップの UI 描画順による Z の差でカメラの奥行きが変わらないようにする。
        point.z = cameraTarget.transform.position.z;
        return point;
    }

    private IEnumerator PanTo(Vector3 target)
    {
        Vector3 from = cameraTarget.transform.position;
        float elapsed = 0f;
        while (elapsed < panSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / panSeconds));
            cameraTarget.SetOverridePosition(Vector3.Lerp(from, target, t));
            yield return null;
        }
        cameraTarget.SetOverridePosition(target);
    }

    private IEnumerator ClearCloud(UnlockEntry entry)
    {
        float elapsed = 0f;
        while (elapsed < cloudFadeSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / cloudFadeSeconds));
            entry.group.alpha = 1f - t;
            entry.cloudRoot.anchoredPosition = entry.cloudStartPosition + entry.cloudDrift * t;
            yield return null;
        }
        entry.group.alpha = 0f;
    }

    private static void SetCloud(UnlockEntry entry, bool visible)
    {
        if (entry.cloudRoot == null) return;
        entry.cloudRoot.anchoredPosition = entry.cloudStartPosition;
        entry.group.alpha = visible ? 1f : 0f;
        entry.cloudRoot.gameObject.SetActive(visible);
    }

    private void LockControls()
    {
        controlsLocked = true;
        previousInputLock = mapMover.IsInputLocked;
        mapMover.SetInputLocked(true);
    }

    private void RestoreControls()
    {
        if (!controlsLocked) return;
        if (mapMover != null) mapMover.SetInputLocked(previousInputLock);
        controlsLocked = false;
    }

    private void OnDisable()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (cameraOverrideStarted && cameraTarget != null) cameraTarget.EndOverride();
        cameraOverrideStarted = false;
        RestoreControls();
        foreach (UnlockEntry entry in validEntries)
            if (entry.nodeView != null) entry.nodeView.SetUnlockPresentationPending(false);
        // 視聴済みの保存はしない。中断された演出は次のマップ入場で再生される。
    }
}
