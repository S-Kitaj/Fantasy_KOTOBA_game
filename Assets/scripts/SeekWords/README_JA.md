# シークワーズ：Unity導入手順

対象：Unity 6.3、uGUI、TextMeshPro、新Input System。Stage2以降で使う共通パズルです。

## 1. まず動くサンプルを作る

1. ZIPを展開し、中の `SeekWords` フォルダーをUnityプロジェクトの `Assets` に入れます。
2. Unityに戻り、コンパイルが終わるまで待ちます。`Editor` フォルダーはそのまま残してください。
3. 最初の動作確認は、新しい空のシーンで行うと設定を確認しやすくなります。
4. 上のメニューで `Tools > Seek Words > Create Demo Panel` を押します。
5. `SeekWordsCanvas`、その下の `SeekWordsPanel`、必要に応じて `EventSystem` が作られます。
6. `SeekWordsPanel` を選択し、`Seek Words Manager > Font Asset` に、今使っている日本語のTMP Font Assetを入れます。`.ttf` ではなくTMP用の `.asset` です。
7. シーンを保存してからPlayします。

作成メニューは編集時だけ使います。Play中は作成できません。既存のCanvasまたはその子をHierarchyで選んでからメニューを実行すると、そのCanvasの下にパネルが作られます。既存のEventSystemの設定は変更しません。

4×4のマスはPlay時に生成されます。編集時のBoardGridが空なのは正常です。背景画像はサンプルに含まれていません。

TextMeshPro Essentialsが未導入なら、`Window > TextMeshPro > Import TMP Essential Resources` を実行してください。

## 2. 実装した操作

| 操作・状態 | 動作 |
| --- | --- |
| 左ボタンを押す | 選択を開始 |
| 押したままドラッグ | 隣のマスを順につなぐ |
| 上下左右への移動 | 選択できる |
| 斜め・マスの飛び越し | 選択できない |
| 直前のマスへ戻る | 最後の1文字を取り消す |
| 選択中の同じマスへ再訪 | 直前への戻り以外は選択できない |
| ボタンを離す | ヒントの正解単語と一致するか判定 |
| 正解 | マスを使用済みにし、線を残す |
| 不正解 | 今回の選択だけ解除する |
| 戻す | 最後に確定した単語を取り消し、そのマスを解放する |
| 最初から | 現在の盤面で確定した単語をすべて取り消す |
| 全単語発見 | 次へボタンを表示する |
| 次へ | 盤面のクリアを確定する |

文字は消えず、位置も変わりません。盤面の外でボタンを離しても、そこまでに選んだ文字で判定します。マスを飛び越した場合は自動補完しないため、マスを順に通ってください。

ひらがな・カタカナ、大きい「つ」・小さい「っ」は区別します。盤面と正解で同じ表記にしてください。残った文字の最終語、ヒント追加、途中保存はこの版には含まれていません。

## 3. 作られるオブジェクト

| 親 | オブジェクト | 役割・主要コンポーネント |
| --- | --- | --- |
| シーン | SeekWordsCanvas | Canvas / CanvasScaler / GraphicRaycaster |
| Canvas | SeekWordsPanel | Image / SeekWordsManager。パネルの位置と背景 |
| SeekWordsPanel | BoardGrid | RectTransform / GridLayoutGroup。文字マスの配置 |
| SeekWordsPanel | CellTemplate | Image / SeekWordsCell。非表示の文字マスのひな形 |
| CellTemplate | LetterText | TextMeshProUGUI。1文字の表示 |
| SeekWordsPanel | TitleText / InstructionText | タイトルと操作説明 |
| SeekWordsPanel | SelectedWordText | 選択中の単語・発見数 |
| SeekWordsPanel | CluesText | ヒントと文字数。解けた項目には単語を表示 |
| SeekWordsPanel | FeedbackText | 正解・取り消しなどのメッセージ |
| SeekWordsPanel | UndoButton / ResetButton / ContinueButton | 戻す・最初から・次へ |
| BoardGrid（Play時） | Cell_0以降 | 問題に合わせて生成される文字マス |
| BoardGrid（Play時） | PathLines | Canvas上の線。Raycast Targetは無効 |

各ボタンのクリック処理はManagerが実行時に登録します。InspectorのOn Clickへ同じ処理を追加する必要はありません。

## 4. EventSystemの確認

新Input SystemでuGUIを操作するため、シーンに有効な `EventSystem` と `Input System UI Input Module` が必要です。

