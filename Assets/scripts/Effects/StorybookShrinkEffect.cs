using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Revision 02: 縮小完了 → 保持 → フェードアウト。BGM切り替え付き。
// MeadowFinaleEffect の位置・大きさの補間を、絵本への縮小用に応用。
// 最終ステージの On Stage Completed → BeginShrink() を接続する。
// このコンポーネントは常に有効な独立したオブジェクトに付ける。
// WorldRoot: 完成した風景だけをまとめたUI。WorldFrameには全景の背景のRectTransformを指定。
// ペン・インク等は本の背景画像から除いた別Imageにして、既存のRevealで出現させる。
// EndingPuzzleRoot: 専用ManagerとStageSequenceと盤面UIをまとめ、最初は非アクティブ。
public sealed class StorybookShrinkEffect : MonoBehaviour
{
    [Header("Scene Objects")]
    [Tooltip("聖堂の背景・装飾・人物をまとめた WorldRoot の CanvasGroup。パズルは含めません。")]
    [SerializeField] private CanvasGroup worldGroup;
    [Tooltip("風景全体の範囲。WorldRoot内の480x270の背景ImageのRectTransformを指定。小さな装飾や100x100の空オブジェクトは指定しません。")]
    [SerializeField] private RectTransform worldFrame;
    [Tooltip("生成済みの絵本画像を表示する Image。WorldRoot より奥に置きます。")]
    [SerializeField] private Image bookImage;
    [Tooltip("絵本の挿絵部分に合わせた空の RectTransform。縮小先の位置と大きさです。")]
    [SerializeField] private RectTransform pageTarget;
    [Tooltip("最終ステージのパズルUIの CanvasGroup。クリアしたら消します。")]
    [SerializeField] private CanvasGroup stagePuzzleUI;
    [Tooltip("追加パズルの Manager / StageSequence / UI をまとめた非アクティブの親。")]
    [SerializeField] private GameObject endingPuzzleRoot;

    [Header("Timing")]
    [Tooltip("縮小を始める前の待機秒数。")]
    [SerializeField, Min(0f)] private float holdSeconds = 1f;
    [Tooltip("PageTargetまで縮小する秒数。この間は透明にしません。")]
    [SerializeField, Min(0f)] private float shrinkSeconds = 2f;
    [Tooltip("PageTargetに到着後、縮小した背景をそのまま表示する秒数。")]
    [SerializeField, Min(0f)] private float afterShrinkHoldSeconds = 1f;
    [Tooltip("保持後に背景を消すまでのフェード秒数。0なら即座に消します。")]
    [SerializeField, Min(0f)] private float fadeOutSeconds = 0.4f;

    [Header("BGM (Optional)")]
    [Tooltip("現在のBGMを再生しているAudioSource。本・風景・パズルの外に置きます。未設定ならBGMは変更しません。")]
    [SerializeField] private AudioSource bgmSource;
    [Tooltip("本が出るときに切り替える曲。Bgm Sourceと両方を指定してください。")]
    [SerializeField] private AudioClip bookBgm;
    [Tooltip("フェードアウト・フェードインそれぞれの秒数。0なら即時切り替え。")]
    [SerializeField, Min(0f)] private float bgmFadeSeconds = 0.6f;
    [SerializeField] private bool loopBookBgm = true;

    private bool started;

    private void Awake()
    {
        // Inspectorでも EndingPuzzleRoot をOFFにしておく。
        // その中の StageSequence.Start は縮小完了後の有効化で初めて動く。
        if (endingPuzzleRoot != null && !transform.IsChildOf(endingPuzzleRoot.transform))
            endingPuzzleRoot.SetActive(false);
        if (bookImage != null && !transform.IsChildOf(bookImage.transform))
            bookImage.gameObject.SetActive(false);
    }

    public void BeginShrink()
    {
        if (started || !isActiveAndEnabled) return;
        if (!ValidateSetup()) return;
        started = true;
        StartCoroutine(Shrink());
    }

