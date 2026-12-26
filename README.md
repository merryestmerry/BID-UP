# BID UP!

**欲しいのは最後の宝石だけ。<br>
では、目の前の黄金便座にいくらまで入札する？**

所持金はあなたが1,000万円、伯爵が2,000万円。最後の「幻の宝石」を手に入れるため、最初の5品でライバルに散財させる、1人用の競売ゲームです。

![黄金便座を前に、伯爵の反応を見ながら上乗せ額を選ぶ通常競売](Docs/Screenshots/golden-toilet.jpg)

**第2回1DayGameJam** ｜ 2026年12月23日・個人制作・1日 ｜ Unity 6000.3.28f1 / C# / Windows

山本が企画・ゲームデザイン・制作指揮・試遊を担当。ChatGPTがプログラム実装を支援し、Geminiが画像を制作しました。事前に整備した開発基盤を使用し、提出後に文言とクレジットを調整しました。

[起動手順](#起動手順) ・ [実装とテスト](#実装とテスト) ・ [技術解説（攻略情報あり）](Docs/Auction.md) ・ [第三者の権利表示](THIRD_PARTY_NOTICES.md)

## お題「余計なことをした」と遊び方

**もう一度だけ値を上げるか、ここで降りるか。** マウスで10・30・50万円を上乗せします。伯爵が応じれば、さらに高い値段で買わせるチャンス。ところが、伯爵が先に降りた瞬間、あなたがその品の代金を支払います。あの一手が余計だったと気づくのは、入札を取り消せなくなった後です。

商品にカーソルを重ねると説明を読めます。伯爵の表情、台詞、返事までの間が引き際のヒントです。競売中はEscでポーズ・再開できます。

![幻の宝石の最終競売。残金と精神力を見比べて入札する](Docs/Screenshots/final-auction.jpg)

**6品目は、今度こそ自分が落札する番。** 入札で相手の精神力を削ります。大きく上乗せすると自分にも反動があり、相手の大入札の直後に小入札を返すとカウンターになります。

## 実装とテスト

| 注目点 | コードの読み方 |
|---|---|
| 伯爵の引き際 | [NormalAuction.cs](Assets/_Project/Scripts/NormalAuction.cs) で商品ごとの好み、出品時に一度だけ決める評価のばらつき、感情、残金から上限を計算。上限を隠し、[AuctionFlow.cs](Assets/_Project/Scripts/AuctionFlow.cs) で返事の間や表情を見せます。 |
| 判定と演出の分離 | [AuctionRun.cs](Assets/_Project/Scripts/AuctionRun.cs) が入札を通常・最終の各クラスへ渡します。3クラスはUnityに依存せず、画面側は決まった結果を攻撃・反動・応札の順に描画します。 |
| 最終競売 | [FinalAuction.cs](Assets/_Project/Scripts/FinalAuction.cs) の CanBid と Damage から、資金と反動による制限、大入札を逆手に取る条件を追えます。 |
| 買い物の記憶 | [AuctionEnding.cs](Assets/_Project/Scripts/AuctionEnding.cs) が誤落札履歴を読み、商品画像を落札順にスチルへ重ねます。 |
| 事前に用意した基盤 | [改修したテンプレート](Assets/Merrys/JamTemplate/Editor/JamChecks.cs) でシーン検査とビルドを実行。[自作音声ツール](Assets/Merrys/AudioTools/Editor/AudioToolsWindow.cs) でグループを試聴し、[AuctionAudio.cs](Assets/_Project/Scripts/AuctionAudio.cs) から演出別に再生します。 |

Unityのセットアップ後、WindowsのPowerShellでリポジトリ直下から [Tests/Run.ps1](Tests/Run.ps1) を実行します。Unity付属のMonoを使うため、Editorを起動せずに判定を比較できます。

```powershell
./Tests/Run.ps1
```

Unityの場所が異なる場合は `-Editor` に Unity.exe のあるフォルダを指定してください。成功時は境界条件など68件、比較用コードとの回帰試験10,000回の一致、通し試験10,000回の通過が順に表示されます。[試験の条件と結果](Docs/Auction.md)には乱択方針と検証の限界も記載しています。

## 起動手順

![BID UP! のタイトル画面。STARTで開始、AUDIOで音量調整](Docs/Screenshots/title.jpg)

1. Unity Hubで **6000.3.28f1** を用意。試遊はWindows Editorで可能。ビルドにはWindows Standalone x86_64（Mono）のサポートが必要です。
2. `git clone https://github.com/merryestmerry/BID-UP.git` で取得し、Assets・Packages・ProjectSettingsが揃ったルートをHubのAdd from diskから開きます。
3. 初回はネット接続して公式パッケージの復元とインポートを待ちます。バージョンはPackagesのmanifestとlockを参照。URP、Input System、uGUI（TextMeshProを含む）などは自動復元。UniTask 2.5.11は同梱済み。TMP Essentialsの再インポートやテンプレートの再生成は不要です。
4. **Assets/_Project/Scenes/Title.unity** を開き、Gameビューを16:9にしてPlay。編集時の「GAME TITLE」は仮表示で、再生時に正式ロゴに切り替わります。日本語と決定音を確認し、STARTを押します。BGMと木槌の無音は仕様です。
5. 必要なら再生を止め、Jam → Validate Templateでシーン構成を確認。Jam → Build WindowsでBuilds/Windowsの日時別フォルダへ出力します。検証出力を配布する前に[権利表示](THIRD_PARTY_NOTICES.md)を確認してください。

## 完成版と公開版の違い

通常競売・最終競売・精算のロジックは共通です。提出後の版を基に、音源の再配布制限に対応し、試聴用サンプルと単体配布用の資料を省きました。既定フォントはNoto Sans JP。試遊用の設定保存先は完成版から分離しています。

完成版の紙吹雪に使用したDOTweenは取得経路と同梱条件を確定できず除外しました。ここでは同じ時間軸でコルーチンが動くため **導入不要** です。元のAPIを調べる場合のみ、[公式サイト](https://dotween.demigiant.com/download.php)で通常版（元DLLの識別情報は1.3.030、必須版指定なし）の提供状況と条件を確認し、別の作業コピーへインポートしてください。Tools → Demigiant → DOTween Utility Panel → Setup DOTweenを実行。DOVirtual.FloatはCoreのみで追加モジュール不要です。Consoleのコンパイルと誤落札時の紙吹雪を確認してください。導入だけでは本版の演出実装は変わりません。

<details>
<summary>任意で音源を追加する手順と完成版の楽曲クレジット</summary>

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

</details>

## 制作体制とAIの役割

- **山本**　企画立案・採用、ゲームデザイン、仕様決定、制作指揮、AIへの指示と役割分担、事前に整備したテンプレートと自作音声管理ツールの活用、選曲、試遊、品質管理、改善判断、提出。
- **ChatGPT**　企画・仕様設計の支援、競売ロジックの検討、シミュレーション、プログラム実装、Unity統合、動作検証、コードレビュー。
- **Gemini**　ビジュアルデザイン、会場、伯爵、商品、UI、イベントスチル、ロゴの制作。

## ライセンスとクレジット

効果音ラボのSE11点を使用。作品コードに一括のオープンソースライセンスは設定していません。素材・ライブラリごとの条件は[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)を参照してください。
