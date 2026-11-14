using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ステージ中に Esc キーか画面の隅のボタンで開くメニュー。「つづける／マップにもどる／タイトルへ／全画面」を出す。
// スマホには Esc キーが無いので、ステージから抜ける手段はこのボタンになる。
// Assets/Resources/PauseMenu.prefab に置いておくと、シーンを開いた時に自動で出てくる。
// 各ステージのシーンに置く必要はない。Prefab は Tools > ポーズメニューを作る で作れる。
public class PauseMenu : MonoBehaviour
{
    // Assets/Resources からの場所。拡張子は付けない。
    private const string PrefabPath = "PauseMenu";

    [Header("References")]
    [Tooltip("メニュー本体です。閉じている間は非表示にします。")]
    [SerializeField] private GameObject menuPanel;
    [Tooltip("画面の隅に出しておく、メニューを開くボタンです。未設定なら Esc キーだけで開きます。")]
    [SerializeField] private Button openButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button mapButton;
    [SerializeField] private Button titleButton;
    [Tooltip("全画面の切り替えボタンです。全画面にできないブラウザ（iPhone の Safari など）では隠します。未設定でも動きます。")]
    [SerializeField] private Button fullscreenButton;

    [Header("Scenes")]
    [SerializeField] private string mapSceneName = "Map";
    [SerializeField] private string titleSceneName = "Title";
    [Tooltip("このメニューを出さないシーンです。")]
    [SerializeField] private string[] excludedScenes = { "Title", "Map" };

    [Header("Behaviour")]
    [Tooltip("メニューを開いている間、ゲームの時間を止めます。")]
    [SerializeField] private bool stopTimeWhileOpen = true;
    [Tooltip("Esc キーでも開け閉めできるようにします。")]
    [SerializeField] private bool useEscapeKey = true;

    private bool isOpen;
    private bool isLoading;

    public bool IsOpen => isOpen;

    // シーンを開くたびに呼ばれるよう、ゲーム開始時に一度だけ登録する。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSpawner()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // エディタで Play を押した時など、最初のシーンでは sceneLoaded が来ないことがあるので、ここでも出す。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void SpawnForFirstScene()
    {
        SpawnFor(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;

        SpawnFor(scene);
    }

    private static void SpawnFor(Scene scene)
    {
        // すでに出ている場合や、シーンに直接置いてある場合は、そちらを使う。
        if (FindFirstObjectByType<PauseMenu>() != null)
            return;

        PauseMenu prefab = Resources.Load<PauseMenu>(PrefabPath);

        // Prefab をまだ作っていない間は何もしない。
        if (prefab == null || prefab.IsExcluded(scene.name))
            return;

        PauseMenu menu = Instantiate(prefab);
        menu.name = prefab.name;
    }

    private void Awake()
    {
        if (menuPanel == null || resumeButton == null || mapButton == null || titleButton == null)
        {
            Debug.LogError("PauseMenu: Menu Panel と Resume / Map / Title の各ボタンを設定してください。", this);
            enabled = false;
            return;
        }

        resumeButton.onClick.AddListener(Close);
        mapButton.onClick.AddListener(GoToMap);
        titleButton.onClick.AddListener(GoToTitle);

        if (openButton != null)
            openButton.onClick.AddListener(Open);

        if (fullscreenButton != null)
        {
            if (WebBrowserInfo.CanFullscreen)
                fullscreenButton.onClick.AddListener(ToggleFullscreen);
            else
                fullscreenButton.gameObject.SetActive(false);
        }

        SetOpen(false);
    }

    private void OnDestroy()
    {
        if (resumeButton != null) resumeButton.onClick.RemoveListener(Close);
        if (mapButton != null) mapButton.onClick.RemoveListener(GoToMap);
        if (titleButton != null) titleButton.onClick.RemoveListener(GoToTitle);
        if (openButton != null) openButton.onClick.RemoveListener(Open);
        if (fullscreenButton != null) fullscreenButton.onClick.RemoveListener(ToggleFullscreen);

        // 時間を止めたまま消えると、次のシーンが動かなくなる。
        if (isOpen && stopTimeWhileOpen)
            Time.timeScale = 1f;
    }

    private void Update()
    {
        if (!useEscapeKey || isLoading || Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isOpen)
                Close();
            else
                Open();
        }
    }

    // Open Button の On Click からも呼べる。
    public void Open()
    {
        if (!enabled || isLoading || isOpen)
            return;

        SetOpen(true);
    }

    // 「つづける」。
    public void Close()
    {
        if (!enabled || isLoading || !isOpen)
            return;

        SetOpen(false);
    }

    // 「マップにもどる」。クリアの記録は変わらない。
    public void GoToMap()
    {
        LoadScene(mapSceneName);
    }

    // 「タイトルへ」。
    public void GoToTitle()
    {
        LoadScene(titleSceneName);
    }

    // 「全画面」。スマホでは画面が広く使えるようになる。切り替えたらメニューを閉じる。
    public void ToggleFullscreen()
    {
        if (!enabled || isLoading)
            return;

        Screen.fullScreen = !Screen.fullScreen;
        Close();
    }

    private void SetOpen(bool open)
    {
        isOpen = open;
        menuPanel.SetActive(open);

        if (openButton != null)
            openButton.gameObject.SetActive(!open);

        if (stopTimeWhileOpen)
            Time.timeScale = open ? 0f : 1f;

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return;

        // 矢印キーと Enter でも選べるよう、開いた時は「つづける」を選んでおく。
        if (open)
        {
            eventSystem.SetSelectedGameObject(resumeButton.gameObject);
        }
        else
        {
            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(transform))
                eventSystem.SetSelectedGameObject(null);
        }
    }

    private void LoadScene(string sceneName)
    {
        if (!enabled || isLoading)
            return;

        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("PauseMenu: シーン名「" + sceneName + "」と Build Profiles の Scene List を確認してください。", this);
            return;
        }

        isLoading = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    private bool IsExcluded(string sceneName)
    {
        if (excludedScenes == null)
            return false;

        foreach (string excluded in excludedScenes)
        {
            if (excluded == sceneName)
                return true;
        }

        return false;
    }
}
