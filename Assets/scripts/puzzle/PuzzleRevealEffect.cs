using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// WordPuzzleManager は「どの問題で使うか」を決め、表示方法はこのコンポーネントが担当する。
public class PuzzleRevealEffect : MonoBehaviour
{
    public enum RevealType { Fade, LightFlicker, WindowOpen, MeadowFinale }

    [SerializeField] private RevealType revealType = RevealType.Fade;
    [SerializeField, Min(0f)] private float durationSeconds = 0.65f;

    [Header("Light Flicker")]
    [Tooltip("世界の画像より手前に置く、暗い全画面Image。演出後は自動で非表示になります。")]
    [SerializeField] private Image darkOverlay;

    [Header("Window Open")]
    [Tooltip("RectMask2Dを付けた親。窓の外のImageを子に置き、完成時の幅に設定してください。")]
    [SerializeField] private RectTransform windowMask;

    [Header("Meadow Finale")]
    [SerializeField] private MeadowFinaleEffect meadowFinale;

    public IEnumerator Play(List<Image> showImages, List<Image> hideImages)
    {
        switch (revealType)
        {
            case RevealType.LightFlicker:
                if (darkOverlay != null && (showImages == null || !showImages.Contains(darkOverlay)))
                {
                    yield return Flicker(showImages, hideImages);
                    break;
                }
                Debug.LogWarning("PuzzleRevealEffect: LightFlickerには暗いImageを指定し、Show Imagesには入れないでください。通常フェードに切り替えます。", this);
                yield return FadeImages(showImages, hideImages, durationSeconds);
                break;

            case RevealType.WindowOpen:
                if (windowMask != null && windowMask.GetComponent<RectMask2D>() != null && windowMask.rect.width > 0f)
                {
                    yield return OpenWindow(showImages, hideImages);
                    break;
                }
                Debug.LogWarning("PuzzleRevealEffect: WindowOpenには、完成時の幅を持つRectMask2DのRectTransformが必要です。通常フェードに切り替えます。", this);
                yield return FadeImages(showImages, hideImages, durationSeconds);
                break;

            case RevealType.MeadowFinale:
                if (meadowFinale == null)
                {
                    Debug.LogError("PuzzleRevealEffect: Meadow Finaleを設定してください。", this);
                    yield break;
                }
                yield return meadowFinale.Play();
                break;

            default:
                yield return FadeImages(showImages, hideImages, durationSeconds);
                break;
        }
    }

    private IEnumerator Flicker(List<Image> showImages, List<Image> hideImages)
    {
        darkOverlay.gameObject.SetActive(true);
        darkOverlay.enabled = true;
        SetAlpha(darkOverlay, 1f);
        ShowImmediately(showImages);

        // 明るくなる→戻る、を少しずつ異なる長さで繰り返す。
        yield return TweenAlpha(darkOverlay, 0.3f, durationSeconds * 0.13f);
        yield return TweenAlpha(darkOverlay, 0.9f, durationSeconds * 0.09f);
        yield return TweenAlpha(darkOverlay, 0.18f, durationSeconds * 0.19f);
        yield return TweenAlpha(darkOverlay, 0.7f, durationSeconds * 0.11f);
        yield return TweenAlpha(darkOverlay, 0f, durationSeconds * 0.48f);

        HideImmediately(hideImages, showImages);
        SetAlpha(darkOverlay, 0f);
        darkOverlay.enabled = false;
        darkOverlay.gameObject.SetActive(false);
    }

    private IEnumerator OpenWindow(List<Image> showImages, List<Image> hideImages)
    {
        // 親マスクの幅だけを広げる。子の窓景色は完成時の幅に固定しておく。
        float finalWidth = windowMask.rect.width;
        windowMask.gameObject.SetActive(true);
        windowMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 0f);
        ShowImmediately(showImages);

        float elapsed = 0f;
        while (elapsed < durationSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = durationSeconds > 0f ? Mathf.Clamp01(elapsed / durationSeconds) : 1f;
            t = t * t * (3f - 2f * t);
            windowMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, finalWidth * t);
            yield return null;
        }

        windowMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, finalWidth);
        HideImmediately(hideImages, showImages);
    }

    private static IEnumerator TweenAlpha(Image image, float target, float seconds)
    {
        float start = image.color.a;
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            SetAlpha(image, Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / seconds)));
            yield return null;
        }
        SetAlpha(image, target);
    }

    public static IEnumerator FadeImages(List<Image> showImages, List<Image> hideImages, float seconds)
    {
        Dictionary<Image, float> showStart = new Dictionary<Image, float>();
        Dictionary<Image, float> showTarget = new Dictionary<Image, float>();
        Dictionary<Image, float> hideStart = new Dictionary<Image, float>();

        if (showImages != null)
        {
            foreach (Image image in showImages)
            {
                if (image == null || showTarget.ContainsKey(image))
                    continue;

                float targetAlpha = image.color.a > 0f ? image.color.a : 1f;
                showStart[image] = image.gameObject.activeInHierarchy && image.enabled ? image.color.a : 0f;
                showTarget[image] = targetAlpha;
                image.gameObject.SetActive(true);
                image.enabled = true;
                SetAlpha(image, showStart[image]);

                if (!image.gameObject.activeInHierarchy)
                    Debug.LogWarning($"PuzzleRevealEffect: {image.name} の親が無効なので表示できません。", image);
            }
        }

        if (hideImages != null)
        {
            foreach (Image image in hideImages)
            {
                if (image != null && image.enabled && !showTarget.ContainsKey(image))
                    hideStart[image] = image.color.a;
            }
        }

        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);
            foreach (KeyValuePair<Image, float> entry in showTarget)
                SetAlpha(entry.Key, Mathf.Lerp(showStart[entry.Key], entry.Value, t));
            foreach (KeyValuePair<Image, float> entry in hideStart)
                SetAlpha(entry.Key, Mathf.Lerp(entry.Value, 0f, t));
            yield return null;
        }

        foreach (KeyValuePair<Image, float> entry in showTarget)
            SetAlpha(entry.Key, entry.Value);
        HideImmediately(hideImages, showImages);
    }

    private static void ShowImmediately(List<Image> images)
    {
        if (images == null) return;
        foreach (Image image in images)
        {
            if (image == null) continue;
            float alpha = image.color.a > 0f ? image.color.a : 1f;
            image.gameObject.SetActive(true);
            image.enabled = true;
            SetAlpha(image, alpha);
        }
    }

    private static void HideImmediately(List<Image> images, List<Image> keepImages)
    {
        if (images == null) return;
        foreach (Image image in images)
        {
            if (image == null || (keepImages != null && keepImages.Contains(image))) continue;
            SetAlpha(image, 0f);
            image.enabled = false;
            image.gameObject.SetActive(false);
        }
    }

    private static void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }
}