既存のEventSystemを使う場合は、旧 `Standalone Input Module` を新しいモジュールへ置き換えてください。`Input System UI Input Module` の `Actions Asset` と `Point`、`Left Click` が設定されていることも確認します。通常はDefaultInputActionsで動きます。シーン内の有効なEventSystemは1つにします。

Canvasには `Graphic Raycaster` が必要です。世界の背景や装飾のImage、TMPテキストは `Raycast Target` を切り、文字マスのImageは有効にしてください。サンプルの文字マス・線・テキストは設定済みです。

公式資料：
- https://docs.unity3d.com/Packages/com.unity.inputsystem@1.16/manual/UISupport.html
- https://docs.unity3d.com/Packages/com.unity.ugui@2.0/api/UnityEngine.EventSystems.IDragHandler.html
- https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/script-GridLayoutGroup.html

## 5. 問題の作成

Projectの空いている場所で右クリックし、`Create > Word Puzzle > Seek Words Data` を選びます。名前は `Stage2_01` などにします。

`Rows` は1要素が1行です。上から順に入力し、各行の文字数をそろえます。各行の途中に空白・改行・区切り記号を入れないでください。

`Words` は探す単語の一覧です。各要素の `Answer` に正解の単語、`Clue` にプレイヤーに見せるヒントを入力します。未発見の単語の答えは画面に表示されません。文字数は自動で表示します。

作ったDataを `SeekWordsPanel > Seek Words Manager > Puzzle` に入れると、その盤面で始まります。行数と列数はDataから決まり、文字マスの大きさはBoardGridに収まるよう計算されます。

サンプルデータは `Assets/SeekWords/Generated/SeekWords_Demo.asset` に作成されます。動作確認用の6語の例題です。海を最初に作る順序は本番用の盤面で設定します。

最初に海だけを作る簡単な盤面の例：

| 項目 | 設定 |
| --- | --- |
| Rowsの要素数 | 1 |
| Rows / Element 0 | うみ |
| Wordsの要素数 | 1 |
| Words / Element 0 / Answer | うみ |
| Words / Element 0 / Clue | どこまでも広がる塩水の世界 |

これは導入用の2マス盤面です。その後の盤面で曲がる経路を教えると、操作を段階的に覚えられます。

正解判定は単語とルールで行います。決め打ちの正解経路との一致は要求しません。同じ単語を別経路で見つけ、他の単語の道をふさいだ場合は「戻す」で経路を選び直します。問題を作る際は、すべての単語がマスを共有せず解けるか確認してください。

## 6. 世界のImageをフェードで出す

例として「うみ」を解いたらOceanImageを表示します。

1. 海のUI Imageを用意し、名前を `OceanImage` にします。SeekWordsPanelの外、世界表示用の領域へ置きます。
2. Imageに海のSpriteを設定します。GameObjectを有効、ImageのColorのAlphaを1にしておきます。
3. `SeekWordsRevealEffect` を付けます。CanvasGroupも自動で付きます。
4. `Start Hidden` を有効にし、`Fade Duration` を1.5にします。Play開始時にCanvasGroupのAlphaが0になり、画像が隠れます。
5. `SeekWordsPanel > Seek Words Manager > Word Effects` の要素を1つ追加します。
6. その `Answer` に `うみ` を入力します。
7. `On Found` の「＋」を押し、OceanImageをドラッグします。関数は `SeekWordsRevealEffect > Reveal()` を選びます。
8. `On Undone` も同じ画像を登録し、`SeekWordsRevealEffect > HideImmediately()` を選びます。

正解するとフェードインし、取り消すとフェードを停止して隠れます。既存のフェード用スクリプトを使う場合は、代わりにその公開メソッドを登録できます。

このフェードはUI Image用です。CanvasGroupの親も有効である必要があります。SpriteRendererの画像にはCanvasGroupの透明度は作用しません。

同じ盤面で発見順は自由です。「海→砂浜」の順序を保証する場合は、次の手順で盤面を分けてください。

## 7. Stage2で盤面を順に進める

1. `Stage2_01`（海を作る盤面）、`Stage2_02`（海辺の要素を増やす盤面）など、Dataを作ります。
2. SeekWordsPanelに `SeekWordsStageSequence` を追加します。
3. `Manager` に同じオブジェクトのSeekWordsManagerを入れます。
4. `Puzzles` の要素数を設定し、Element 0から順にDataを入れます。
5. 最後の盤面のクリア後に行う処理を `On Stage Completed` に登録します。

各盤面の全単語を見つけて「次へ」を押すと次の盤面へ進みます。前の盤面で生成した世界はそのまま残ります。「最初から」で戻る範囲は現在の盤面だけです。

