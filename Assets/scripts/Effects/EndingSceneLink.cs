using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// ボタンの On Click または On Stage Completed に OpenScene() を登録する。
// 常に有効な管理用オブジェクトに付ける。
public sealed class EndingSceneLink : MonoBehaviour
{
    [SerializeField] private string sceneName = "title";
    private bool loading;

    public void OpenScene()
    {
        if (loading || !isActiveAndEnabled) return;
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("EndingSceneLink: シーン名と Build Profiles の Scene List を確認してください: " + sceneName, this);
            return;
        }
        loading = true;
        StartCoroutine(Load());
    }

    private IEnumerator Load()
    {
        Time.timeScale = 1f;
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        if (operation == null)
        {
            loading = false;
            yield break;
        }
        while (!operation.isDone) yield return null;
    }
}
