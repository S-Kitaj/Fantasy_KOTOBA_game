using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 480x270 の Canvas 上で、窓の中の草原を画面いっぱいに広げる演出。
public class MeadowFinaleEffect : MonoBehaviour
{
    [SerializeField] private RectTransform windowMask;
    [Tooltip("Window Mask の子にある原っぱの Image。初期状態で非表示でも演出開始時に有効にします。")]
    [SerializeField] private Image meadowImage;
    [SerializeField] private Image outdoorHuu;
    [Header("Clear Panel")]
    [Tooltip("原っぱの演出後に表示する TutorialCompleteUI。sceneChanger を指定します。")]
    [SerializeField] private TutorialCompleteUI completeUI;
    [Tooltip("チュートリアルのクリアをマップ用に保存する StageClearRecorder。Node Id は家の MapNode と揃えます。")]
    [SerializeField] private StageClearRecorder clearRecorder;
    [Header("Puzzle Timing")]
    [SerializeField] private WordPuzzleManager puzzleManager;
    [SerializeField] private WordPuzzleStageData tutorialStage;
    [SerializeField, Min(0f)] private float windowPreviewSeconds = 2f;
    [Header("Images to Hide")]
    [Tooltip("原っぱが広がる間に消す、室内の日光のImage (taiyou)。")]
    [SerializeField] private Image taiyouImage;
    [SerializeField] private Vector2 windowPosition = new Vector2(355f, 185f);
    [SerializeField] private Vector2 windowSize = new Vector2(100f, 65f);
    [SerializeField] private Vector2 screenSize = new Vector2(480f, 270f);
    [SerializeField] private Vector2 huuStartPosition = new Vector2(170f, 72f);
    [SerializeField] private Vector2 huuEndPosition = new Vector2(175f, 55f);
    [SerializeField] private Vector2 huuStartSize = new Vector2(42f, 42f);
    [SerializeField] private Vector2 huuEndSize = new Vector2(24f, 24f);
    [SerializeField, Min(0f)] private float expandSeconds = 1.5f;
    [SerializeField, Min(0f)] private float holdSeconds = 0.5f;
    private float previewStartedAt = -1f;
    private bool clearPanelRequested;
    private bool clearRecorded;

    private void Awake()
    {
        FindMeadowImage();
        ResetView();
    }

    private void FindMeadowImage()
    {
        if (meadowImage != null || windowMask == null) return;

        // Source Image が設定されていても、この参照が空だと草原は有効にならない。
        Transform child = windowMask.Find("Harappa");
        if (child != null) meadowImage = child.GetComponent<Image>();
        if (meadowImage == null)
        {
            Image[] images = windowMask.GetComponentsInChildren<Image>(true);
            foreach (Image image in images)
            {
                if (image.transform == windowMask) continue;
                meadowImage = image;
                break;
            }
        }
    }

    public void ResetView()
    {
        previewStartedAt = -1f;
        clearPanelRequested = false;
        clearRecorded = false;
        if (windowMask != null) windowMask.gameObject.SetActive(false);
        if (meadowImage != null) meadowImage.gameObject.SetActive(false);
        if (outdoorHuu != null) SetAlpha(outdoorHuu, 0f);
    }

    // WordPuzzleManager の On Puzzle Solved に登録する。最後の問題のときだけ動く。
    public void ShowWindowPreview()
    {
        if (puzzleManager == null || tutorialStage == null || tutorialStage.puzzles == null ||
            tutorialStage.puzzles.Count == 0)
        {
            Debug.LogError("MeadowFinaleEffect: Puzzle Manager と Tutorial Stage を設定してください。", this);
            return;
        }

        if (puzzleManager.ActiveStage != tutorialStage ||
            puzzleManager.CurrentPuzzleIndex != tutorialStage.puzzles.Count - 1)
            return;

        BeginPreview();
    }