複数盤面の場合、ステージ終了処理はSequenceの `On Stage Completed` へ登録します。単一盤面の場合はManagerの `On Board Confirmed` を使います。`On Board Solved` は全単語発見直後の演出用で、この時点ではまだ取り消しできます。

この版にはマップの解放状態・自動保存・シーン名の設定は含めていません。終了イベントから、既存のステージ終了処理へ接続する形です。

## 8. 今のStage2へ置く

初めの動作確認ができたら、Stage2のCanvasを選択して `Create Demo Panel` を実行します。以前の並べ替え操作パネルと旧パズルを開始するManagerは、Stage2では停止させます。背景・主人公など世界の表示用オブジェクトは表示します。

生成直後の配置は480×270のCanvasを基準にした、右側の試作パネルです。既存のCanvasScalerの設定は自動で変更しません。使っているCanvasが480×270以外の基準なら、パネルの位置と大きさを調整してください。

`SeekWordsPanel` のRectTransformで全体の位置とサイズを調整します。内部のBoardGrid、CluesText、ボタンはそれぞれ独立して配置を調整できます。パネルのWidth/Heightだけを変えても内部が比例して伸びるわけではありません。全体を同じ比率で変える必要があるときは、Canvasの基準をそろえてから調整してください。

世界の景色を広く見せるために、盤面を4×4程度から始め、既存のレイアウトに合わせて右側または下側へ置きます。クリア演出中もパズルパネルは表示されます。

色はManagerの `Normal Color`（未使用）、`Selected Color`（選択中）、`Used Color`（確定済み）、`Letter Color`（文字）、線のColorを、ゲームで使っている4色に合わせて設定します。パネル背景はSeekWordsPanelのImage、ヒントやボタンの文字色は各TMPのColorです。厳密に4色にする場合はAlphaを1にし、半透明の色混合を避けます。

盤面の線が文字に重なる場合はLine Widthを細くするか、線のAlphaを下げます。4色を厳密に守る場合はAlphaを変えず、Line Widthを調整してください。

## 9. Prefab化

配置が決まったらSeekWordsPanelをProjectへドラッグし、Prefabにします。非表示のCellTemplateと各UI参照も一緒に保存されます。

Stage3以降は同じPrefabをCanvasへ置き、PuzzleまたはStageSequenceのPuzzlesを変更します。背景・キャラクター画像とWord Effectsは各シーンで設定します。シーン内の画像へ接続するイベントは、そのシーンのPrefabインスタンスで登録してください。

## 10. 確認すること

Playして、横につながる、縦につながる、途中で曲がれる、斜めには進めない、直前へ戻ると1文字減る、確定済みマスは別単語に使えない、「戻す」で使えるようになる、全単語発見で「次へ」が出ることを確認します。

`Tools > Seek Words > Run Rule Checks` はUIから独立した判定クラスのチェックです。斜め・行の端・飛び越し・共有禁止・取り消し・リセットなどを検証し、成功するとConsoleへ結果を出します。ドラッグ操作や描画はGameビューでも確認してください。

| 症状 | 確認する場所 |
| --- | --- |
| Toolsメニューが出ない | Editorフォルダー、Consoleのコンパイルエラー |
| 文字が四角になる | ManagerのFont Asset、日本語グリフの収録 |
| Play前にマスが見えない | マスはPlay時に生成される |
| クリック・ドラッグが反応しない | EventSystem / Input System UI Input Module / Graphic Raycaster / 前面のImageのRaycast Target / CanvasGroupのBlocks Raycasts |
| 一部のマスへ進めない | 斜め、飛び越し、すでに確定したマスではないか |
| 単語が正解にならない | 盤面とAnswerの表記、小さい文字、選択の向き |
| パネルが重なる | Stage2の旧パズルUI、重複して作ったSeekWordsPanel |
| ヒントがはみ出す | CluesTextのHeight、Font Size、ヒントの長さ・個数 |
| 海が出ない | UI Imageか、On Foundの設定、親の表示状態 |
| 次へを押しても画面が変わらない | SequenceのPuzzles、または終了イベントの登録 |

## 実装の中心

上下左右だけの隣接は、行と列の差の合計が1かどうかで判定しています。

```csharp
int rowDistance = Math.Abs(a / Columns - b / Columns);
int columnDistance = Math.Abs(a % Columns - b % Columns);
return rowDistance + columnDistance == 1;
```

斜めは行の差1＋列の差1＝2になるため通りません。上下左右への移動は1になるため通ります。

この環境ではUnity本体のコンパイル・再生は実行していません。サンプル盤面については独立した探索で、上下左右だけの経路で全単語がマスを共有せず解けることを確認しています。
