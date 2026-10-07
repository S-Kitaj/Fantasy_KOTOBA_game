using System.Collections;
using UnityEngine;

namespace WordCreation.SeekWords
{
    // 世界の要素がUI Imageの場合に使う、取り消し可能なフェード。
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class SeekWordsRevealEffect : MonoBehaviour
    {
        [Min(0)] public float fadeDuration = 1.5f;
        public bool startHidden = true;
        CanvasGroup group;
        Coroutine fade;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            if (startHidden) group.alpha = 0;
        }

        public void Reveal()
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (group == null) group = GetComponent<CanvasGroup>();
            StopFade();
            if (fadeDuration <= 0) group.alpha = 1;
            else fade = StartCoroutine(FadeIn());
        }

        public void HideImmediately()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            StopFade(); group.alpha = 0;
        }

        IEnumerator FadeIn()
        {
            float start = group.alpha;
            float elapsed = 0;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(start, 1, Mathf.Clamp01(elapsed / fadeDuration));
                yield return null;
            }
            group.alpha = 1; fade = null;
        }

        void StopFade()
        { if (fade != null) { StopCoroutine(fade); fade = null; } }
        void OnDisable() => StopFade();
    }
}