    private void BeginPreview()
    {
        if (windowMask == null) return;
        FindMeadowImage();
        windowMask.gameObject.SetActive(true);
        if (meadowImage != null)
        {
            meadowImage.gameObject.SetActive(true);
            meadowImage.enabled = true;
            SetAlpha(meadowImage, 1f);
            ShowCanvasGroups(meadowImage);
            if (!meadowImage.gameObject.activeInHierarchy)
                Debug.LogError("MeadowFinaleEffect: 原っぱ Image の親が無効なので表示できません。", meadowImage);
        }
        else
            Debug.LogError("MeadowFinaleEffect: Window Mask の子に原っぱの Image が見つかりません。Meadow Image に Harappa の Image を割り当ててください。", this);
        SetMask(windowPosition, windowSize);
        if (outdoorHuu != null) SetAlpha(outdoorHuu, 0f);
        previewStartedAt = Time.unscaledTime;
    }

    public IEnumerator Play()
    {
        if (windowMask == null || outdoorHuu == null)
        {
            Debug.LogError("MeadowFinaleEffect: Window Mask と Outdoor Huu を設定してください。", this);
            yield break;
        }

        if (previewStartedAt < 0f) BeginPreview();
        outdoorHuu.gameObject.SetActive(true);
        outdoorHuu.enabled = true;
        ShowCanvasGroups(outdoorHuu);
        SetAlpha(outdoorHuu, 0f);
        float remainingPreview = windowPreviewSeconds - (Time.unscaledTime - previewStartedAt);
        if (remainingPreview > 0f)
            yield return new WaitForSecondsRealtime(remainingPreview);
        previewStartedAt = -1f;
        // Stage Sequence の最終イベントで RevealEffect が再び隠した場合も戻す。
        if (meadowImage != null) ShowCanvasGroups(meadowImage);
        ShowCanvasGroups(outdoorHuu);
        float sunStartAlpha = taiyouImage != null ? taiyouImage.color.a : 0f;

        float elapsed = 0f;
        do
        {
            float t = expandSeconds <= 0f ? 1f : Mathf.Clamp01(elapsed / expandSeconds);
            float eased = t * t * (3f - 2f * t);
            SetMask(Vector2.Lerp(windowPosition, Vector2.zero, eased),
                    Vector2.Lerp(windowSize, screenSize, eased));

            // 日光のImageを演出の前半で消し、草原の景色と重ならないようにする。
            if (taiyouImage != null)
                SetAlpha(taiyouImage, sunStartAlpha * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.35f))));

            // 窓が元のヒュウを覆ってから、外に立つヒュウを表示する。
            float heroT = Mathf.Clamp01((t - 0.72f) / 0.28f);
            RectTransform heroRect = outdoorHuu.rectTransform;
            heroRect.anchoredPosition = Vector2.Lerp(huuStartPosition, huuEndPosition, heroT);
            heroRect.sizeDelta = Vector2.Lerp(huuStartSize, huuEndSize, heroT);
            SetAlpha(outdoorHuu, heroT * heroT * (3f - 2f * heroT));

            if (t >= 1f) break;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        } while (true);

        if (taiyouImage != null)
        {
            taiyouImage.enabled = false;
            SetAlpha(taiyouImage, sunStartAlpha);
        }

        if (holdSeconds > 0f) yield return new WaitForSecondsRealtime(holdSeconds);

        if (!clearRecorded)
        {
            if (clearRecorder == null)
                Debug.LogError("MeadowFinaleEffect: Clear Recorder に StageClearRecorder を設定してください。記録しないと次のステージが解放されません。", this);
            else
            {
                clearRecorder.RecordSeekWords();
                clearRecorded = true;
            }
        }

        if (completeUI != null && !clearPanelRequested)
        {
            if (!completeUI.isActiveAndEnabled)
                Debug.LogError("MeadowFinaleEffect: Complete UI の付いた sceneChanger が無効です。パネル本体だけを非表示にしてください。", completeUI);
            else
            {
                clearPanelRequested = true;
                completeUI.ShowSeekWords();
            }
        }
    }

    private void SetMask(Vector2 position, Vector2 size)
    {
        windowMask.anchoredPosition = position;
        windowMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
        windowMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
    }

    private static void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }

    private static void ShowCanvasGroups(Image image)
    {
        // Image の Color が不透明でも、親を含む CanvasGroup が 0 なら描画されない。
        foreach (CanvasGroup group in image.GetComponentsInParent<CanvasGroup>(true))
            group.alpha = 1f;
    }
}
