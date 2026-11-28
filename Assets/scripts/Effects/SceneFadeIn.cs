using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// credit シーンの常に有効な CreditDirector に付ける。
public sealed class SceneFadeIn : MonoBehaviour
{
    [SerializeField] private Image blackOverlay;
    [SerializeField] private CanvasGroup contentGroup;
    [SerializeField, Min(0f)] private float fadeSeconds = 1f;

    private void Awake()
    {
        Time.timeScale = 1f;
        if (blackOverlay == null)
        {
            Debug.LogError("SceneFadeIn: Black Overlay を設定してください。", this);
            enabled = false;
            return;
        }
        blackOverlay.gameObject.SetActive(true);
        blackOverlay.enabled = true;
        blackOverlay.color = Color.black;
        blackOverlay.raycastTarget = true;
        if (contentGroup != null)
        {
            contentGroup.alpha = 1f;
            contentGroup.interactable = false;
            contentGroup.blocksRaycasts = false;
        }
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private IEnumerator Start()
    {
        if (blackOverlay == null) yield break;
        // 新しいシーンでも最初の1フレームを黒で表示する。
        yield return null;
        float elapsed = 0f;
        while (elapsed < fadeSeconds)
        {
            blackOverlay.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(elapsed / fadeSeconds));
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        blackOverlay.color = new Color(0f, 0f, 0f, 0f);
        blackOverlay.raycastTarget = false;
        if (contentGroup != null)
        {
            contentGroup.interactable = true;
            contentGroup.blocksRaycasts = true;
        }
    }
}
