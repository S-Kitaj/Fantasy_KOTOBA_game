using UnityEngine;

// ステージのシーンに置き、パズル全体の完了イベントから呼ぶ。
// 常に有効なオブジェクトに付ける。表示するPanel自体には付けない。
public class StageClearRecorder : MonoBehaviour
{
    [SerializeField] private WordPuzzleManager puzzleManager;
    [Tooltip("WordPuzzleManager を使うステージでは、最後の Stage Data を設定してください。")]
    [SerializeField] private WordPuzzleStageData finalStage;
    [Tooltip("マップ上のノード番号です。MapNode の Node Id と同じ数字にします。")]
    [SerializeField, Min(0)] private int nodeId;

    // WordPuzzleManager の On Sequence Completed から呼ぶ。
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

    // SeekWordsStageSequence の On Stage Completed から呼ぶ。
    // 最後の盤面を終えた時にのみ発火するイベントなので、この場でクリアを記録する。
    public void RecordSeekWords()
    {
        GameProgress.MarkCleared(nodeId);
    }
}
