# Windows版 (DirectX 12) ビルド手順書

## 1. 必要な環境
- Windows 10 / 11 (64-bit, DirectX 12対応GPU)
- Unity Hub + Unity `6000.7.1f1`
- モジュール: **Windows Build Support (IL2CPP または Mono)**
- キーボード または XInput / DirectInput 対応ゲームパッド（Xbox / DualSense等）

## 2. 共有リソース構成 (`Win/`)
- `SharedAssets/` — Blender 5.3生成33車種・首都高13モデルのFBX、PBRテクスチャ、音声、SIL OFLフォント、美少女キャラ13人PNG、JSONデータベース
- `SharedScripts/` — macOS Metal版と完全共通のC#スクリプト（Unity 6 / 2022互換の `PhysicsCompat.cs` 採用）
- `BuildScripts/` — Windows x64 + DirectX 12 自動ビルド用 PowerShell / Batch

## 3. 自動ビルド手順
1. `Win\BuildScripts\BuildWindowsDX12.bat` を実行（Unityのパスが違う場合は `-UnityPath` 引数を指定）。
2. `ProjectSetupBuilder.BuildWindowsDX12` が自動的に:
   - Graphics API を **Direct3D12** 固定に設定
   - 全33車種・首都高13モデルをプレハブ化
   - `UnityProject\Builds\Windows\KanoAyu WGMT.exe` を出力
3. 実行後、オプション画面の「画質・ゲーム設定」下部に `Direct3D12 | <GPU名>` と表示されればOK！
