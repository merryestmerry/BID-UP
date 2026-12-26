# BID UP!

欲しいのは最後の宝石だけ。では、目の前の黄金便座にいくらまで入札する？

第2回1DayGameJam（2026年12月23日・個人制作、制作期間1日）のお題「余計なことをした」から生まれた、マウスで遊ぶ競売ゲームです。事前に用意した開発基盤を使い、提出後に文言とクレジットを整えました。ここでは音源の一部を外した閲覧・試遊用のUnityプロジェクトを提供します。

## 遊び方

在野の科学者であるあなたの全財産は1,000万円。ゴールドマン伯爵は2,000万円を持っています。

1. STARTで開幕。最初の5品では10・30・50万円ずつ値を上げ、伯爵が降りる直前に自分から降りましょう。商品にカーソルを重ねると説明を読めます。表情、返事までの間、台詞が判断材料です。
2. 伯爵が先に降りると自分が支払います。余計な買い物は最後まで記録されます。
3. 幻の宝石では目的が逆転。今度は自分が落札してください。入札で相手の精神力を削ります。大きく張れば自分にも反動があり、大の直後の小はカウンターです。残金にも注意。
4. 競売中はEscでポーズ・再開。タイトルのAUDIOから音量を調整できます。

## 初回起動（Windows）

1. Unity Hubで **6000.3.28f1** を用意。試遊はWindows Editorで可能。ビルドにはWindows Standalone x86_64（Mono）のサポートが必要です。
2. Gitでこのリポジトリをクローンし、Assets・Packages・ProjectSettingsが揃ったルートをHubのAdd from diskから開きます。PR確認中は先に `git switch feature/public-project` で本体のあるブランチを選びます。
3. 初回はネット接続して公式パッケージの復元とインポートを待ちます。バージョンはPackagesのmanifestとlockを参照。URP、Input System、uGUI（TextMeshProを含む）などは自動復元。UniTask 2.5.11は同梱済み。TMP Essentialsの再インポートやテンプレートの再生成は不要です。
4. **Assets/_Project/Scenes/Title.unity** を開き、Gameビューを16:9にしてPlay。編集時の「GAME TITLE」は仮表示で、再生時に正式ロゴに切り替わります。日本語と決定音を確認し、STARTを押します。BGMと木槌の無音は仕様です。
5. 必要なら再生を止め、Jam → Validate Templateでシーン構成を確認。Jam → Build WindowsでBuilds/Windowsの日時別フォルダへ出力します。検証出力を配布する前に[権利表示](THIRD_PARTY_NOTICES.md)を確認してください。

### 完成版との差

通常競売・最終競売・精算のロジックは共通です。提出後の版を基に、音源の再配布制限に対応し、試聴用サンプルと単体配布用の資料を省きました。既定フォントはNoto Sans JP。試遊用の設定保存先は完成版から分離しています。

完成版の紙吹雪に使用したDOTweenは取得経路と同梱条件を確定できず除外しました。ここでは同じ時間軸でコルーチンが動くため **導入不要** です。元のAPIを調べる場合のみ、[公式サイト](https://dotween.demigiant.com/download.php)で通常版（元DLLの識別情報は1.3.030、必須版指定なし）の提供状況と条件を確認し、別の作業コピーへインポートしてください。Tools → Demigiant → DOTween Utility Panel → Setup DOTweenを実行。DOVirtual.FloatはCoreのみで追加モジュール不要です。Consoleのコンパイルと誤落札時の紙吹雪を確認してください。導入だけでは本版の演出実装は変わりません。

## 音声を自分で設定する場合

完成版での使用先です。配布ページで利用条件を確認してください。未入手のまま全編遊べます。

|使用先|完成版の素材と制作者|
|---|---|
|タイトル・OP・勝利ED・勝利リザルト|[胡散臭いキャラのご登場曲（shady）](https://booth.pm/ja/items/6433094) ／ ねむいぬ|
|通常競売|[Second Dealing](https://booth.pm/ja/items/6501685) ／ みんなの創作支援サイトＴスタ（たつろー）、OGG loop版|
|最終競売|コンティニュー？ ／ [どらいち](https://www.youtube.com/channel/UCurPccxRqopg3hTXsrgzNLw)（[作者動画候補](https://www.youtube.com/watch?v=IlhubdM3KAg)、配布元との同一性は未確認）|
|敗北ED・敗北リザルト|[Spooky Kooky Dog](https://booth.pm/ja/items/7678045) ／ zippy|
|決着の木槌|[Gavel Hammer court](https://pixabay.com/sound-effects/film-special-effects-gavel-hammer-court-79689/) ／ slowscope (Freesound) via Pixabay・freesound_community、一打分の抜粋|

1. 利用可能な音源を自分で用意し、Assets/LocalAudio に置きます（Git除外）。木槌には短い一打を用意してください。
2. Tools → Yamamoto → BGM・SE 調整 → 登録済みグループを編集。用途名に対応するBGMまたはSE 04 Hammerにクリップを追加し、専用Sceneで試聴して音量を保存します。ループにはloop版1件だけを使います。
3. Jam → Auction → Audio Settingsで上表の8つのBGM欄とHammerを確認。既存のグループは割り当て済みです。別グループを作った場合は対応欄に指定します。個人用の設定変更や音源はコミットしないでください。

## コードの読み方

- [Assets/_Project/Scripts](Assets/_Project/Scripts) に競売本体。Unityに依存しない3クラスで入札と精算を行い、画面側で返答の間や表情を演出します。敗北時の研究室は実際の落札履歴から合成します。[仕組みと検証方法](Docs/Auction.md)には攻略上のネタバレがあります。
- Assets/Merrys にゲームジャム用基盤と汎用BGM・SE管理ツール。Assets/_Project/Resources に画像と演出別音声設定、ScenesにTitle、Game、Resultを収録。
- [Tests](Tests) はUnityのビルド対象外。WindowsのPowerShellでルートから `./Tests/Run.ps1` を実行。Editorの場所が異なる場合は -Editor にEditorフォルダを指定します。Unity付属Monoで境界条件68件・回帰比較10,000回・通し試験10,000回を実行し、失敗時は停止します。

## 制作体制

- **山本**　企画立案・採用、ゲームデザイン、仕様決定、制作指揮、AIへの指示と役割分担、事前に整備したテンプレートと自作音声管理ツールの活用、選曲、試遊、品質管理、改善判断、提出。
- **ChatGPT**　企画・仕様設計の支援、競売ロジックの検討、シミュレーション、プログラム実装、Unity統合、動作検証、コードレビュー。
- **Gemini**　ビジュアルデザイン、会場、伯爵、商品、UI、イベントスチル、ロゴの制作。

効果音ラボのSE11点を使用。作品コードに一括のオープンソースライセンスは設定していません。素材・ライブラリごとの条件は[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)を参照してください。
