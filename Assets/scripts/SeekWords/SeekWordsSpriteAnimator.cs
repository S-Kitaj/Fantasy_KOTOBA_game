using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WordCreation.SeekWords
{
    // 同じUI ImageのSpriteだけを切り替える。フェードや画像の位置・サイズは変更しない。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class SeekWordsSpriteAnimator : MonoBehaviour
    {
        public Image targetImage;
        [Tooltip("表示順にSpriteを登録します。")]
        public Sprite[] frames = new Sprite[0];
        [Tooltip("1枚の表示時間（秒）。")]
        [Min(0.01f)] public float frameInterval = 0.25f;
        public bool loop = true;

        Sprite originalSprite;
        bool originalCaptured;
        Coroutine animationRoutine;

        void Awake() => CacheTarget();

        void CacheTarget()
        {
            if (targetImage == null) targetImage = GetComponent<Image>();
            if (targetImage != null && !originalCaptured)
            { originalSprite = targetImage.sprite; originalCaptured = true; }
        }

        public void PlayAnimation()
        {
            CacheTarget();
            StopAnimation();
            if (!isActiveAndEnabled || targetImage == null || frames == null || frames.Length == 0) return;
            animationRoutine = StartCoroutine(Animate());
        }

        public void StopAnimation()
        {
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = null;
            if (targetImage != null && originalCaptured) targetImage.sprite = originalSprite;
        }

        IEnumerator Animate()
        {
            int index = 0;
            while (targetImage != null && frames != null && frames.Length > 0)
            {
                index %= frames.Length;
                if (frames[index] != null) targetImage.sprite = frames[index];
                yield return new WaitForSecondsRealtime(Mathf.Max(0.01f, frameInterval));
                index++;
                if (index >= frames.Length)
                {
                    if (!loop) break;
                    index = 0;
                }
            }
            animationRoutine = null;
        }

        void OnDisable() => StopAnimation();
    }
}
