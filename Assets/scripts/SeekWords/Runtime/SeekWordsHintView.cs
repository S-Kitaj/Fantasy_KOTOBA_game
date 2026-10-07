using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WordCreation.SeekWords
{
    // 1クリックにつき1枚、イラストを増やす。生成したImageはクリックを遮らない。
    [RequireComponent(typeof(GridLayoutGroup))]
    public sealed class SeekWordsHintView : MonoBehaviour
    {
        [Min(0)] public float fadeDuration = 0.35f;
        readonly List<Sprite> illustrations = new List<Sprite>();
        readonly List<GameObject> images = new List<GameObject>();
        int revealedCount;
        public bool HasNextHint => revealedCount < illustrations.Count;
        public int RevealedCount => revealedCount;

        public void LoadHints(Sprite[] sprites)
        {
            StopAllCoroutines();
            foreach (GameObject item in images)
                if (item != null) { item.SetActive(false); Destroy(item); }
            images.Clear(); illustrations.Clear(); revealedCount = 0;
            if (sprites != null)
                foreach (Sprite sprite in sprites) if (sprite != null) illustrations.Add(sprite);
        }

        public bool RevealNext()
        {
            if (!HasNextHint || !isActiveAndEnabled) return false;
            var item = new GameObject("Hint_" + revealedCount, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(CanvasGroup));
            item.transform.SetParent(transform, false);
            var image = item.GetComponent<Image>();
            image.sprite = illustrations[revealedCount++];
            image.preserveAspect = true;
            image.raycastTarget = false;
            var group = item.GetComponent<CanvasGroup>();
            group.interactable = false; group.blocksRaycasts = false;
            images.Add(item);
            if (fadeDuration <= 0) group.alpha = 1;
            else { group.alpha = 0; StartCoroutine(FadeIn(group)); }
            return true;
        }

        IEnumerator FadeIn(CanvasGroup group)
        {
            float elapsed = 0;
            while (elapsed < fadeDuration && group != null)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(elapsed / fadeDuration);
                yield return null;
            }
            if (group != null) group.alpha = 1;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            // メニューなどから戻った時に、フェード途中の薄さを残さない。
            foreach (GameObject item in images)
                if (item != null) item.GetComponent<CanvasGroup>().alpha = 1;
        }
    }
}
