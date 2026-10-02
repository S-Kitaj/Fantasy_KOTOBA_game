using System.Collections;
using TMPro;
using UnityEngine;

public class StageTitleIntro : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private CanvasGroup titleGroup;
    [SerializeField] private TMP_Text titleLabel;
    [SerializeField] private string stageTitle = "STAGE 1";

    [Header("Timing (seconds)")]
    [SerializeField, Min(0f)] private float fadeInSeconds = 0.5f;
    [SerializeField, Min(0f)] private float holdSeconds = 1.2f;
    [SerializeField, Min(0f)] private float fadeOutSeconds = 0.5f;

    private void Start()
    {
        if (titleGroup == null || titleLabel == null)
        {
            Debug.LogError("StageTitleIntro: Title Group と Title Label を設定してください。", this);
            return;
        }

        titleLabel.text = stageTitle;
        titleGroup.alpha = 0f;
        titleGroup.interactable = false;
        titleGroup.blocksRaycasts = false;
        StartCoroutine(PlayIntro());
    }

    private IEnumerator PlayIntro()
    {
        yield return Fade(0f, 1f, fadeInSeconds);
        if (holdSeconds > 0f)
            yield return new WaitForSecondsRealtime(holdSeconds);
        yield return Fade(1f, 0f, fadeOutSeconds);
    }

    private IEnumerator Fade(float from, float to, float seconds)
    {
        if (seconds <= 0f)
        {
            titleGroup.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            titleGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / seconds));
            yield return null;
        }
        titleGroup.alpha = to;
    }
}
