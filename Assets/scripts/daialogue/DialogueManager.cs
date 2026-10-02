using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public class DialogueManager : MonoBehaviour
{
    [Header("会話UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private Image cutInImage;

    [Header("入力")]
    [SerializeField] private InputActionReference nextTextAction;
    
    [Header("Player")]
    [SerializeField] private Player1Controller playerController;
    
    [Header("文字送り")]
    [SerializeField] private float typingSpeed = 0.04f;

    private Coroutine typingCoroutine;
    private bool isTyping = false;
    private string currentFullText;

    private DialogueData currentDialogueData;
    private int currentLine;
    private bool isDialogueActive;
    
    public bool IsDialogueActive => isDialogueActive;

    private void OnEnable()
    {
        if (nextTextAction != null)
        {
            nextTextAction.action.Enable();
        }
    }

    // InputSystemの安全な後処理としてOnDisableを追加推奨
    private void OnDisable()
    {
        if (nextTextAction != null)
        {
            nextTextAction.action.Disable();
        }
    }

    private void Start()
    {
        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        if (cutInImage != null)
        {
            cutInImage.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (!isDialogueActive) return;
        if (nextTextAction == null) return;

        if (nextTextAction.action.WasPressedThisFrame())
        {
            if (isTyping)
            {
                CompleteCurrentLine();
            }
            else
            {
                NextLine();
            }
        }
    }

    public IEnumerator ShowDialogue(DialogueData dialogueData, bool controlPlayer = true)
    {
        if (dialogueData == null || dialogueData.lines == null || dialogueData.lines.Length == 0)
        {
            yield break;
        }

        if (dialoguePanel == null || dialogueText == null)
        {
            yield break;
        }

        // 他の会話が終わるまで待機
        yield return new WaitUntil(() => !isDialogueActive);

        currentDialogueData = dialogueData;
        currentLine = 0;
        isDialogueActive = true;
        
        if (controlPlayer && playerController != null)
        {
            playerController.enabled = false;
        }
        
        dialoguePanel.SetActive(true);

        ShowCurrentLine();

        // 最後まで送られるのを待つ
        yield return new WaitUntil(() => !isDialogueActive);

        dialoguePanel.SetActive(false);

        if (cutInImage != null)
        {
            cutInImage.gameObject.SetActive(false);
        }
        
        if (controlPlayer && playerController != null)
        {
            playerController.enabled = true;
        }
        
        currentDialogueData = null;
    }

    private void ShowCurrentLine()
    {
        if (currentDialogueData == null) return;

        DialogueLine line = currentDialogueData.lines[currentLine];
        
        // カットイン画像の更新処理を呼び出し
        UpdateCutIn(line);

        currentFullText = line.text;

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }

        typingCoroutine = StartCoroutine(TypeText(currentFullText));
    }

    private IEnumerator TypeText(string text)
    {
        isTyping = true;
        dialogueText.text = "";

        foreach (char c in text)
        {
            dialogueText.text += c;
            yield return new WaitForSeconds(typingSpeed);
        }

        dialogueText.text = text;
        isTyping = false;
        typingCoroutine = null;
    }

    private void UpdateCutIn(DialogueLine line)
    {
        if (cutInImage == null) return;

        // キャラ一律の判定を廃止し、行ごとの画像（cutInSprite）が設定されているかのみを判定
        if (line.cutInSprite != null)
        {
            cutInImage.sprite = line.cutInSprite;
            cutInImage.gameObject.SetActive(true);
        }
        else
        {
            // 画像がセットされていない行では非表示にする
            cutInImage.gameObject.SetActive(false);
        }
    }

    public bool WasNextTextPressed()
    {
        if (nextTextAction == null || !nextTextAction.action.enabled)
            return false;

        return nextTextAction.action.WasPressedThisFrame();
    }

    private void NextLine()
    {
        if (currentDialogueData == null) return;

        currentLine++;

        if (currentLine < currentDialogueData.lines.Length)
        {
            ShowCurrentLine();
        }
        else
        {
            isDialogueActive = false;
        }
    }

    private void CompleteCurrentLine()
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        dialogueText.text = currentFullText;
        isTyping = false;
    }
}