using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class WordPuzzleManager : MonoBehaviour
{
    [Serializable]
    private class PuzzleImageChanges
    {
        public WordPuzzleStageData stage;
        public WordPuzzleData puzzle;
        [Tooltip("この問題の開始時に Puzzle Start Sound を鳴らします。")]
        public bool playSoundOnPuzzleStart;
        public List<Image> showImages = new List<Image>();
        public List<Image> hideImages = new List<Image>();
        [Tooltip("未設定なら通常のフェード。明滅や窓の演出には、PuzzleRevealEffect を付けたオブジェクトを指定します。")]
        public PuzzleRevealEffect revealEffect;
        [Tooltip("正解音の後、画像の演出が始まる瞬間に鳴らす音です。")]
        public AudioClip revealSound;
    }

    [Serializable]
    private class StageTransition
    {
        public WordPuzzleStageData fromStage;
        public WordPuzzleStageData nextStage;
        public GameObject button;
        public List<Image> showImages = new List<Image>();
        public List<Image> hideImages = new List<Image>();
    }

    private const string DefaultInstruction =
        " ";

    [Header("Stage")]
    [Tooltip("PuzzleSceneを直接再生した場合に使用するステージです。")]
    [SerializeField] private WordPuzzleStageData defaultStage;
    [SerializeField] private bool startAutomatically = true;

    [Header("Puzzle UI")]
    [SerializeField] private GameObject puzzleRoot;
    [Tooltip("文字タイルが画面にある間だけ表示する、フレームのImageです。文字やボタンを含む親オブジェクトは指定しないでください。")]
    [SerializeField] private Image puzzleFrameImage;
    [SerializeField] private Transform tileArea;
    [SerializeField] private WordTile wordTilePrefab;
    [Tooltip("現在の問題番号を 2/12 の形式で表示する TextMeshPro のテキストです。")]
    [SerializeField] private TMP_Text puzzleCountText;

    [Header("Stage Visuals")]
    [SerializeField] private Image backgroundImage;

    [Header("Stage Transitions")]
    [Tooltip("ステージ終了後のボタンごとに、移動先ステージと世界のImageを設定します。")]
    [SerializeField] private List<StageTransition> stageTransitions = new List<StageTransition>();

    [Header("Images After Each Puzzle")]
    [Tooltip("画像を変えたい問題だけ登録します。未登録の問題はすぐ次へ進みます。")]
    [FormerlySerializedAs("imageChangesOnSolve")]
    [FormerlySerializedAs("imageChangesOnContinue")]
    [SerializeField] private List<PuzzleImageChanges> puzzleImageChanges = new List<PuzzleImageChanges>();
    [Tooltip("Imageのフェードにかける秒数です。")]
    [SerializeField, Min(0f)] private float imageFadeSeconds = 0.6f;
    [Tooltip("フェード後、次の問題またはステージを開くまで世界を見せる秒数です。")]
    [SerializeField, Min(0f)] private float worldRevealSeconds = 1.5f;

    [Header("Text")]
    [SerializeField] private TMP_Text beforePuzzleText;
    [SerializeField] private TMP_Text afterPuzzleText;
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private TMP_Text trueFeelingText;

    [Header("Text Reveal")]
    [SerializeField, Min(0f)] private float normalCharacterInterval = 0.025f;
    [SerializeField, Min(0f)] private float puzzleCharacterInterval = 0.12f;
    [SerializeField] private AudioSource puzzleAudioSource;
    [SerializeField] private AudioClip puzzleCharacterSound;

    [Header("Puzzle Sounds")]
    [Tooltip("正解音とパズル開始音を再生するAudio Sourceです。BGMとは別のものを設定してください。")]
    [SerializeField] private AudioSource effectAudioSource;
    [Tooltip("文字パネルのクリック音に使うAudio Sourceです。未設定ならEffect Audio Sourceを使います。")]
    [SerializeField] private AudioSource tileClickAudioSource;
    [Tooltip("文字パネルをクリックしたときに鳴らす音です。選択解除や2枚目の選択でも鳴ります。")]
    [SerializeField] private AudioClip tileClickSound;
    [Tooltip("パズルに正解した瞬間に鳴らす音です。")]
    [SerializeField] private AudioClip correctAnswerSound;
    [Tooltip("Puzzle Image Changes でチェックした問題の開始時に鳴らす音です。")]
    [FormerlySerializedAs("imageFadeSound")]
    [SerializeField] private AudioClip puzzleStartSound;

    [Header("Result UI")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Button resetButton;
    [Tooltip("正解を表示してから自動で次の問題へ進むまでの秒数です。最後の問題では世界画面のボタンが出ます。")]
    [SerializeField, Min(0f)] private float autoAdvanceSeconds = 1.5f;

    [Header("Feedback Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color correctColor = new Color(0.35f, 0.9f, 0.55f);

    [Header("Events")]
    [SerializeField] private UnityEvent onPuzzleSolved;
    [SerializeField] private UnityEvent onSequenceCompleted;

    private readonly List<WordTile> createdTiles = new List<WordTile>();

    private WordPuzzleStageData activeStage;
    private int currentPuzzleIndex = -1;
    private int firstSelectedIndex = -1;
    private bool isSolved;
    private bool isRevealing;
    private bool stageCompleted;
    private Coroutine revealCoroutine;
    private Coroutine autoAdvanceCoroutine;
    private Coroutine worldTransitionCoroutine;
    private CanvasGroup puzzleCanvasGroup;

    public bool IsSolved => isSolved;
    public int CurrentPuzzleIndex => currentPuzzleIndex;
    public WordPuzzleStageData ActiveStage => activeStage;

    private List<WordPuzzleData> Puzzles => activeStage == null ? null : activeStage.puzzles;

    private void Awake()
    {
        activeStage = WordPuzzleStageSelection.SelectedStage != null
            ? WordPuzzleStageSelection.SelectedStage
            : defaultStage;

        ApplyStageVisuals();
        RefreshStageButtons();
    }

    private void Start()
    {
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (startAutomatically)
            BeginPuzzleSequence();
        else
        {
            UpdatePuzzleCountText();
            SetPuzzleVisible(false);
        }
    }

    public void BeginPuzzleSequence()
    {
        if (activeStage == null)
        {
            Debug.LogError(
                "WordPuzzleManager: Stage Dataがありません。Default Stageを設定するか、Stage Launcherから開始してください。",
                this);
            return;
        }

        if (Puzzles == null || Puzzles.Count == 0)
        {
            Debug.LogError($"WordPuzzleManager: {activeStage.name} にPuzzle Dataが登録されていません。", activeStage);
            return;
        }

        currentPuzzleIndex = 0;
        stageCompleted = false;
        RefreshStageButtons();

        SetPuzzleVisible(true);

        LoadCurrentPuzzle();
    }

    public void StartPuzzleAt(int index)
    {
        if (Puzzles == null || index < 0 || index >= Puzzles.Count)
        {
            Debug.LogError($"WordPuzzleManager: 問題番号 {index} は範囲外です。", this);
            return;
        }

        currentPuzzleIndex = index;
        stageCompleted = false;
        RefreshStageButtons();

        SetPuzzleVisible(true);

        LoadCurrentPuzzle();
    }

    private void LoadCurrentPuzzle(bool playStartSound = true)
    {
        StopAutoAdvance();

        if (Puzzles == null || currentPuzzleIndex < 0 || currentPuzzleIndex >= Puzzles.Count)
            return;

        WordPuzzleData data = Puzzles[currentPuzzleIndex];

        if (!ValidateData(data))
            return;

        UpdatePuzzleCountText();
        ClearGeneratedTiles();
        if (playStartSound)
        {
            PuzzleImageChanges changes = FindPuzzleImageChanges();
            if (changes != null && changes.playSoundOnPuzzleStart)
                PlayEffect(puzzleStartSound);
        }
        firstSelectedIndex = -1;
        isSolved = false;
        isRevealing = true;

        PrepareOptionalText(beforePuzzleText);
        PrepareOptionalText(afterPuzzleText);

        if (instructionText != null)
        {
            instructionText.text = string.IsNullOrWhiteSpace(data.instructionText)
                ? DefaultInstruction
                : data.instructionText;
        }

        if (feedbackText != null)
        {
            feedbackText.text = "最初の文字を選んでください。";
            feedbackText.color = normalColor;
        }

        if (trueFeelingText != null)
            trueFeelingText.text = string.Empty;

        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (resetButton != null)
            resetButton.interactable = true;

        StopReveal();
        revealCoroutine = StartCoroutine(RevealPuzzleLine(data));
    }

    public void LoadStage(WordPuzzleStageData stageData)
    {
        if (stageData == null)
        {
            Debug.LogError("WordPuzzleManager: 読み込むStage Dataがnullです。", this);
            return;
        }

        StopAutoAdvance();
        StopWorldTransition();
        StopReveal();
        ClearGeneratedTiles();
        activeStage = stageData;
        currentPuzzleIndex = -1;
        firstSelectedIndex = -1;
        isSolved = false;
        isRevealing = false;
        UpdatePuzzleCountText();
        ApplyStageVisuals();
        BeginPuzzleSequence();
    }

    private void UpdatePuzzleCountText()
    {
        if (puzzleCountText == null)
            return;

        if (Puzzles == null || currentPuzzleIndex < 0 || currentPuzzleIndex >= Puzzles.Count)
        {
            puzzleCountText.text = string.Empty;
            return;
        }

        int total = activeStage.totalPuzzleCount > 0
            ? activeStage.totalPuzzleCount
            : Puzzles.Count;
        puzzleCountText.text = $"{currentPuzzleIndex + 1}/{total}";
    }

    private void ApplyStageVisuals()
    {
        if (backgroundImage != null && activeStage != null && activeStage.backgroundSprite != null)
        {
            backgroundImage.sprite = activeStage.backgroundSprite;
            backgroundImage.enabled = true;
        }
    }

    private void SetPuzzleVisible(bool visible)
    {
        if (!visible)
            SetPuzzleFrameVisible(false);

        if (puzzleRoot == null)
            return;

        if (!puzzleRoot.activeSelf)
            puzzleRoot.SetActive(true);

        if (puzzleCanvasGroup == null)
        {
            puzzleCanvasGroup = puzzleRoot.GetComponent<CanvasGroup>();
            if (puzzleCanvasGroup == null)
                puzzleCanvasGroup = puzzleRoot.AddComponent<CanvasGroup>();
        }

        puzzleCanvasGroup.alpha = visible ? 1f : 0f;
        puzzleCanvasGroup.interactable = visible;
        puzzleCanvasGroup.blocksRaycasts = visible;
    }

    private void SetPuzzleFrameVisible(bool visible)
    {
        if (puzzleFrameImage != null)
            puzzleFrameImage.enabled = visible;
    }

    public void OnTileClicked(WordTile clickedTile)
    {
        if (isSolved || isRevealing || clickedTile == null || currentPuzzleIndex < 0)
            return;

        int clickedIndex = createdTiles.IndexOf(clickedTile);

        if (clickedIndex < 0)
            return;

        PlayEffect(tileClickSound, tileClickAudioSource);

        if (firstSelectedIndex < 0)
        {
            firstSelectedIndex = clickedIndex;
            clickedTile.SetSelected(true);
            ShowFeedback("もう1文字を選んでください。", normalColor);
            return;
        }

        if (clickedIndex == firstSelectedIndex)
        {
            clickedTile.SetSelected(false);
            firstSelectedIndex = -1;
            ShowFeedback("選択を解除しました。", normalColor);
            return;
        }

        WordTile firstTile = createdTiles[firstSelectedIndex];
        firstTile.SetSelected(false);

        int firstIndex = firstSelectedIndex;
        firstSelectedIndex = -1;

        SwapTiles(firstIndex, clickedIndex);

        WordPuzzleData data = Puzzles[currentPuzzleIndex];
        JudgeAfterMove(data);
    }

    private void SwapTiles(int firstIndex, int secondIndex)
    {
        WordTile temp = createdTiles[firstIndex];
        createdTiles[firstIndex] = createdTiles[secondIndex];
        createdTiles[secondIndex] = temp;

        for (int i = 0; i < createdTiles.Count; i++)
            createdTiles[i].transform.SetSiblingIndex(i);
    }

    private void JudgeAfterMove(WordPuzzleData data)
    {
        if (string.Equals(BuildCurrentText(), data.answerText, StringComparison.Ordinal))
        {
            SolveCurrentPuzzle(data);
            return;
        }

        ShowFeedback("もう少し並べ替えてみよう。", normalColor);
    }

    private void SolveCurrentPuzzle(WordPuzzleData data)
    {
        isSolved = true;
        PlayEffect(correctAnswerSound);
        SetTilesInteractable(false);
        ShowFeedback("本当の言葉が見つかった！", correctColor);

        if (resetButton != null)
            resetButton.interactable = false;

        if (trueFeelingText != null)
            trueFeelingText.text = data.trueFeeling;

        if (resultPanel != null)
            resultPanel.SetActive(true);

        onPuzzleSolved?.Invoke();

        if (isSolved && worldTransitionCoroutine == null)
            autoAdvanceCoroutine = StartCoroutine(AutoAdvanceAfterSolve());
    }

    private IEnumerator AutoAdvanceAfterSolve()
    {
        if (autoAdvanceSeconds > 0f)
            yield return new WaitForSecondsRealtime(autoAdvanceSeconds);
        else
            yield return null;

        autoAdvanceCoroutine = null;
        NextPuzzle();
    }

    private void PlayEffect(AudioClip clip, AudioSource audioSource = null)
    {
        AudioSource source = audioSource != null ? audioSource : effectAudioSource;
        if (source != null && source.isActiveAndEnabled && clip != null)
            source.PlayOneShot(clip);
    }

    public void ResetPuzzle()
    {
        if (currentPuzzleIndex < 0 || worldTransitionCoroutine != null)
            return;

        LoadCurrentPuzzle(false);
    }

    public void NextPuzzle()
    {
        if (!isSolved || worldTransitionCoroutine != null)
            return;

        StopAutoAdvance();
        int nextIndex = currentPuzzleIndex + 1;
        PuzzleImageChanges changes = FindPuzzleImageChanges();

        if (changes != null && (HasImages(changes.showImages) || HasImages(changes.hideImages) ||
                                changes.revealEffect != null || changes.revealSound != null))
        {
            worldTransitionCoroutine = StartCoroutine(ShowPuzzleResultAndAdvance(changes, nextIndex));
            return;
        }

        AdvanceAfterPuzzle(nextIndex);
    }

    private PuzzleImageChanges FindPuzzleImageChanges()
    {
        if (Puzzles == null || currentPuzzleIndex < 0 || currentPuzzleIndex >= Puzzles.Count)
            return null;

        foreach (PuzzleImageChanges changes in puzzleImageChanges)
        {
            if (changes != null && changes.stage == activeStage &&
                changes.puzzle == Puzzles[currentPuzzleIndex])
                return changes;
        }

        return null;
    }

    private static bool HasImages(List<Image> images)
    {
        if (images == null)
            return false;

        foreach (Image image in images)
        {
            if (image != null)
                return true;
        }

        return false;
    }

    private IEnumerator ShowPuzzleResultAndAdvance(PuzzleImageChanges changes, int nextIndex)
    {
        SetPuzzleVisible(false);
        PlayEffect(changes.revealSound);
        if (changes.revealEffect != null)
            yield return changes.revealEffect.Play(changes.showImages, changes.hideImages);
        else
            yield return PuzzleRevealEffect.FadeImages(changes.showImages, changes.hideImages, imageFadeSeconds);

        if (worldRevealSeconds > 0f)
            yield return new WaitForSecondsRealtime(worldRevealSeconds);
        else
            yield return null;

        worldTransitionCoroutine = null;
        AdvanceAfterPuzzle(nextIndex);
    }

    private void AdvanceAfterPuzzle(int nextIndex)
    {
        if (Puzzles != null && nextIndex < Puzzles.Count)
        {
            currentPuzzleIndex = nextIndex;
            SetPuzzleVisible(true);
            LoadCurrentPuzzle();
        }
        else
        {
            SetPuzzleVisible(false);
            if (puzzleCountText != null)
                puzzleCountText.text = string.Empty;

            isSolved = false;
            stageCompleted = true;
            RefreshStageButtons();
            onSequenceCompleted?.Invoke();
        }
    }

    // 世界画面のボタンから、Stage Transitions の番号を指定して呼ぶ。
    public void OpenStageFromButton(int transitionIndex)
    {
        if (!stageCompleted || worldTransitionCoroutine != null ||
            transitionIndex < 0 || transitionIndex >= stageTransitions.Count)
            return;

        StageTransition transition = stageTransitions[transitionIndex];
        if (transition == null || transition.fromStage != activeStage || transition.nextStage == null)
            return;

        worldTransitionCoroutine = StartCoroutine(ShowWorldAndOpenStage(transition));
    }

    private IEnumerator ShowWorldAndOpenStage(StageTransition transition)
    {
        stageCompleted = false;
        RefreshStageButtons();
        yield return PuzzleRevealEffect.FadeImages(transition.showImages, transition.hideImages, imageFadeSeconds);

        if (worldRevealSeconds > 0f)
            yield return new WaitForSecondsRealtime(worldRevealSeconds);
        else
            yield return null;

        worldTransitionCoroutine = null;
        LoadStage(transition.nextStage);
    }

    private void RefreshStageButtons()
    {
        HashSet<GameObject> visibleButtons = new HashSet<GameObject>();

        foreach (StageTransition transition in stageTransitions)
        {
            if (transition != null && transition.button != null &&
                stageCompleted && transition.fromStage == activeStage)
                visibleButtons.Add(transition.button);
        }

        foreach (StageTransition transition in stageTransitions)
        {
            if (transition != null && transition.button != null)
                transition.button.SetActive(visibleButtons.Contains(transition.button));
        }
    }

    public void ClosePuzzle()
    {
        StopAutoAdvance();
        StopWorldTransition();
        StopReveal();
        ClearGeneratedTiles();
        currentPuzzleIndex = -1;
        firstSelectedIndex = -1;
        isSolved = false;
        isRevealing = false;
        UpdatePuzzleCountText();
        stageCompleted = false;
        RefreshStageButtons();

        if (resultPanel != null)
            resultPanel.SetActive(false);

        SetPuzzleVisible(false);
    }

    private bool ValidateData(WordPuzzleData data)
    {
        if (data == null)
        {
            Debug.LogError("WordPuzzleManager: Puzzle Dataがnullです。", this);
            return false;
        }

        if (string.IsNullOrEmpty(data.initialText) || string.IsNullOrEmpty(data.answerText))
        {
            Debug.LogError($"WordPuzzleManager: {data.name} のInitial TextまたはAnswer Textが空です。", data);
            return false;
        }

        List<string> initialTokens = SplitIntoTokens(data.initialText);
        List<string> answerTokens = SplitIntoTokens(data.answerText);

        if (!HaveSameTokens(initialTokens, answerTokens))
        {
            Debug.LogError(
                $"WordPuzzleManager: {data.name} のInitial TextとAnswer Textで文字数または文字の種類が一致していません。",
                data);
            return false;
        }

        if (tileArea == null || wordTilePrefab == null)
        {
            Debug.LogError("WordPuzzleManager: Tile AreaまたはWord Tile Prefabが設定されていません。", this);
            return false;
        }

        return true;
    }

    private static List<string> SplitIntoTokens(string text)
    {
        List<string> tokens = new List<string>();
        TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(text ?? string.Empty);

        while (enumerator.MoveNext())
            tokens.Add(enumerator.GetTextElement());

        return tokens;
    }

    private static bool HaveSameTokens(List<string> first, List<string> second)
    {
        if (first.Count != second.Count)
            return false;

        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (string token in first)
        {
            if (!counts.ContainsKey(token))
                counts[token] = 0;

            counts[token]++;
        }

        foreach (string token in second)
        {
            if (!counts.ContainsKey(token))
                return false;

            counts[token]--;

            if (counts[token] < 0)
                return false;
        }

        return true;
    }

    private string BuildCurrentText()
    {
        StringBuilder builder = new StringBuilder();

        foreach (WordTile tile in createdTiles)
            builder.Append(tile.Token);

        return builder.ToString();
    }

    private IEnumerator RevealPuzzleLine(WordPuzzleData data)
    {
        yield return RevealNormalText(beforePuzzleText, data.beforePuzzleText);

        List<string> tokens = SplitIntoTokens(data.initialText);

        for (int i = 0; i < tokens.Count; i++)
        {
            if (i == 0)
                SetPuzzleFrameVisible(true);

            WordTile tile = Instantiate(wordTilePrefab, tileArea);
            tile.name = $"WordTile_{i}_{tokens[i]}";
            tile.Initialize(tokens[i], this);
            tile.SetInteractable(false);
            createdTiles.Add(tile);

            if (puzzleAudioSource != null && puzzleCharacterSound != null)
                puzzleAudioSource.PlayOneShot(puzzleCharacterSound);

            if (puzzleCharacterInterval > 0f)
                yield return new WaitForSecondsRealtime(puzzleCharacterInterval);
        }

        yield return RevealNormalText(afterPuzzleText, data.afterPuzzleText);

        isRevealing = false;
        revealCoroutine = null;
        SetTilesInteractable(true);
        ShowFeedback("最初の文字を選んでください。", normalColor);
    }

    private IEnumerator RevealNormalText(TMP_Text target, string message)
    {
        if (target == null)
            yield break;

        if (string.IsNullOrEmpty(message))
        {
            target.text = string.Empty;
            target.gameObject.SetActive(false);
            yield break;
        }

        target.gameObject.SetActive(true);
        target.text = string.Empty;
        List<string> characters = SplitIntoTokens(message);

        foreach (string character in characters)
        {
            target.text += character;

            if (normalCharacterInterval > 0f)
                yield return new WaitForSecondsRealtime(normalCharacterInterval);
        }
    }

    private static void PrepareOptionalText(TMP_Text target)
    {
        if (target == null)
            return;

        target.text = string.Empty;
        target.gameObject.SetActive(false);
    }

    private void StopReveal()
    {
        if (revealCoroutine != null)
        {
            StopCoroutine(revealCoroutine);
            revealCoroutine = null;
        }
    }

    private void StopAutoAdvance()
    {
        if (autoAdvanceCoroutine != null)
        {
            StopCoroutine(autoAdvanceCoroutine);
            autoAdvanceCoroutine = null;
        }
    }

    private void StopWorldTransition()
    {
        if (worldTransitionCoroutine != null)
        {
            StopCoroutine(worldTransitionCoroutine);
            worldTransitionCoroutine = null;
        }
    }

    private void SetTilesInteractable(bool value)
    {
        foreach (WordTile tile in createdTiles)
            tile.SetInteractable(value);
    }

    private void ShowFeedback(string message, Color color)
    {
        if (feedbackText == null)
            return;

        feedbackText.text = message;
        feedbackText.color = color;
    }

    private void ClearGeneratedTiles()
    {
        SetPuzzleFrameVisible(false);

        foreach (WordTile tile in createdTiles)
        {
            if (tile != null)
            {
                tile.gameObject.SetActive(false);
                Destroy(tile.gameObject);
            }
        }

        createdTiles.Clear();
    }
}
