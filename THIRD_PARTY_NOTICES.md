# BID UP! の第三者権利表示

このリポジトリはゲームの閲覧・試遊を目的とします。作品全体をMIT等で再利用できるという許諾はありません。以下の個別ライセンスの権利を制限するものでもありません。

## 同梱物

- **UniTask 2.5.11**　Copyright (c) 2019 Yoshifumi Kawai / Cysharp, Inc.　[MIT全文](UniTask-LICENSE.txt) ／ [上流](https://github.com/Cysharp/UniTask)。Assets/Plugins/UniTaskに収録。未使用の外部連携は除外。
- **Noto Sans JP Medium**　Copyright 2014-2021 Adobe (http://www.adobe.com/), with Reserved Font Name 'Source'. [同梱の著作権表示とSIL Open Font License 1.1全文](Assets/ThirdParty/NotoSansJP/OFL.txt) ／ [配布元](https://fonts.google.com/noto/specimen/Noto+Sans+JP)。フォントとそこから生成したSDFのフォント部分に適用。フォント単独の販売不可。変更時は予約名の条件に注意。
- **Unity uGUI 2.0.0 / TextMeshPro Essential Resources**　uGUI Copyright © 2015-2020 Unity Technologies ApS. [配布元の表示](Licenses/uGUI-LICENSE.md) ／ [Unity Companion License v1.4 全文](Licenses/Unity-Companion-License.txt) ／ [公式](https://unity.com/legal/licenses/unity-companion-license)。Unity向けにシェーダー、禁則、スタイル、既定設定を使用。設定を本作用に変更。Unityの有効なライセンスに基づき本ゲームと合わせて利用してください。
- **[効果音ラボ](https://soundeffect-lab.info/)**　[利用規約](https://soundeffect-lab.info/agreement/) ／ [FAQのGitHubに関する回答](https://soundeffect-lab.info/faq/)。本ゲームを動かすためAssets/_Project/Audio/SEにMP3を11点収録。決定ボタンを押す23・29・9、金額表示、ラッパのファンファーレ、試合開始のゴング、剣の素振り3・2・1、剣で打ち合う2、打撃3。音源集や音声ツールの配布素材として再配布しないでください。別の作品には公式サイトから入手してください。
- **画像28点**　山本の指示によるGemini生成画像。会場1、伯爵5、商品6、UI10、スチル5、ロゴ1。第三者のゲーム画面やイラストを入力して加工したものではありません。素材集としての許諾はありません。
- ゲームジャム基盤は提供を受けたテンプレートを山本が改修したものです。本作への利用・改変と作品ソースの公開許可を得ています。テンプレート単体の再配布許諾は含みません。

## 別途復元されるもの

Unity本体・公式パッケージはUnityおよび各配布元の条件に従います。[依存関係](Packages/packages-lock.json)と各パッケージのLICENSE・Third Party Noticesを参照してください。完成版の楽曲4曲・木槌・DOTweenは同梱していません。[出典と差異](README.md)を参照してください。

## 将来ビルドを配布する前に

1. 出力先の実行ファイルと並ぶ場所にNoticesフォルダを作り、本書とREADME、UniTask-LICENSE.txt、Licenses内の2文書、Assets/ThirdParty/NotoSansJP/OFL.txtを元の相対配置でコピーします。通常ビルドには自動で入りません。
2. 実際の対象プラットフォームで採用されたUnity・各パッケージのライセンスと第三者表示（CinemachineのClipper等）をそのバージョンから確認し、必要なものを追加します。任意導入音源の権利・表示、実行物内の個人パス、デバッグ情報も点検します。
3. 配布物を別フォルダに展開し、表示文書を読めることとゲーム起動を確認します。本書だけで配布条件の確認は完了しません。
