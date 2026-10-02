using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class WindEffectController : MonoBehaviour
{
    [Serializable]
    private class AdditionalWindAnimation
    {
        public Image targetImage;
        [Tooltip("通常・少しなびく・大きくなびくの順に登録します。")]
        public Sprite[] windFrames = new Sprite[3];
        [Min(0.01f)] public float frameSeconds = 0.25f;
        [Tooltip("森と少しずらして揺らしたい場合に設定します。")]
        [Min(0f)] public float startOffset = 0.1f;
    }

    private class PlayingAnimation
    {
        public readonly Image image;
        public readonly Sprite[] frames;
        public readonly Sprite originalSprite;
        public readonly float interval;
        public readonly float startOffset;
        public float elapsed;
        public int lastFrameIndex;

        public PlayingAnimation(Image image, Sprite[] frames, float interval, float startOffset)
        {
            this.image = image;
            this.frames = (Sprite[])frames.Clone();
            originalSprite = image.sprite;
            this.interval = Mathf.Max(0.01f, interval);
            this.startOffset = Mathf.Max(0f, startOffset);
            image.sprite = this.frames[0];
        }

        public void Tick(float delta)
        {
            if (image == null)
                return;

            elapsed += delta;
            if (elapsed < startOffset)
                return;

            int cycleLength = Mathf.Max(1, frames.Length * 2 - 2);
            int step = Mathf.FloorToInt((elapsed - startOffset) / interval) % cycleLength;
            int frameIndex = step < frames.Length ? step : cycleLength - step;
            if (frameIndex == lastFrameIndex)
                return;

            lastFrameIndex = frameIndex;
            image.sprite = frames[frameIndex];
        }

        public void Restore()
        {
            // 他の演出が新しい画像に変更した場合は、それを上書きしません。
            if (image != null && Array.IndexOf(frames, image.sprite) >= 0)
                image.sprite = originalSprite;
        }
    }

    [Header("Trigger")]
    [SerializeField] private WordPuzzleManager puzzleManager;
    [Tooltip("「そよかぜ」のPuzzle Dataを指定します。空欄の場合はAnswer Textで判定します。")]
    [SerializeField] private WordPuzzleData breezePuzzle;
    [SerializeField] private string triggerAnswerText = "そよかぜ";
    [Tooltip("正解から風が始まるまでの秒数。すぐ始める場合は0にします。")]
    [SerializeField, Min(0f)] private float startDelay = 1.5f;

    [Header("Wind Animation")]
    [Tooltip("森などを表示している、既存のUI Imageを指定します。")]
    [SerializeField] private Image targetImage;
    [Tooltip("通常・少しなびく・大きくなびくの順に登録します。")]
    [SerializeField] private Sprite[] windFrames = new Sprite[3];
    [Tooltip("3枚の場合、0→1→2→1の順で繰り返します。")]
    [SerializeField, Min(0.01f)] private float frameSeconds = 0.25f;

    [Header("Additional Animations")]
    [Tooltip("主人公など、森と一緒に揺らす別のImageを追加します。")]
    [SerializeField] private List<AdditionalWindAnimation> additionalAnimations =
        new List<AdditionalWindAnimation>();

    [Header("Wind Sound")]
    [Tooltip("ループ用の風の効果音です。このオブジェクトのAudio Sourceで再生します。")]
    [SerializeField] private AudioClip windSound;
    [SerializeField, Range(0f, 1f)] private float windVolume = 0.2f;
    [SerializeField, Min(0f)] private float soundFadeInSeconds = 1f;

    private AudioSource windAudioSource;
    private Coroutine pendingStart;
    private WordPuzzleStageData windStage;
    private readonly List<PlayingAnimation> playingAnimations = new List<PlayingAnimation>();
    private bool isRunning;
    private float soundTimer;
    private int windPuzzleIndex = -1;

    private void Awake()
    {
        windAudioSource = GetComponent<AudioSource>();
        windAudioSource.Stop();
        windAudioSource.playOnAwake = false;
        windAudioSource.loop = true;
        windAudioSource.spatialBlend = 0f;
        windAudioSource.volume = 0f;
    }

    // WordPuzzleManager の Events > On Puzzle Solved に登録します。
    public void OnPuzzleSolved()
    {
        if (!isActiveAndEnabled || isRunning || pendingStart != null)
            return;

        if (puzzleManager == null)
        {
            Debug.LogWarning("WindEffectController: Puzzle Managerを設定してください。", this);
            return;
        }

        if (!puzzleManager.IsSolved)
            return;

        WordPuzzleStageData stage = puzzleManager.ActiveStage;
        int index = puzzleManager.CurrentPuzzleIndex;
        if (stage == null || stage.puzzles == null || index < 0 || index >= stage.puzzles.Count)
            return;

        WordPuzzleData data = stage.puzzles[index];
        if (data == null)
            return;

        bool matches = breezePuzzle != null
            ? data == breezePuzzle
            : string.Equals(data.answerText?.Trim(), triggerAnswerText?.Trim(), StringComparison.Ordinal);
        if (!matches)
            return;

        windStage = stage;
        windPuzzleIndex = index;
        if (startDelay <= 0f)
            StartWind();
        else
            pendingStart = StartCoroutine(StartAfterDelay());
    }

    private IEnumerator StartAfterDelay()
    {
        yield return new WaitForSecondsRealtime(startDelay);
        pendingStart = null;
        if (puzzleManager == null || puzzleManager.ActiveStage != windStage ||
            puzzleManager.CurrentPuzzleIndex < 0 || puzzleManager.CurrentPuzzleIndex < windPuzzleIndex)
            yield break;

        StartWind();
    }

    [ContextMenu("Start Wind (Play Mode)")]
    public void StartWind()
    {
        if (!Application.isPlaying || !isActiveAndEnabled || isRunning)
            return;

        if (pendingStart != null)
        {
            StopCoroutine(pendingStart);
            pendingStart = null;
        }

        if (windStage == null && puzzleManager != null)
        {
            windStage = puzzleManager.ActiveStage;
            windPuzzleIndex = puzzleManager.CurrentPuzzleIndex;
        }
        playingAnimations.Clear();
        HashSet<Image> registeredImages = new HashSet<Image>();
        AddAnimation(targetImage, windFrames, frameSeconds, 0f, registeredImages);
        if (additionalAnimations != null)
        {
            foreach (AdditionalWindAnimation animation in additionalAnimations)
            {
                if (animation != null)
                    AddAnimation(animation.targetImage, animation.windFrames,
                        animation.frameSeconds, animation.startOffset, registeredImages);
            }
        }

        if (playingAnimations.Count == 0)
            Debug.LogWarning("WindEffectController: Target Imageと全てのWind Framesを設定してください。", this);
        if (windSound == null)
            Debug.LogWarning("WindEffectController: 風の音を鳴らすにはWind Soundを設定してください。", this);
        if (playingAnimations.Count == 0 && windSound == null)
            return;

        isRunning = true;
        soundTimer = 0f;

        if (windSound != null)
        {
            windAudioSource.clip = windSound;
            windAudioSource.loop = true;
            windAudioSource.volume = soundFadeInSeconds > 0f ? 0f : windVolume;
            windAudioSource.Play();
        }
    }

    private void AddAnimation(Image image, Sprite[] frames, float interval, float offset,
        HashSet<Image> registeredImages)
    {
        if (image == null)
            return;

        if (frames == null || frames.Length == 0)
        {
            Debug.LogWarning($"WindEffectController: {image.name} のWind Framesが空です。", this);
            return;
        }

        foreach (Sprite frame in frames)
        {
            if (frame == null)
            {
                Debug.LogWarning($"WindEffectController: {image.name} のWind Framesを全て設定してください。", this);
                return;
            }
        }

        if (!registeredImages.Add(image))
        {
            Debug.LogWarning($"WindEffectController: {image.name} が重複しています。Imageごとに1回だけ登録してください。", this);
            return;
        }

        playingAnimations.Add(new PlayingAnimation(image, frames, interval, offset));
    }

    private void Update()
    {
        // 次の問題やステージのクリア画面では再生を継続します。
        // 同じシーン内で別ステージへ移ると、前のステージの風を止めます。
        if ((isRunning || pendingStart != null) && puzzleManager != null && windStage != null &&
            (puzzleManager.ActiveStage != windStage || puzzleManager.CurrentPuzzleIndex < 0 ||
             puzzleManager.CurrentPuzzleIndex < windPuzzleIndex))
        {
            StopWindInternal(true);
            return;
        }

        if (!isRunning)
            return;

        float delta = Time.unscaledDeltaTime;
        if (windAudioSource != null && windSound != null)
        {
            soundTimer += delta;
            float fade = soundFadeInSeconds > 0f
                ? Mathf.Clamp01(soundTimer / soundFadeInSeconds)
                : 1f;
            windAudioSource.volume = windVolume * fade;
        }

        foreach (PlayingAnimation animation in playingAnimations)
            animation.Tick(delta);
    }

    [ContextMenu("Stop Wind")]
    public void StopWind()
    {
        StopWindInternal(true);
    }

    private void StopWindInternal(bool restoreSprite)
    {
        if (pendingStart != null)
        {
            StopCoroutine(pendingStart);
            pendingStart = null;
        }

        if (windAudioSource != null)
        {
            windAudioSource.Stop();
            windAudioSource.volume = 0f;
        }

        if (restoreSprite)
        {
            foreach (PlayingAnimation animation in playingAnimations)
                animation.Restore();
        }
        playingAnimations.Clear();

        isRunning = false;
        windStage = null;
        windPuzzleIndex = -1;
    }

    private void OnDisable()
    {
        StopWindInternal(true);
    }
}
