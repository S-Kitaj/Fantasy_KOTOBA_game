using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// ボタンに付けてクリック音を鳴らす。
// シーン移動するボタンでは On Click に PlayClickAndLoadScene() だけを登録する。
// 音源はシーンをまたいで保持するため、シーン移動してもクリック音が途切れにくい。
[DisallowMultipleComponent]
public sealed class UIButtonClickSound : MonoBehaviour
{
    [Header("Click Sound")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    [Header("Scene Transition (optional)")]
    [Tooltip("クリック後に移動するシーン名。シーン移動しないボタンでは空欄でOKです。")]
    [SerializeField] private string destinationSceneName;
    [Tooltip("クリックしてからシーンを移動するまでの待機秒数です。")]
    [SerializeField, Min(0f)] private float sceneTransitionDelay = 0.5f;

    private static AudioSource sharedSource;
    private bool transitioning;

    // シーン移動しないボタンにも使用できる。
    public void PlayClick()
    {
        if (clickSound == null)
        {
            Debug.LogWarning("UIButtonClickSound: Click Soundに効果音を設定してください。", this);
            return;
        }

        if (sharedSource == null)
        {
            GameObject audioObject = new GameObject("UI_ClickSound_Player");
            DontDestroyOnLoad(audioObject);
            sharedSource = audioObject.AddComponent<AudioSource>();
            sharedSource.playOnAwake = false;
            sharedSource.loop = false;
            sharedSource.spatialBlend = 0f;
            sharedSource.volume = 1f;
        }

        sharedSource.PlayOneShot(clickSound, volume);
    }

    // クリック音を鳴らし、指定秒数経過したらシーンを切り替える。
    public void PlayClickAndLoadScene()
    {
        if (transitioning) return;

        if (string.IsNullOrWhiteSpace(destinationSceneName))
        {
            Debug.LogWarning("UIButtonClickSound: Destination Scene Nameを設定してください。", this);
            return;
        }

        transitioning = true;
        PlayClick();
        StartCoroutine(LoadSceneAfterDelay());
    }

    private IEnumerator LoadSceneAfterDelay()
    {
        // Time.timeScale = 0 の状態でも遷移できるようにする。
        yield return new WaitForSecondsRealtime(sceneTransitionDelay);
        SceneManager.LoadScene(destinationSceneName);
    }
}
