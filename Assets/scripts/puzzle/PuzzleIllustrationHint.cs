using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PuzzleIllustrationHint : MonoBehaviour
{
    [Serializable]
    private class HintEntry
    {
        public WordPuzzleStageData stage;
        public WordPuzzleData puzzle;
        public Sprite illustration;
    }

    [Header("References")]
    [SerializeField] private WordPuzzleManager manager;
    [SerializeField] private Button bulbButton;
    [SerializeField] private Image bulbImage;
    [SerializeField] private Sprite intactBulb;
    [SerializeField] private Sprite brokenBulb;
    [SerializeField] private CanvasGroup hintGroup;
    [SerializeField] private Image hintImage;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip breakSound;

    [Header("Hints (Stage + Puzzle)")]
    [SerializeField] private List<HintEntry> hints = new List<HintEntry>();
    [SerializeField, Min(0f)] private float revealSeconds = 0.25f;

    private WordPuzzleStageData shownStage;
    private int shownIndex = -1;
    private WordPuzzleData shownPuzzle;
    private Coroutine revealRoutine;
    private bool opened;
    private bool wasSolved;
    private Color bulbOriginalColor;

    private void Awake()
    {
        if (bulbButton != null) bulbButton.onClick.AddListener(OpenHint);
        if (bulbImage != null) bulbOriginalColor = bulbImage.color;
        // Button の Color Tint が Image のアルファ値を書き換えないようにする。
        if (bulbButton != null && bulbButton.targetGraphic == bulbImage)
            bulbButton.transition = Selectable.Transition.None;
        if (hintImage != null) hintImage.raycastTarget = false;
        ResetVisuals(null);
    }

    private void OnDestroy()
    {
        if (bulbButton != null) bulbButton.onClick.RemoveListener(OpenHint);
    }

    private void Update()
    {
        if (manager == null) return;
        WordPuzzleStageData stage = manager.ActiveStage;
        int index = manager.CurrentPuzzleIndex;
        WordPuzzleData puzzle = stage != null && stage.puzzles != null && index >= 0 && index < stage.puzzles.Count
            ? stage.puzzles[index] : null;

        bool solved = manager.IsSolved;
        if (stage != shownStage || index != shownIndex || puzzle != shownPuzzle || (wasSolved && !solved))
        {
            shownStage = stage;
            shownIndex = index;
            shownPuzzle = puzzle;
            Sprite illustration = FindHint();
            ResetVisuals(illustration);
            if (puzzle != null && illustration == null)
                Debug.LogWarning($"PuzzleIllustrationHint: {stage.name} / {puzzle.name} のヒント画像が見つかりません。Hints の Stage、Puzzle、Illustration を確認してください。", this);
        }
        wasSolved = solved;

        // 対応画像が未登録でも押せるようにし、クリック時に理由をログへ出す。
        if (bulbButton != null)
            bulbButton.interactable = puzzle != null && !solved && !opened;
    }

    private Sprite FindHint()
    {
        foreach (HintEntry entry in hints)
            if (entry != null && entry.stage == shownStage && entry.puzzle == shownPuzzle && entry.illustration != null)
                return entry.illustration;
        foreach (HintEntry entry in hints)
            if (entry != null && entry.stage == null && entry.puzzle == shownPuzzle && entry.illustration != null)
                return entry.illustration;
        return null;
    }

    private void ResetVisuals(Sprite illustration)
    {
        if (revealRoutine != null) { StopCoroutine(revealRoutine); revealRoutine = null; }
        opened = false;
        if (bulbImage != null)
        {
            bulbImage.sprite = intactBulb;
            bulbImage.color = bulbOriginalColor;
        }
        if (hintImage != null) { hintImage.sprite = illustration; hintImage.enabled = illustration != null; }
        if (hintGroup != null) { hintGroup.alpha = 0f; hintGroup.blocksRaycasts = false; hintGroup.interactable = false; }
    }

    public void OpenHint()
    {
        if (opened || manager == null || manager.IsSolved || shownPuzzle == null) return;
        if (FindHint() == null)
        {
            Debug.LogWarning($"PuzzleIllustrationHint: {shownStage.name} / {shownPuzzle.name} のヒント画像がありません。", this);
            return;
        }
        if (hintGroup == null || hintImage == null)
        {
            Debug.LogError("PuzzleIllustrationHint: Hint Group と Hint Image を設定してください。", this);
            return;
        }
        if (bulbImage != null && bulbImage.transform.IsChildOf(hintGroup.transform))
        {
            Debug.LogError("PuzzleIllustrationHint: Hint Group に電球が含まれています。ヒント画像は電球ボタンの兄弟オブジェクトにしてください。", this);
            return;
        }
        opened = true;
        if (bulbImage != null && brokenBulb != null) bulbImage.sprite = brokenBulb;
        if (audioSource != null && breakSound != null) audioSource.PlayOneShot(breakSound);
        revealRoutine = StartCoroutine(CrossFade());
    }

    private IEnumerator CrossFade()
    {
        float elapsed = 0f;
        while (elapsed < revealSeconds && revealSeconds > 0f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / revealSeconds);
            hintGroup.alpha = t;
            if (bulbImage != null)
            {
                Color color = bulbOriginalColor;
                color.a *= 1f - t;
                bulbImage.color = color;
            }
            yield return null;
        }
        hintGroup.alpha = 1f;
        if (bulbImage != null)
        {
            Color color = bulbOriginalColor;
            color.a = 0f;
            bulbImage.color = color;
        }
        revealRoutine = null;
    }
}