    private bool ValidateSetup()
    {
        if (worldGroup == null || worldFrame == null || bookImage == null || pageTarget == null ||
            stagePuzzleUI == null || endingPuzzleRoot == null)
            return Error("Scene Objects の6項目をすべて設定してください。World Frameには全景の背景を指定します。");

        RectTransform world = worldGroup.transform as RectTransform;
        if (world == null || !(world.parent is RectTransform))
            return Error("WorldRoot は Canvas 内のUIとして作ってください。");
        if (!world.gameObject.activeInHierarchy)
            return Error("WorldRoot とその親を有効にしてください。");
        if (!worldFrame.IsChildOf(world) || worldFrame.rect.width <= 0f || worldFrame.rect.height <= 0f)
            return Error("World FrameにはWorldRoot自身、またはその子の全景の背景を指定してください。");
        if (!worldFrame.gameObject.activeInHierarchy || world.localScale.x <= 0f || world.localScale.y <= 0f)
            return Error("World Frameを有効にし、WorldRootのScale X/Yを正の値にしてください。");
        if (transform.IsChildOf(world) || transform.IsChildOf(endingPuzzleRoot.transform) ||
            transform.IsChildOf(bookImage.transform))
            return Error("このスクリプトは WorldRoot・BookImage・EndingPuzzleRoot の外に置いてください。");
        if (bookImage.transform.IsChildOf(world) || pageTarget.IsChildOf(world) ||
            endingPuzzleRoot.transform.IsChildOf(world) || stagePuzzleUI.transform.IsChildOf(world))
            return Error("WorldRoot には風景だけを入れ、本・パズル・縮小先は外に置いてください。");
        if (world.IsChildOf(stagePuzzleUI.transform) || bookImage.transform.IsChildOf(stagePuzzleUI.transform) ||
            endingPuzzleRoot.transform.IsChildOf(stagePuzzleUI.transform))
            return Error("StagePuzzleUI には元のパズルUIだけを入れてください。");
        if (world.IsChildOf(bookImage.transform) || world.IsChildOf(endingPuzzleRoot.transform) ||
            bookImage.transform.IsChildOf(endingPuzzleRoot.transform) ||
            pageTarget.IsChildOf(endingPuzzleRoot.transform))
            return Error("WorldRoot・BookImage・EndingPuzzleRootは別々に置き、PageTargetは本の下か独立して置いてください。");
        if (pageTarget.IsChildOf(stagePuzzleUI.transform) || transform.IsChildOf(stagePuzzleUI.transform))
            return Error("PageTargetとこのスクリプトは元のパズルUIの外に置いてください。");
        if ((bgmSource == null) != (bookBgm == null))
            return Error("Bgm SourceとBook Bgmは両方設定するか、両方未設定にしてください。");
        if (bgmSource != null && (!bgmSource.isActiveAndEnabled ||
            bgmSource.transform.IsChildOf(world) || bgmSource.transform.IsChildOf(bookImage.transform) ||
            bgmSource.transform.IsChildOf(stagePuzzleUI.transform) ||
            bgmSource.transform.IsChildOf(endingPuzzleRoot.transform)))
            return Error("Bgm Sourceは常に有効な独立したオブジェクトに置いてください。");
        return true;
    }

