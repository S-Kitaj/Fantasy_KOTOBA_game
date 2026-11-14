using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WordCreation.SeekWords
{
    /// <summary>
    /// 指定したシークワーズのマスに、操作を遮らない四角い枠を表示します。
    /// Canvas直下の空オブジェクトに追加し、ManagerとRow/Columnを設定してください。
    /// Row/Columnは1から数えます。Only For PuzzleにStage4の盤面を指定すると、
    /// その盤面でだけ表示されます。Tutorial Textには専用のUI Text (TMP)を割り当てます。
    /// ステージ開始時に表示する場合は、Stage SequenceのStage Start Highlightsに登録します。
    /// 最初の盤面生成直後に、枠・説明文・Tutorial Panelをまとめて表示します。
    /// このスクリプトのオブジェクトはTutorial Panelの外に置いてください。
    /// </summary>
    [AddComponentMenu("Word Puzzle/Seek Words Cell Highlighter")]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class SeekWordsCellHighlighter : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("シークワーズを表示しているSeekWordsManagerを指定します。")]
        public SeekWordsManager manager;

        [Tooltip("指定した盤面でだけ表示します。Stage4専用にする場合は、そのSeekWordsDataを指定してください。未設定ならすべての盤面が対象です。")]
        public SeekWordsData onlyForPuzzle;

        [Tooltip("上から何行目か。最上段は1です。")]
        [Min(1)] public int row = 1;

        [Tooltip("左から何列目か。左端は1です。. の空き位置も数えます。")]
        [Min(1)] public int column = 1;

        [Header("Visibility")]
        [Tooltip("このコンポーネントが有効になったとき、自動でチュートリアルを開始します。説明パネルはすぐに表示し、枠はマスが生成され次第表示します。Only For Puzzleの指定は適用されます。")]
        public bool showOnEnable = true;

        [Tooltip("対象マスを使い切ったら枠・説明文・背景を隠します。2回マスは2回目の正解後に隠れ、単語イベントからHideHighlightを呼んでも1回目では終了しません。Undoでは表示と説明文が戻ります。途中で強制終了する場合はForceHideHighlightを使います。")]
        public bool hideWhenUsed = true;

        [Header("Tutorial Text")]
        [Tooltip("説明文の背景Panelを指定します。子の文字や装飾もまとめて表示・非表示にします。このスクリプトのオブジェクトやその親は指定せず、別のPanelを使ってください。未設定なら文字だけ切り替えます。")]
        public GameObject tutorialPanel;

        [Tooltip("説明文を表示する専用のUI Text (TMP)。Tutorial Panelの子に置き、位置・フォント・文字サイズはText側で設定します。文字自身のGameObjectは有効のままにしてください。")]
        public TMP_Text tutorialText;

        [TextArea(1, 3)]
        [Tooltip("1回目に使うまでの説明文。開始時から、対象マスを使った最初の正解が確定するまで表示します。")]
        public string tutorialMessage = "青色のマスは2回通過できます。";

        [TextArea(1, 3)]
        [Tooltip("2回マスを1回使った後の説明文。どの単語を先に答えても、指定した共有マスの使用回数で切り替えます。空欄ならTutorial Messageを引き続き表示します。")]
        public string secondTutorialMessage = "色が変わったマスは、あと1回通過できます。";

        [Header("Frame")]
        public Color frameColor = new Color32(246, 217, 127, 255);

        [Tooltip("枠の太さ。Canvas上の単位です。480×270なら1〜2程度から調整してください。")]
        [Min(0.1f)] public float thickness = 1f;

        [Tooltip("マスの縁から枠の内側までの余白。Canvas上の単位です。")]
        [Min(0f)] public float padding = 1f;

        [Tooltip("通常は空欄で構いません。未設定なら盤面と同じCanvasの直下に枠を作ります。指定する場合は、そのCanvas内のUI用RectTransformを指定してください。")]
        public RectTransform overlayRoot;

        [Header("Pulse")]
        [Tooltip("枠の明るさをゆっくり変化させます。オフなら常時点灯します。")]
        public bool pulse = true;
        [Tooltip("点滅の1周期にかかる秒数。ゲームを一時停止しても点滅します。")]
        [Min(0.1f)] public float pulsePeriod = 1.2f;
        [Tooltip("点滅の一番暗いときの不透明度。0にすると完全に消えます。")]
        [Range(0f, 1f)] public float minimumAlpha = 0.3f;

        readonly Vector3[] worldCorners = new Vector3[4];
        readonly Image[] edges = new Image[4];
        RectTransform frame;
        CanvasGroup frameGroup;
        SeekWordsManager observedManager;
        bool showRequested;
        bool warnedInvalidPanel;
        float pulseStartedAt;

        void OnEnable()
        {
            showRequested = showOnEnable;
            pulseStartedAt = Time.unscaledTime;
            RefreshPresentation();
        }

        void OnDisable()
        {
            UnbindManager();
            HideAll();
        }

        void OnDestroy()
        {
            UnbindManager();
            HideAll();
            if (frame != null) Destroy(frame.gameObject);
        }

        void LateUpdate() => RefreshPresentation();

        void BindManager()
        {
            if (observedManager == manager) return;
            UnbindManager();
            observedManager = manager;
            if (observedManager != null) observedManager.PuzzleLoaded += HandlePuzzleLoaded;
        }

        void UnbindManager()
        {
            if (observedManager != null) observedManager.PuzzleLoaded -= HandlePuzzleLoaded;
            observedManager = null;
        }

        void HandlePuzzleLoaded(SeekWordsData data) => RefreshPresentation();

        // 説明パネルは枠の描画可否から独立させ、生成待ちでも表示します。
        bool ShouldShowTutorial()
        {
            if (!showRequested || !isActiveAndEnabled || manager == null
                || !manager.gameObject.activeInHierarchy) return false;
            SeekWordsData currentPuzzle = manager.ActivePuzzle != null ? manager.ActivePuzzle : manager.puzzle;
            if (onlyForPuzzle != null && currentPuzzle != onlyForPuzzle) return false;
            SeekWordsState state;
            int index;
            if (hideWhenUsed && TryGetTargetState(out state, out index) && state.IsUsed(index))
                return false;
            return true;
        }

        bool TryGetTargetState(out SeekWordsState state, out int index)
        {
            state = manager != null ? manager.State : null;
            index = -1;
            if (state == null || row < 1 || row > state.Rows || column < 1 || column > state.Columns)
                return false;
            index = (row - 1) * state.Columns + column - 1;
            return state.IsPlayable(index);
        }

        string MessageForCurrentUse()
        {
            SeekWordsState state;
            int index;
            if (TryGetTargetState(out state, out index) && state.IsDoubleUse(index)
                && state.UseCountAt(index) >= 1 && !string.IsNullOrWhiteSpace(secondTutorialMessage))
                return secondTutorialMessage;
            return tutorialMessage;
        }

        void RefreshPresentation()
        {
            BindManager();
            bool visible = ShouldShowTutorial();
            SetTutorialContentVisible(visible);
            if (visible) RefreshFrame();
            else HideFrame();
        }

        /// <summary>説明パネルを表示して強調を開始します。チュートリアル開始のUnityEventから呼べます。</summary>
        public void ShowHighlight()
        {
            showRequested = true;
            pulseStartedAt = Time.unscaledTime;
            if (isActiveAndEnabled) RefreshPresentation();
        }

        /// <summary>
        /// Stage Sequenceが最初の盤面を生成した直後に呼びます。
        /// Show On Enableの設定や前回の非表示状態にかかわらず、今回のステージで起動します。
        /// </summary>
        public void ShowForStage(SeekWordsManager stageManager)
        {
            if (stageManager == null) return;
            manager = stageManager;
            // 非表示で配置されたコントローラー自身も、ステージ側から起動する。
            // 親のCanvas等は勝手に有効化しない。
            enabled = true;
            gameObject.SetActive(true);
            // OnEnableが設定した表示状態を、明示的なステージ開始要求で上書きする。
            ShowHighlight();

            if (!isActiveAndEnabled)
            {
                Debug.LogWarning("SeekWords: 強調表示の親オブジェクトが無効です。CellHighlightを有効なCanvasの直下へ移動し、Tutorial Panelの外に置いてください。", this);
                return;
            }
            if (onlyForPuzzle != null && manager.ActivePuzzle != onlyForPuzzle)
            {
                Debug.LogWarning("SeekWords: Only For Puzzleがステージ最初の盤面と一致しません。Stage SequenceのPuzzlesのElement 0と同じDataを指定してください。", this);
                return;
            }
            SeekWordsState state = manager.State;
            if (state == null)
            {
                Debug.LogWarning("SeekWords: 盤面の読み込みが完了していません。Managerの設定とConsoleを確認してください。", this);
                return;
            }
            if (row < 1 || row > state.Rows || column < 1 || column > state.Columns
                || !state.IsPlayable((row - 1) * state.Columns + column - 1))
                Debug.LogWarning("SeekWords: Row / Columnが盤面の範囲外か、空き位置を指しています。囲みたい文字マスを1始まりで指定してください。", this);
            else if (!state.IsDoubleUse((row - 1) * state.Columns + column - 1)
                && !string.IsNullOrWhiteSpace(secondTutorialMessage))
                Debug.LogWarning("SeekWords: 2回目の説明文が設定されていますが、Row / Columnの対象は通常の1回マスです。共有マスの位置とDataのDouble Use Cellsを確認してください。", this);
        }

        /// <summary>
        /// 2回マスでHide When Usedがオンなら、使用回数に従って更新します。
        /// 特定の単語のOn Foundに登録されていても、1回目では終了しません。
        /// Undoで自動表示を戻せるよう、2回目も表示要求そのものは解除しません。
        /// それ以外の設定では強調を終了します。
        /// </summary>
        public void HideHighlight()
        {
            SeekWordsState state;
            int index;
            if (hideWhenUsed && TryGetTargetState(out state, out index) && state.IsDoubleUse(index))
            {
                if (isActiveAndEnabled) RefreshPresentation();
                return;
            }
            ForceHideHighlight();
        }

        /// <summary>使用回数に関係なく終了します。ステージ移動や閉じるボタン専用です。</summary>
        public void ForceHideHighlight()
        {
            showRequested = false;
            HideAll();
        }

        /// <summary>スクリプトから別のマスを指定して強調します。行・列とも1始まりです。</summary>
        public void ShowAt(int targetRow, int targetColumn)
        {
            row = targetRow;
            column = targetColumn;
            ShowHighlight();
        }

        bool TryGetTarget(out RectTransform target)
        {
            target = null;
            if (!showRequested || manager == null || !manager.isActiveAndEnabled) return false;
            if (onlyForPuzzle != null && manager.ActivePuzzle != onlyForPuzzle) return false;
            SeekWordsState state;
            int index;
            if (!TryGetTargetState(out state, out index) || (hideWhenUsed && state.IsUsed(index))) return false;
            target = manager.CellRect(index);
            return target != null && target.gameObject.activeInHierarchy;
        }

        void RefreshFrame()
        {
            RectTransform target;
            if (!TryGetTarget(out target)) { HideFrame(); return; }

            RectTransform parent = overlayRoot;
            if (parent == null)
            {
                Canvas canvas = target.GetComponentInParent<Canvas>();
                if (canvas != null) parent = canvas.transform as RectTransform;
            }
            if (parent == null || !parent.gameObject.activeInHierarchy) { HideFrame(); return; }

            EnsureFrame(parent);
            target.GetWorldCorners(worldCorners);
            Vector3 first = parent.InverseTransformPoint(worldCorners[0]);
            float minX = first.x, maxX = first.x, minY = first.y, maxY = first.y;
            for (int i = 1; i < worldCorners.Length; i++)
            {
                Vector3 point = parent.InverseTransformPoint(worldCorners[i]);
                minX = Mathf.Min(minX, point.x); maxX = Mathf.Max(maxX, point.x);
                minY = Mathf.Min(minY, point.y); maxY = Mathf.Max(maxY, point.y);
            }
            if (maxX <= minX || maxY <= minY) { HideFrame(); return; }

            float line = Mathf.Max(0.1f, thickness);
            float gap = Mathf.Max(0f, padding);
            float width = maxX - minX + 2f * (gap + line);
            float height = maxY - minY + 2f * (gap + line);
            // InverseTransformPointの原点とアンカー基準を、親のピボットにそろえます。
            frame.anchorMin = frame.anchorMax = parent.pivot;
            frame.anchoredPosition = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            frame.sizeDelta = new Vector2(width, height);

            SetEdge(edges[0], new Vector2(0, (height - line) * 0.5f), new Vector2(width, line));
            SetEdge(edges[1], new Vector2(0, -(height - line) * 0.5f), new Vector2(width, line));
            // 縦の辺を短くして角の重なりを避け、点滅時も四隅の濃さをそろえます。
            SetEdge(edges[2], new Vector2(-(width - line) * 0.5f, 0), new Vector2(line, height - 2f * line));
            SetEdge(edges[3], new Vector2((width - line) * 0.5f, 0), new Vector2(line, height - 2f * line));

            float wave = 0.5f + 0.5f * Mathf.Cos((Time.unscaledTime - pulseStartedAt)
                * 2f * Mathf.PI / Mathf.Max(0.1f, pulsePeriod));
            frameGroup.alpha = pulse ? Mathf.Lerp(Mathf.Clamp01(minimumAlpha), 1f, wave) : 1f;
            if (!frame.gameObject.activeSelf)
            {
                frame.SetAsLastSibling();
                frame.gameObject.SetActive(true);
            }
        }

        void EnsureFrame(RectTransform parent)
        {
            if (frame == null)
            {
                var obj = new GameObject("SeekWordsHighlightFrame_" + name,
                    typeof(RectTransform), typeof(CanvasGroup), typeof(LayoutElement));
                obj.layer = parent.gameObject.layer;
                frame = (RectTransform)obj.transform;
                frameGroup = obj.GetComponent<CanvasGroup>();
                frameGroup.interactable = false;
                frameGroup.blocksRaycasts = false;
                obj.GetComponent<LayoutElement>().ignoreLayout = true;
                frame.pivot = new Vector2(0.5f, 0.5f);
                frame.SetParent(parent, false);
                string[] names = { "Top", "Bottom", "Left", "Right" };
                for (int i = 0; i < edges.Length; i++)
                {
                    var edge = new GameObject(names[i], typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    edge.layer = obj.layer;
                    edge.transform.SetParent(frame, false);
                    edges[i] = edge.GetComponent<Image>();
                    edges[i].raycastTarget = false;
                    RectTransform rect = edges[i].rectTransform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                }
                obj.SetActive(false);
            }
            if (frame.parent != parent) frame.SetParent(parent, false);
            frame.localRotation = Quaternion.identity;
            frame.localScale = Vector3.one;
        }

        void SetEdge(Image edge, Vector2 position, Vector2 size)
        {
            edge.rectTransform.anchoredPosition = position;
            edge.rectTransform.sizeDelta = size;
            edge.color = frameColor;
        }

        void HideFrame()
        {
            if (frame != null && frame.gameObject.activeSelf) frame.gameObject.SetActive(false);
        }

        void HideAll()
        {
            HideFrame();
            SetTutorialContentVisible(false);
        }

        void SetTutorialContentVisible(bool visible)
        {
            if (tutorialText != null)
            {
                tutorialText.raycastTarget = false;
                if (visible)
                {
                    string message = MessageForCurrentUse();
                    if (tutorialText.text != message) tutorialText.text = message;
                }
                if (tutorialText.enabled != visible) tutorialText.enabled = visible;
            }

            if (tutorialPanel == null) return;
            // 自分自身や親を消すとLateUpdateも止まり、再表示できなくなるため防ぎます。
            if (transform.IsChildOf(tutorialPanel.transform))
            {
                if (!warnedInvalidPanel)
                {
                    Debug.LogWarning("Tutorial Panelにはこのスクリプトのオブジェクトやその親を指定できません。CellHighlightを背景Panelの外（Canvas直下など）へ移動してください。", this);
                    warnedInvalidPanel = true;
                }
                return;
            }
            warnedInvalidPanel = false;
            // 背景のImageが盤面のクリック・ドラッグを遮らないようにします。
            Image background = tutorialPanel.GetComponent<Image>();
            if (background != null) background.raycastTarget = false;
            if (tutorialPanel.activeSelf != visible) tutorialPanel.SetActive(visible);
        }
    }
}
