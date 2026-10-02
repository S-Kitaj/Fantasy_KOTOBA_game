using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 480x270 の Canvas 上で、窓の中の草原を画面いっぱいに広げる演出。
public class MeadowFinaleEffect : MonoBehaviour
{
    [SerializeField] private RectTransform windowMask;
    [SerializeField] private Image outdoorHuu;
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

    private void Awake() => ResetView();

    public void ResetView()
    {
        previewStartedAt = -1f;
        if (windowMask != null) windowMask.gameObject.SetActive(false);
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
        windowMask.gameObject.SetActive(true);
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
        SetAlpha(outdoorHuu, 0f);
        float remainingPreview = windowPreviewSeconds - (Time.unscaledTime - previewStartedAt);
        if (remainingPreview > 0f)
            yield return new WaitForSecondsRealtime(remainingPreview);
        previewStartedAt = -1f;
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
}