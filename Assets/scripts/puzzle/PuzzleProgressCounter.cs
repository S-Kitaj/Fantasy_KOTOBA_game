using TMPro;
using UnityEngine;

/// <summary>同じシーン内で複数の WordPuzzleStageData をまたいで問題数を数える。</summary>
public class PuzzleProgressCounter : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WordPuzzleManager puzzleManager;
    [SerializeField] private TMP_Text progressText;

    [Header("This Scene's Puzzle Count")]
    [Tooltip("このシーン全体でプレイする問題の総数です。複数の Stage Data を合計した数を入力します。")]
    [SerializeField, Min(1)] private int totalPuzzles = 12;

    private int startedPuzzles;
    private WordPuzzleStageData observedStage;
    private int observedPuzzleIndex = -1;

    private void Awake()
    {
        if (progressText != null)
            progressText.text = string.Empty;
    }

    private void Update()
    {
        if (puzzleManager == null)
            return;

        WordPuzzleStageData stage = puzzleManager.ActiveStage;
        int index = puzzleManager.CurrentPuzzleIndex;

        // パズルが閉じられた後に同じ Stage Data を開き直しても検知できるようにする。
        if (stage == null || index < 0)
        {
            observedStage = null;
            observedPuzzleIndex = -1;
            return;
        }

        // ResetPuzzle は同じ問題を再表示するだけなので、数を増やさない。
        if (stage == observedStage && index == observedPuzzleIndex)
            return;

        observedStage = stage;
        observedPuzzleIndex = index;
        startedPuzzles++;

        if (progressText != null)
            progressText.text = $"{startedPuzzles}/{totalPuzzles}";
    }

    // 同じシーンで最初からやり直すボタンを作った場合に呼ぶ。
    public void ResetProgress()
    {
        startedPuzzles = 0;
        observedStage = null;
        observedPuzzleIndex = -1;

        if (progressText != null)
            progressText.text = string.Empty;
    }
}
