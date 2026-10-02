using System.Collections;
using UnityEngine;

public class TalkTrigger : MonoBehaviour
{
    [Header("Dialogue")]
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private DialogueData dialogueData;

    private bool playerIsNear = false;
    private bool isTalking = false;


    private void Update()
    {
        if (!playerIsNear || isTalking)
            return;

        if (dialogueManager == null)
            return;

        if (dialogueManager.WasNextTextPressed())
        {
            StartCoroutine(Talk());
        }
    }


    private IEnumerator Talk()
    {
        isTalking = true;

        // 話しかけた入力と文章送りが重ならないようにする
        yield return null;

        if (dialogueData == null)
        {
            isTalking = false;
            yield break;
        }

        yield return StartCoroutine(
            dialogueManager.ShowDialogue(dialogueData)
        );

        isTalking = false;
    }


    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerIsNear = true;
        }
    }


    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerIsNear = false;
        }
    }
}