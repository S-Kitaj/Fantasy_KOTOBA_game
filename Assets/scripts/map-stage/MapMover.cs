using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class MapMover : MonoBehaviour
{
    [SerializeField] private RectTransform character;
    [SerializeField] private MapNode startNode;
    [SerializeField] private float moveTime = 0.3f;

    private MapNode current;
    private bool moving;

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
        if (moving || current == null || Keyboard.current == null) return;

        var key = Keyboard.current;

        if (key.enterKey.wasPressedThisFrame)
        {
            current.OpenStage();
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
        if (moving || current == null || target == null) return;

        if (target == current)
        {
            current.OpenStage();
            return;
        }

        bool adjacent = target == current.up || target == current.down
                     || target == current.left || target == current.right;

        // 未解放のノードへは進まない。
        if (adjacent && target.IsUnlocked)
            StartCoroutine(Move(target, true));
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
            current.OpenStage();
    }
}