    private IEnumerator Shrink()
    {
        RectTransform world = (RectTransform)worldGroup.transform;
        RectTransform parent = (RectTransform)world.parent;
        // 先に表示してレイアウトを確定する。風景が全画面を覆っている間は見えない。
        bookImage.gameObject.SetActive(true);
        bookImage.enabled = true;
        Color bookColor = bookImage.color;
        bookColor.a = 1f;
        bookImage.color = bookColor;
        bookImage.raycastTarget = false;
        Canvas.ForceUpdateCanvases();

        // 異なるCanvasでも、画面上の位置を経由してWorldRootの親の座標にそろえる。
        if (!TryGetFrame(parent, out _) || !TryGetPage(parent, out _))
        {
            bookImage.gameObject.SetActive(false);
            started = false;
            yield break;
        }

        stagePuzzleUI.alpha = 0f;
        stagePuzzleUI.interactable = false;
        stagePuzzleUI.blocksRaycasts = false;
        worldGroup.interactable = false;
        worldGroup.blocksRaycasts = false;
        if (bgmSource != null) StartCoroutine(ChangeBgm());

        if (holdSeconds > 0f) yield return new WaitForSecondsRealtime(holdSeconds);
        Canvas.ForceUpdateCanvases();
        // 待機中に動く風景も、縮小開始時点の位置・実サイズから計算する。
        if (!TryGetFrame(parent, out Rect frame) || !TryGetPage(parent, out Rect page))
            yield break;
        Vector3 startPosition = world.localPosition;
        Vector3 startScale = world.localScale;
        float startAlpha = worldGroup.alpha;
        float ratio = Mathf.Min(1f, Mathf.Min(page.width / frame.width, page.height / frame.height));
        Vector3 targetScale = new Vector3(startScale.x * ratio, startScale.y * ratio, startScale.z);
        // Pivotや背景の中心がWorldRootの原点と違っていても、挿絵の中央へ合わせる。
        Vector2 offset = frame.center - (Vector2)startPosition;
        Vector2 targetCenter = page.center - offset * ratio;
        Vector3 targetPosition = new Vector3(targetCenter.x, targetCenter.y, startPosition.z);

        float elapsed = 0f;
        while (elapsed < shrinkSeconds)
        {
            float t = Mathf.Clamp01(elapsed / shrinkSeconds);
            float eased = t * t * (3f - 2f * t);
            world.localPosition = Vector3.Lerp(startPosition, targetPosition, eased);
            world.localScale = Vector3.Lerp(startScale, targetScale, eased);

            // 到着して保持が終わるまでは透明にしない。
            worldGroup.alpha = startAlpha;
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        world.localPosition = targetPosition;
        world.localScale = targetScale;
        worldGroup.alpha = startAlpha;

        // PageTargetに収まった風景を、指定秒数そのまま見せる。
        if (afterShrinkHoldSeconds > 0f)
            yield return new WaitForSecondsRealtime(afterShrinkHoldSeconds);

        // 保持が完了してから本の挿絵へフェードする。0秒なら即座に非表示。
        elapsed = 0f;
        while (elapsed < fadeOutSeconds)
        {
            float t = Mathf.Clamp01(elapsed / fadeOutSeconds);
            worldGroup.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        worldGroup.alpha = 0f;
        world.gameObject.SetActive(false);

        // 縮小・保持・非表示がすべて完了してから追加パズルを開始する。
        endingPuzzleRoot.SetActive(true);
    }

    private bool TryGetFrame(RectTransform parent, out Rect bounds)
    {
        var corners = new Vector3[4];
        worldFrame.GetWorldCorners(corners);
        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        foreach (Vector3 corner in corners)
        {
            Vector2 point = parent.InverseTransformPoint(corner);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return ValidSize(bounds) || Error("World Frameの幅・高さが0です。全景の背景を指定してください。");
    }

    private bool TryGetPage(RectTransform parent, out Rect bounds)
    {
        bounds = default;
        if (!pageTarget.gameObject.activeInHierarchy)
            return Error("PageTargetとその親を有効にしてください（Imageは不要です）。");
        if (!TryGetCanvasCamera(pageTarget, out Camera pageCamera) ||
            !TryGetCanvasCamera(parent, out Camera worldCamera)) return false;
        var corners = new Vector3[4];
        var points = new Vector2[4];
        pageTarget.GetWorldCorners(corners);
        for (int i = 0; i < 4; i++)
        {
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(pageCamera, corners[i]);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, worldCamera, out points[i]))
                return Error("PageTargetを変換できません。CanvasのRender Cameraを確認してください。");
        }
        // 回転したページの外接矩形には合わせない。ページの辺はWorldRootの親と平行にする。
        float tolerance = Mathf.Max(1f, (points[2] - points[0]).magnitude) * 0.0001f;
        if (Mathf.Abs(points[0].x - points[1].x) > tolerance ||
            Mathf.Abs(points[1].y - points[2].y) > tolerance ||
            Mathf.Abs(points[2].x - points[3].x) > tolerance ||
            Mathf.Abs(points[3].y - points[0].y) > tolerance)
            return Error("PageTargetとその親の回転を0にし、WorldRootの親と辺を平行にしてください。");
        Vector2 min = points[0];
        Vector2 max = points[0];
        foreach (Vector2 point in points) { min = Vector2.Min(min, point); max = Vector2.Max(max, point); }
        bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return ValidSize(bounds) || Error("PageTargetの幅・高さを正の値にしてください。");
    }

    private bool TryGetCanvasCamera(RectTransform rect, out Camera camera)
    {
        camera = null;
        Canvas canvas = rect.GetComponentInParent<Canvas>();
        if (canvas == null) return Error("風景とPageTargetはCanvas内に置いてください。");
        canvas = canvas.rootCanvas;
        if (canvas.renderMode == RenderMode.WorldSpace)
            return Error("この演出はScreen SpaceのCanvas用です。World Spaceには対応していません。");
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay) return true;
        camera = canvas.worldCamera;
        return camera != null || Error("Screen Space - CameraのCanvasにRender Cameraを設定してください。");
    }

    private static bool ValidSize(Rect rect)
    {
        return rect.width > 0.0001f && rect.height > 0.0001f &&
            !float.IsNaN(rect.width) && !float.IsNaN(rect.height) &&
            !float.IsInfinity(rect.width) && !float.IsInfinity(rect.height);
    }

    private IEnumerator ChangeBgm()
    {
        float volume = bgmSource.volume;
        if (bgmSource.isPlaying && bgmFadeSeconds > 0f)
            yield return FadeBgm(volume, 0f);
        bgmSource.Stop();
        bgmSource.clip = bookBgm;
        bgmSource.loop = loopBookBgm;
        bgmSource.volume = bgmFadeSeconds > 0f ? 0f : volume;
        bgmSource.Play();
        if (bgmFadeSeconds > 0f) yield return FadeBgm(0f, volume);
    }

    private IEnumerator FadeBgm(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < bgmFadeSeconds)
        {
            bgmSource.volume = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / bgmFadeSeconds));
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        bgmSource.volume = to;
    }

    private bool Error(string message)
    {
        Debug.LogError("StorybookShrinkEffect: " + message, this);
        return false;
    }
}
