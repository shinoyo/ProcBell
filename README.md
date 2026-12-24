# ProcBell

指定したアプリが起動しているときだけ、設定した曜日・時刻にアラームを鳴らす Windows 用の常駐アプリです。

<img src="docs/screenshot.png" alt="ProcBell の画面" width="720">

## 主な特徴

- **インストール不要の単体 EXE**: Windows 10 / 11（.NET Framework 4.8）でそのまま動作
- **柔軟な条件設定**: 曜日・時刻の繰り返し、アラームごとの複数アプリ指定、時間指定の一時停止
- **サウンドとループ再生**: 内蔵音 3 種＋WAV・MP3 に対応、1回再生／ループ再生を選択可能
- **作業を妨げない通知カード**: フォーカスを奪わず表示、表示モニター・位置・表示時間を設定可能
- **外観と自動起動**: ライト／ダークモード（Windows 連動）および Windows 起動時の自動起動に対応

## ダウンロード

[GitHub Releases](https://github.com/shinoyo/ProcBell/releases/latest) から `ProcBell.exe` をダウンロードしてください。
[BOOTH](https://cre8arts.booth.pm/items/9419908) では ZIP 版も配布しています。

## 使い方

1. `ProcBell.exe` を起動します。
2. **「対象アプリ」** で監視したいアプリを登録します。
3. **「アラーム」** の右上にある「＋」から、時刻・曜日・サウンドなどを設定します。

ウィンドウを閉じてもタスクトレイに常駐して動作します。一時停止・アラームの停止・終了はトレイアイコンの右クリックメニューから行えます（終了は画面左下からもできます）。

## 設定ファイル

登録したアプリ・アラーム・サウンド・テーマ・音量の設定は `%APPDATA%\ProcBell\config.xml` に保存されます。

### バックアップと復元

1. トレイのアイコンを右クリックし、「終了」を選びます。
2. `Windows` + `R` を押し、`%APPDATA%\ProcBell` と入力して Enter を押します。
3. バックアップするには、`config.xml` を別のフォルダーにコピーします。復元するには、保存しておいた `config.xml` を元のフォルダーに戻してから ProcBell を起動します。

追加した WAV・MP3 は保存場所だけが記録されます。音声ファイルも別途保管してください。

## ビルド

.NET Framework 4.8 が入った Windows で `build.bat` を実行すると、同じフォルダーに `ProcBell.exe` が生成されます。

## 不具合報告・要望

不具合の報告や機能のご要望は [GitHub Issues](https://github.com/shinoyo/ProcBell/issues/new/choose) からお知らせください。

不具合を報告いただく際は、わかる範囲で以下の情報を添えていただけると助かります。

- ProcBell のバージョン（「設定」画面の下部に表示されています）
- Windows のバージョン（Windows 10 / 11 など）
- 起きている現象と再現手順（マルチモニター構成や使用している音源の形式など）

GitHub アカウントをお持ちでない場合は、[Discord サーバー](https://discord.com/invite/zj7gRDsCHJ)からもご連絡いただけます。

## 開発支援

[開発者にコーヒーをおごる（BOOTH）](https://cre8arts.booth.pm/items/9419908)

## ライセンス

[MIT License](LICENSE)
