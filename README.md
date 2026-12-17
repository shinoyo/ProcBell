# ProcBell

指定したアプリが起動しているときだけ、設定した曜日・時刻にアラームを鳴らす Windows 用の常駐アプリです。

## ダウンロード

[GitHub Releases](https://github.com/shinoyo/ProcBell/releases/latest) から `ProcBell.exe` をダウンロードしてください。
[BOOTH](https://cre8arts.booth.pm/items/9419908) では ZIP 版も配布しています。

## 使い方

1. `ProcBell.exe` を起動します。
2. 「対象アプリ」で作業に使うアプリを登録します。
3. 「アラーム」→「追加」で、時刻・曜日・対象アプリ・音・音量を設定します。

「サウンド」で音量の調整や内蔵音の試聴ができます。手持ちの WAV・MP3 ファイルも使えます。
「設定」ではライト／ダークモードの切り替え（Windows 連動または固定）や自動起動を設定できます。

画面を閉じてもアラームは動作します。終了するには、画面左下の「終了」またはタスクトレイのアイコンを右クリックして「終了」を選びます。

## 設定ファイル

登録したアプリ・アラーム・サウンド・テーマ・音量の設定は `%APPDATA%\ProcBell\config.xml` に保存されます。

## ビルド

.NET Framework 4.8 が入った Windows で `build.bat` を実行すると、同じフォルダに `ProcBell.exe` が生成されます。

## 開発支援

[開発者にコーヒーをおごる（BOOTH）](https://cre8arts.booth.pm/items/9419908)

## ライセンス

[MIT License](LICENSE)
