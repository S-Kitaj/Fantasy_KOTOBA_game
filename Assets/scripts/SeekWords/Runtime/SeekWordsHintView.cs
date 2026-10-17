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
        [Tooltip("ヒントが増えるたびに表示領域を右へ広げます。電球が別オブジェクトなら、その右隣へ自動配置します。")]
        public bool resizeToFit = true;
        readonly List<Sprite> illustrations = new List<Sprite>();
        readonly List<GameObject> images = new List<GameObject>();
        readonly List<Graphic> buttonGraphics = new List<Graphic>();
        readonly List<bool> buttonGraphicStates = new List<bool>();
        readonly List<Color> buttonGraphicColors = new List<Color>();
        Button hintButton;
        bool buttonWasEnabled;
        bool buttonReplaced;
        GameObject finalHintObject;
        int revealedCount;
        public bool HasNextHint => revealedCount < illustrations.Count;
        public int RevealedCount => revealedCount;

        public void LoadHints(Sprite[] sprites, Button button = null)
        {
            StopAllCoroutines();
            RestoreButton();
            hintButton = button;
            foreach (GameObject item in images)
                if (item != null) { item.SetActive(false); Destroy(item); }
            images.Clear(); illustrations.Clear(); revealedCount = 0;
            if (sprites != null)
                foreach (Sprite sprite in sprites) if (sprite != null) illustrations.Add(sprite);
            GridLayoutGroup grid = GetComponent<GridLayoutGroup>();
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            grid.constraintCount = 1;
            RectTransform viewRect = (RectTransform)transform;
            viewRect.pivot = new Vector2(0, viewRect.pivot.y);
            if (hintButton != null && hintButton.transform.parent == transform)
                hintButton.transform.SetAsFirstSibling();
            Resize(grid);
            AlignToButton(grid);
        }

        public bool RevealNext()
        {
            if (!HasNextHint || !isActiveAndEnabled) return false;
            Sprite sprite = illustrations[revealedCount];
            bool last = revealedCount == illustrations.Count - 1;
            revealedCount++;
            if (last && hintButton != null)
            {
                ShowFinalHint(sprite);
                return true;
            }
            var item = new GameObject("Hint_" + (revealedCount - 1), typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(CanvasGroup));
            item.transform.SetParent(transform, false);
            // 電球の直後へ挿入し、既に表示したヒントを右へ送る。
            int firstHintIndex = hintButton != null && hintButton.transform.parent == transform ? 1 : 0;
            item.transform.SetSiblingIndex(firstHintIndex);
            var image = item.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            var group = item.GetComponent<CanvasGroup>();
            group.interactable = false; group.blocksRaycasts = false;
            images.Add(item);
            GridLayoutGroup grid = GetComponent<GridLayoutGroup>();
            Resize(grid);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
            AlignToButton(grid);
            if (fadeDuration <= 0) group.alpha = 1;
            else { group.alpha = 0; StartCoroutine(FadeIn(group)); }
            return true;
        }

        void Resize(GridLayoutGroup grid)
        {
            if (!resizeToFit) return;
            int count = images.Count;
            if (hintButton != null && hintButton.transform.parent == transform) count++;
            float width = grid.padding.horizontal + count * grid.cellSize.x
                + Mathf.Max(0, count - 1) * grid.spacing.x;
            ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        void LateUpdate()
        {
            // 異なるアンカーを使うUIでも、画面サイズが変われば電球に追従する。
            if (hintButton != null) AlignToButton(GetComponent<GridLayoutGroup>());
        }

        void AlignToButton(GridLayoutGroup grid)
        {
            if (hintButton == null || hintButton.transform.parent == transform) return;
            RectTransform buttonRect = hintButton.transform as RectTransform;
            RectTransform viewRect = (RectTransform)transform;
            if (buttonRect == null) return;
            var buttonCorners = new Vector3[4];
            var viewCorners = new Vector3[4];
            buttonRect.GetWorldCorners(buttonCorners);
            viewRect.GetWorldCorners(viewCorners);
            Vector3 buttonRight = (buttonCorners[2] + buttonCorners[3]) * 0.5f;
            Vector3 viewLeft = (viewCorners[0] + viewCorners[1]) * 0.5f;
            Vector3 gap = viewRect.TransformVector(new Vector3(grid.spacing.x, 0, 0));
            Vector3 offset = buttonRight + gap - viewLeft;
            if (offset.sqrMagnitude > 0.0001f) viewRect.position += offset;
        }

        void ShowFinalHint(Sprite sprite)
        {
            buttonWasEnabled = hintButton.enabled;
            buttonReplaced = true;
            foreach (Graphic graphic in hintButton.GetComponentsInChildren<Graphic>(true))
            {
                if (transform.IsChildOf(hintButton.transform) &&
                    (graphic.transform == transform || graphic.transform.IsChildOf(transform))) continue;
                buttonGraphics.Add(graphic);
                buttonGraphicStates.Add(graphic.enabled);
                buttonGraphicColors.Add(graphic.color);
            }
            hintButton.enabled = false;

            // ボタンのRectTransformを残すので、レイアウト上も元の位置を使える。
            finalHintObject = new GameObject("FinalHint", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(CanvasGroup));
            RectTransform rect = (RectTransform)finalHintObject.transform;
            rect.SetParent(hintButton.transform, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            Image image = finalHintObject.GetComponent<Image>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            CanvasGroup group = finalHintObject.GetComponent<CanvasGroup>();
            group.interactable = false; group.blocksRaycasts = false;
            if (fadeDuration <= 0)
            {
                foreach (Graphic graphic in buttonGraphics) if (graphic != null) graphic.enabled = false;
                group.alpha = 1;
            }
            else { group.alpha = 0; StartCoroutine(CrossfadeFinalHint(group)); }
        }

        IEnumerator CrossfadeFinalHint(CanvasGroup group)
        {
            float elapsed = 0;
            while (elapsed < fadeDuration && group != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.Clamp01(elapsed / fadeDuration);
                group.alpha = alpha;
                for (int i = 0; i < buttonGraphics.Count; i++)
                    if (buttonGraphics[i] != null)
                    {
                        Color color = buttonGraphicColors[i];
                        color.a *= 1 - alpha;
                        buttonGraphics[i].color = color;
                    }
                yield return null;
            }
            if (group != null) group.alpha = 1;
            foreach (Graphic graphic in buttonGraphics) if (graphic != null) graphic.enabled = false;
        }

        void RestoreButton()
        {
            if (!buttonReplaced) return;
            if (finalHintObject != null)
            { finalHintObject.SetActive(false); Destroy(finalHintObject); finalHintObject = null; }
            for (int i = 0; i < buttonGraphics.Count; i++)
                if (buttonGraphics[i] != null)
                {
                    buttonGraphics[i].color = buttonGraphicColors[i];
                    buttonGraphics[i].enabled = buttonGraphicStates[i];
                }
            buttonGraphics.Clear(); buttonGraphicStates.Clear(); buttonGraphicColors.Clear();
            if (hintButton != null) hintButton.enabled = buttonWasEnabled;
            buttonReplaced = false;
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
            if (finalHintObject != null) finalHintObject.GetComponent<CanvasGroup>().alpha = 1;
            if (buttonReplaced)
                foreach (Graphic graphic in buttonGraphics)
                    if (graphic != null) graphic.enabled = false;
        }
    }
}
