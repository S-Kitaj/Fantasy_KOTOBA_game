using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MapMover : MonoBehaviour
{
    [SerializeField] private RectTransform character;
    [SerializeField] private MapNode startNode;
    [SerializeField] private float moveTime = 0.3f;
    [Tooltip("マスへ移動した時に、すぐステージ選択パネルを出すかどうかです。オフなら、今いるマスをもう一度クリックするか Enter で出します。")]
    [SerializeField] private bool openStageOnArrival;

    [Header("ステージ選択パネル")]
    [SerializeField] private GameObject stageInfoPanel;
    [SerializeField] private TMP_Text stageNameText;
    [SerializeField] private Button playButton;
    [SerializeField] private Button closeButton;

    private MapNode current;
    private MapNode selectedStage;
    private bool moving;

    private void Awake()
    {
        if (stageInfoPanel != null)
            stageInfoPanel.SetActive(false);

        if (playButton != null)
            playButton.onClick.AddListener(PlaySelectedStage);

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseStageInfo);
    }

    private void OnDestroy()
    {
        if (playButton != null)
            playButton.onClick.RemoveListener(PlaySelectedStage);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(CloseStageInfo);
    }

    private void Start()
    {
        current = startNode;

        foreach (MapNode node in GetComponentsInChildren<MapNode>(true))
        {
            // セーブデータに残っている場所から再開する。
            if (node.nodeId == GameProgress.LastNodeId)
            {
                current = node;
                break;
            }
        }

        if (current != null)
            character.position = current.transform.position;
    }

    private void Update()
    {
        if (IsStageInfoOpen)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseStageInfo();
            else if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                PlaySelectedStage();

            return;
        }

        if (moving || current == null || Keyboard.current == null) return;

        var key = Keyboard.current;

        if (key.enterKey.wasPressedThisFrame)
        {
            ShowStageInfo(current);
            return;
        }

        MapNode next = null;
        if (key.upArrowKey.wasPressedThisFrame || key.wKey.wasPressedThisFrame)
            next = current.up;
        else if (key.downArrowKey.wasPressedThisFrame || key.sKey.wasPressedThisFrame)
            next = current.down;
        else if (key.leftArrowKey.wasPressedThisFrame || key.aKey.wasPressedThisFrame)
            next = current.left;
        else if (key.rightArrowKey.wasPressedThisFrame || key.dKey.wasPressedThisFrame)
            next = current.right;

        // 未解放のノードへは進まない。
        if (next != null && next.IsUnlocked)
            StartCoroutine(Move(next, false));
    }

    public void ClickNode(MapNode target)
    {
        if (moving || current == null || target == null || IsStageInfoOpen) return;

        if (target == current)
        {
            ShowStageInfo(current);
            return;
        }

        // 未解放のノードへは進まない。
        if (!target.IsUnlocked) return;

        // 離れたマスでも、解放済みのマスをたどって自動で歩いていく。
        List<MapNode> path = FindPath(current, target);
        if (path != null)
            StartCoroutine(MoveAlong(path, openStageOnArrival));
    }

    // path の順に1マスずつ歩く。途中で止まらないよう、歩き終わるまで moving のままにする。
    private IEnumerator MoveAlong(List<MapNode> path, bool openOnArrival)
    {
        moving = true;

        foreach (MapNode next in path)
        {
            Vector3 from = character.position;
            Vector3 to = next.transform.position;
            float time = 0f;

            while (time < moveTime)
            {
                time += Time.deltaTime;
                character.position = Vector3.Lerp(
                    from, to, Mathf.Clamp01(time / moveTime));
                yield return null;
            }

            character.position = to;
            current = next;
        }

        moving = false;

        if (openOnArrival)
            ShowStageInfo(current);
    }

    // 上下左右のつながりを、解放済みのマスだけ通って from から to まで探す。
    // 見つかれば from を含まず to を含む道順を、見つからなければ null を返す。
    private List<MapNode> FindPath(MapNode from, MapNode to)
    {
        var previous = new Dictionary<MapNode, MapNode>();
        var queue = new Queue<MapNode>();
        previous[from] = null;
        queue.Enqueue(from);

        while (queue.Count > 0)
        {
            MapNode node = queue.Dequeue();
            if (node == to) break;

            foreach (MapNode next in new[] { node.up, node.down, node.left, node.right })
            {
                if (next == null || !next.IsUnlocked || previous.ContainsKey(next))
                    continue;

                previous[next] = node;
                queue.Enqueue(next);
            }
        }

        if (!previous.ContainsKey(to))
            return null;

        var path = new List<MapNode>();
        for (MapNode node = to; node != from; node = previous[node])
            path.Add(node);

        path.Reverse();
        return path;
    }

    private IEnumerator Move(MapNode next, bool openOnArrival)
    {
        moving = true;
        Vector3 from = character.position;
        Vector3 to = next.transform.position;
        float time = 0f;

        while (time < moveTime)
        {
            time += Time.deltaTime;
            character.position = Vector3.Lerp(
                from, to, Mathf.Clamp01(time / moveTime));
            yield return null;
        }

        character.position = to;
        current = next;
        moving = false;

        if (openOnArrival)
            ShowStageInfo(current);
    }

    private bool IsStageInfoOpen => stageInfoPanel != null && stageInfoPanel.activeSelf;

    private void ShowStageInfo(MapNode node)
    {
        if (node == null || !node.IsUnlocked || string.IsNullOrWhiteSpace(node.stageSceneName))
            return;

        if (stageInfoPanel == null || stageNameText == null || playButton == null)
        {
            Debug.LogError("MapMover: Stage Info Panel、Stage Name Text、Play Button を設定してください。", this);
            return;
        }

        selectedStage = node;
        stageNameText.text = string.IsNullOrWhiteSpace(node.stageDisplayName)
            ? node.stageSceneName
            : node.stageDisplayName;
        stageInfoPanel.SetActive(true);
    }

    private void PlaySelectedStage()
    {
        if (selectedStage == null)
            return;

        MapNode node = selectedStage;
        selectedStage = null;
        node.OpenStage();
    }

    public void CloseStageInfo()
    {
        selectedStage = null;

        if (stageInfoPanel != null)
            stageInfoPanel.SetActive(false);
    }
}
