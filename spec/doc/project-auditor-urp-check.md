# Project Auditor で URP 設定を点検する

対象は UnityFoundation を開いた Unity 6.6（6000.6.11f1）です。URP はゲーム画面を描く仕組みです。Project Auditor を使うと、画質や描画負荷に影響しそうな設定をまとめて調べられます。

## 点検を始める

1. 再生を止めた状態で、上部メニューの **Window > Analysis > Project Auditor** を開きます。
2. 初回に **Install Rules** が表示されたら選び、規則のインストールが完了するまで待ちます。
3. 前回の結果が残っている場合は **New Analysis** を選びます。**Project Areas** に **Project** を含め、**Platform** で点検したい対象を確認して **Start Analysis** を押します。
4. 分析が終わったら、概要から **Project Settings** の指摘を開きます。Unity 6.6 には URP Settings Analyzer が含まれています。公式マニュアルでは専用の起動ボタン名や、URP の指摘だけを表示する絞り込み名までは確認できていません。項目名や詳細に URP、Renderer、Quality Level などが出ている行を探します。

## 結果を読む

- 概要では重要度別の件数が見られます。**Top Ten Issues** の項目から、優先度の高い指摘の詳細へ移動できます。
- **Project Settings** の一覧で行を選び、右側の説明、対象の設定、Unity が示す修正案を読みます。Quality Level（画質の段階）が複数ある場合は、どの段階の設定かも記録します。
- 指摘が 0 件でも、使っているシーンの画質や実機の描画負荷は別途確認します。

## 設定を見直す

表示される指摘はプロジェクトや対象機器によって変わります。次の例を目安に、担当者と変更の影響を確認してください。

| 見直す項目 | 確認すること |
| --- | --- |
| 画質の段階ごとの URP Asset | **Edit > Project Settings > Quality** で、意図した描画設定が画質の段階に割り当てられているか確認します。共通の割り当ては **Graphics** で確認します。 |
| Depth Texture や Opaque Texture | 水面や画面効果などが使っていることがあります。追加の描画やコピーが負荷になっている場合は、使っている機能を調べてから無効化を検討します。 |
| 影の距離や解像度、MSAA（輪郭のギザギザを抑える設定） | 画質を上げるほど負荷が増えることがあります。一度に一つずつ変更し、同じシーンを対象機器で比べます。 |

**Quick Fix** が表示される項目もあります。変更前にどの設定が変わるかを確認し、変更後に同じ条件で点検し直してください。

## 結果を記録する

点検を行った Actio タスクに、実施日、Unity のバージョン、対象 Platform と Quality Level、指摘名と重要度、対応内容または保留理由を書きます。設定変更を PR にした場合は、PR にも点検結果と実機確認の結果を記載します。報告書が必要な場合は Project Auditor の保存操作で `.projectauditor` ファイルを出力してタスクに添付します。

- [Unity 6.6 の変更点](https://docs.unity.com/ja-jp/engine/6000.6/manual/whats-new/unity66#urp-support-in-project-auditor)
- [Project Auditor で分析を実行する](https://docs.unity.com/en-us/engine/6000.6/manual/analysis/project-auditor/analyze-project)
- [Project Settings の結果画面](https://docs.unity.com/en-us/engine/6000.6/manual/analysis/project-auditor/window/project-view-reference)
