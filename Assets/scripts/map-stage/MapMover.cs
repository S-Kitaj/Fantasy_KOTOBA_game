using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MapMover : MonoBehaviour
{
    [SerializeField] private RectTransform character;
    [SerializeField] private MapNode startNode;
    [SerializeField] private float moveTime = 0.3f;

    [Header("ステージ選択パネル")]
    [SerializeField] private GameObject stageInfoPanel;
    [SerializeField] private TMP_Text stageNameText;
    [SerializeField] private Button playButton;
    [SerializeField] private Button closeButton;

    [Header("プレイ時の効果音")]
    [SerializeField] private AudioSource playAudioSource;
    [SerializeField] private AudioClip playSound;
    [Range(0f, 1f)] [SerializeField] private float playSoundVolume = 1f;

    private MapNode current;
    private MapNode selectedStage;
    private bool moving;
    private bool openingStage;
    private bool inputLocked;

    public bool IsInputLocked => inputLocked;

    // マップ解放演出の間は、クリック・キーボード・プレイボタンを止める。
    public void SetInputLocked(bool value)
    {
        inputLocked = value;
        if (value) CloseStageInfo();
    }

    private void Awake()
    {
        // キャラクターの絵をクリックしても、足元のノードに入力が届くようにする。
        if (character != null)
        {
            foreach (Graphic graphic in character.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
        }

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
        if (inputLocked || openingStage) return;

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
        if (inputLocked || openingStage || moving || current == null || target == null || IsStageInfoOpen) return;

        if (target == current)
        {
            ShowStageInfo(current);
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
            ShowStageInfo(current);
    }

    private bool IsStageInfoOpen => stageInfoPanel != null && stageInfoPanel.activeSelf;

    private void ShowStageInfo(MapNode node)
    {
        if (inputLocked || node == null || !node.IsUnlocked || string.IsNullOrWhiteSpace(node.stageSceneName))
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
        if (inputLocked || selectedStage == null || openingStage)
            return;

        openingStage = true;
        playButton.interactable = false;
        StartCoroutine(OpenStageAfterSound(selectedStage));
    }

    private IEnumerator OpenStageAfterSound(MapNode node)
    {
        if (playAudioSource != null && playSound != null)
        {
            playAudioSource.PlayOneShot(playSound, playSoundVolume);
            float duration = playSound.length / Mathf.Max(0.01f, Mathf.Abs(playAudioSource.pitch));
            yield return new WaitForSecondsRealtime(duration);
        }

        selectedStage = null;
        node.OpenStage();
        openingStage = false;
        playButton.interactable = true;
    }

    public void CloseStageInfo()
    {
        if (openingStage) return;

        selectedStage = null;

        if (stageInfoPanel != null)
            stageInfoPanel.SetActive(false);
    }
}
