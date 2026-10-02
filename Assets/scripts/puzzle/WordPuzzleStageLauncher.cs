using UnityEngine;
using UnityEngine.SceneManagement;

public static class WordPuzzleStageSelection
{
    public static WordPuzzleStageData SelectedStage { get; private set; }

    public static void Select(WordPuzzleStageData stageData)
    {
        SelectedStage = stageData;
    }

    public static void Clear()
    {
        SelectedStage = null;
    }
}

public class WordPuzzleStageLauncher : MonoBehaviour
{
    [SerializeField] private WordPuzzleStageData stageData;
    [SerializeField] private string puzzleSceneName = "PuzzleScene";

    public void OpenStage()
    {
        if (stageData == null)
        {
            Debug.LogError("WordPuzzleStageLauncher: Stage Dataが設定されていません。", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(puzzleSceneName))
        {
            Debug.LogError("WordPuzzleStageLauncher: Puzzle Scene Nameが空です。", this);
            return;
        }

        WordPuzzleStageSelection.Select(stageData);
        SceneManager.LoadScene(puzzleSceneName);
    }
}
