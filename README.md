# Y動画保存君

[yt-dlp](https://github.com/yt-dlp/yt-dlp) を使って動画・音声を保存する、Windows 用の軽量 GUI（exe 約 20 KB）。

## 機能

- 形式: mp4（動画） / mp3 / wav / m4a / flac / opus（音声）
- 画質（mp4）: 最高 / 2160p / 1440p / 1080p / 720p / 480p / 360p（初期値 1080p）
- 音声ビットレート（mp3 / m4a / opus）: 320 / 256 / 192 / 128 / 96 kbps（初期値 192 kbps）
- プレイリスト全体の保存、ファイル名への連番付与（`00001_タイトル.mp4`）
- 起動時に yt-dlp / ffmpeg / deno が無ければ winget で自動インストール

## 使い方

1. [Releases](../../releases) から exe をダウンロードして起動
2. URL を貼り付け、形式・保存先を選んで「ダウンロード」

## 動作環境

- Windows 10 / 11（.NET Framework 4.8。Windows 標準搭載）
- winget（自動インストールに使用。無い場合は yt-dlp.exe / ffmpeg.exe を exe と同じフォルダに置く）

## ビルド

`build.cmd` を実行。Windows 標準の C# コンパイラを使うため SDK は不要。
出力名のバージョンは `YtExtractor.cs` の `AssemblyVersion` から取得。

## 注意

ダウンロードは、権利者の許可がある動画、または利用規約で認められた範囲でのみ行ってください。
本ソフトは YouTube および Google とは無関係です。
