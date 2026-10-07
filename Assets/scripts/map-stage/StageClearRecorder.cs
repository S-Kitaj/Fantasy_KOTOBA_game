using UnityEngine;

// ステージのシーンに置き、WordPuzzleManager の On Sequence Completed に Record を登録する。
// 常に有効なオブジェクトに付ける。表示するPanel自体には付けない。
public class StageClearRecorder : MonoBehaviour
{
    [SerializeField] private WordPuzzleManager puzzleManager;
    [Tooltip("このステージの最後の Stage Data です。これを解き終えた時だけ記録します。")]
    [SerializeField] private WordPuzzleStageData finalStage;
    [Tooltip("マップ上のノード番号です。MapNode の Node Id と同じ数字にします。")]
    [SerializeField, Min(0)] private int nodeId;

    // WordPuzzleManager の On Sequence Completed に登録する。
    public void Record()
    {
        if (puzzleManager == null || finalStage == null)
        {
            Debug.LogError("StageClearRecorder: Puzzle Manager と Final Stage を設定してください。", this);
            return;
        }

        if (puzzleManager.ActiveStage != finalStage)
            return;

        GameProgress.MarkCleared(nodeId);
    }
}
