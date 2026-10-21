using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class MapNode : MonoBehaviour, IPointerClickHandler
{
    public MapNode up;
    public MapNode down;
    public MapNode left;
    public MapNode right;

    public int nodeId;                 // 家は0、ステージ1は1…のように設定
    public string stageSceneName;     // Inspectorで開きたいシーン名を設定
    [Tooltip("ステージ選択パネルに表示する名前。空ならシーン名を表示します。")]
    public string stageDisplayName;

    [Tooltip("ここに登録したノードを全てクリアすると解放されます。空なら最初から解放されています。")]
    public MapNode[] requiredNodes;

    // このノードをクリア済みかどうか。セーブデータを見る。
    public bool IsCleared
    {
        get { return GameProgress.IsCleared(nodeId); }
    }

    // 解放済みかどうか。Required Nodes が全てクリア済みなら解放される。
    public bool IsUnlocked
    {
        get
        {
            if (requiredNodes == null)
                return true;

            foreach (MapNode node in requiredNodes)
            {
                if (node != null && !GameProgress.IsCleared(node.nodeId))
                    return false;
            }

            return true;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        GetComponentInParent<MapMover>()?.ClickNode(this);
    }

    public void OpenStage()
    {
        if (string.IsNullOrWhiteSpace(stageSceneName)) return;

        // 未解放のノードは開かない。
        if (!IsUnlocked) return;

        MapStageState.LastNodeId = nodeId;
        MapStageState.SelectedStageId = nodeId;
        GameProgress.LastNodeId = nodeId;
        SceneManager.LoadScene(stageSceneName);
    }
}

public static class MapStageState
{
    public static int LastNodeId = -1;
    public static int SelectedStageId = -1;
}
