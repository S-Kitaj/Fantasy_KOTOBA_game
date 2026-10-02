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

    public void OnPointerClick(PointerEventData eventData)
    {
        GetComponentInParent<MapMover>()?.ClickNode(this);
    }

    public void OpenStage()
    {
        if (string.IsNullOrWhiteSpace(stageSceneName)) return;

        MapStageState.LastNodeId = nodeId;
        MapStageState.SelectedStageId = nodeId;
        SceneManager.LoadScene(stageSceneName);
    }
}

public static class MapStageState
{
    public static int LastNodeId = -1;
    public static int SelectedStageId = -1;
}