using System.Collections;
using UnityEngine;

public class DialogueTrigger : MonoBehaviour
{
    [Header("再生する会話")]
    [SerializeField] private DialogueData dialogueData;

    [Header("設定")]
    [SerializeField] private bool triggerOnce = true;

    private bool hasTriggered;


    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        if (triggerOnce && hasTriggered)
        {
            return;
        }

        DialogueManager manager =
            FindFirstObjectByType<DialogueManager>();

        if (manager == null)
        {
            Debug.LogError("DialogueManagerが見つかりません。");
            return;
        }

        hasTriggered = true;

        StartCoroutine(StartDialogue(manager));
    }


    private IEnumerator StartDialogue(
        DialogueManager manager
    )
    {
        yield return manager.ShowDialogue(dialogueData);
    }
}