# 02 場景：模擬器樓梯行走修正

日期：2026-11-01（台灣時間）
Unity：6000.6.7f1；XR Interaction Toolkit：3.6.1。

## 原因與修正

XR Interaction Simulator 的 WASD／FPS 平移直接改變模擬 HMD 追蹤位置，未經玩家 CharacterController，所以相機會進入樓梯內部。

- 新增 `Assets/BabelBlockout/Scripts/EditorSimulatorWalking.cs`，掛在 02 場景的 XR Origin。Editor 模擬時把 FPS 行走交給既有 ContinuousMoveProvider，沿用頭部朝向、重力、跨階及碰撞處理。真實裝置不啟用此元件。
- 補上傳送過場與模擬器移動倍率的協調，保留放開按鍵後才能重新行走的行為。
- 02 場景玩家的 Step Offset 從 0.3 調至 0.4 公尺，以通過出生點前約 0.34 公尺的路緣。
- 廣場中央圓形基座仍有正常碰撞，前往樓梯時需繞過基座。

## 驗證

Unity 最終編譯：0 錯誤、0 警告。

`AgentScripts/VerifySimulatorWalking.cs`：以真實模擬器平移輸入對照修正前後，確認原先會穿入樓梯、修正後能跨過入口路緣、沿樓梯上到平台且停在牆前。詳見 `Walking_Verification.json`。

`AgentScripts/VerifyTrackedPortalArrival.cs`：確認 01 傳送到 02 後視點穩定、按住前進不會延續穿越、放開再按能恢復行走。詳見 `PortalArrival_Verification.json`。

以上均為 Editor Play Mode 模擬；未進行 Quest 實機測試。

修改前場景備份位於 `Design/Babel_Blockout/SimulatorWalking_Backup_20261101/02_Village_BeforeSimulatorWalking.unity`。
