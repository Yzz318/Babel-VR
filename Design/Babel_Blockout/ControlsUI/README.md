# VR 操作提示

2026-11-15（香港時間）。使用者指定提示文字為英文，並提供左右手柄線稿與引線標註作為版面參考。

## 場景分工

- `01_Museum_Blockout`：`Museum Movement Guide` 只教左搖桿移動，位於起點右前方，固定於世界空間。
- `02_Village_Blockout`：`Village Controls Guide` 位於畫作傳送落點右前方。一般操作與 A1 專用操作分區。
- `03_LavaPillar_Blockout`：移除 `A1 entry controls`；保留碎片拾取與回程狀態提示，入口新增同款米白紙紋身體動作提示牌。

提示採 World Space Canvas、TextMeshPro 與既有 Inter 字型。依使用者的 NPC／玩家手參考，使用暖米色筆記紙、手繪剪紙控制器、墨綠英文與深赭色引線；以手柄圖示、按鍵定位點對照英文操作文字；不跟隨頭部、不增加碰撞、不攔截指標。提示為常設場景資訊牌，沒有新增必須完成的教學流程或關閉按鍵。

## 操作對照

| 輸入 | 02 現有行為 |
| --- | --- |
| 左搖桿 | 依視線方向移動 |
| 右搖桿左／右 | 每次轉向 45° |
| 右搖桿向後 | 轉身 180° |
| 右搖桿前推後放開 | 瞄準有效落點並傳送 |
| 右握鍵 | 取消傳送瞄準 |
| 右手 A | 跳躍 |

A1 改為原地真跳飛躍、空中張開雙臂滑翔；03 停用搖桿移動與跳躍鍵，保留快速轉向。02 的 `A1 lava trial only` 區塊以線條小人與向上箭頭說明身體動作，並註明 A1 停用搖桿移動；一般操作區塊維持不變。本次僅更新提示，沒有修改輸入或移動邏輯。

## 製作與維護

- `Assets/BabelBlockout/Editor/VRControlsUIBuilder.cs`：共用版面工具；只於 Editor 使用。
- `AgentScripts/SetupMuseumControlsUI.cs`：01 提示建置／更新。
- `AgentScripts/SetupVillageControlsUI.cs`：02 提示建置／更新。
- `AgentScripts/RemoveLavaControlsUI.cs`：精準移除 03 入口操作提示，先檢查其餘元件的序列化引用。
- `AgentScripts/SetupLavaProgression.cs` 已停止建立舊入口操作提示。

## 驗證

最終紙偶英文版本已通過 Unity 編譯及 Editor 驗證：

- `SceneVerification.json`：三場景無遺失腳本、UI 均為 World Space、無 UI Collider／射線攔截、英文無缺字或溢出；03 的兩個任務提示引用完整。
- `PlayVerification.json`：01 現有移動 provider 行走約 1.54m、UI 保持世界位置；觸發實際畫作轉場到 02、淡入完成後與抵達眼點誤差 0m、01 UI 不殘留、02 指南顯示、02 跳躍 action 啟用。這是 Editor 模擬及程式驅動輸入，並非 Quest 手柄實測。
- `01_Museum_Blockout.png`、`02_Village_Blockout.png`：實際儲存場景玩家起點視角；`01_Play_Entrance.png`、`02_Play_AfterPainting.png`：Play Mode 入場／畫作傳送後擷取。已視覺檢查引線對應、紙偶圖示、英文排版及主畫作／中央宮殿可見性。
- 與作業前場景比較，原有物件只變更新增／刪除提示的父層引用，沒有改動玩家、傳送或關卡參數。

Quest 實機閱讀距離、雙眼顯示與操作仍需頭盔試玩；Editor 單眼擷取不代表 Quest 實測。本次未建置 APK。擷取期間出現既有 URP 可見額外燈光 33 超過上限 32 的警告，沒有變更渲染設定。

## 美術資產

`Assets/BabelBlockout/UI/Quest Touch Plus Paper.png` 與 `Guide Notebook Paper.png` 由內建 image_gen 製作，已保存到專案；提示詞及來源角色見 `ArtPrompts.md`。原型線稿與暫用中文字型已在確認無場景引用後移除。玩家實際手部模型與 NPC 資產未在本次改動。

## 2026-12-07 Body A1 提示更新

- 02 僅重建 `Village Controls Guide` 內的提示內容，保留 NPC 與一般操作；03 用共用 `PrepareBoard` 原位替換黑底牌的子物件，採既有紙紋、深褐線框與身體動作示意，無新增美術資產。
- `02_Guide_BodyA1.png` 為指南近照，`03_Entrance_BodyA1.png` 為入口玩家眼點畫面，第一柱落點仍可見。`VerifyControlsUI.cs` 已更新為檢查 A1 身體操作文案、紙紋與三個 Canvas（兩個任務提示加身體操作牌）；`VerifyControlsUIPlay.cs` 無舊 A1 文字斷言，未修改。
- 本次 `unity recompile` 零錯誤，`VerifyControlsUI` 與 `VerifyLavaBodyJump` Edit／Play 全通過；Play 使用 Editor 注入姿態，九柱路線零跌落、碎片回廣場及 A2 解鎖正常，未做 Quest 實機測試。02、03 已儲存，Editor 最終在 03 Edit Mode、無 dirty。
