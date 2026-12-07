# 畫作傳送特效

已接在 `01_Museum_Blockout` 畫作通往 `02_Village_Blockout` 的入口。

- 待機：雙層青金色光框與漂浮光點；光點尺寸及密度已加強。
- 靠近：距離觸發區約 4 公尺內，光框加厚、光暈增亮，光點發射率從每秒 14 顆提升至 44 顆，尺寸同步增加。
- 穿過：約 1.3 秒的吸入段落，18 條青金色螺旋光流與玩家周圍的光點朝畫內收束，玩家視點同步向畫內加速前進。接近浮雕時開始 0.5 秒淡出；載入期間維持深色遮罩。
- 抵達：新場景最初 0.12 秒保持遮罩，再用 0.85 秒淡入。

開啟 `Assets/Scenes/01_Museum_Blockout.unity`，按 Play，使用原有 XR 移動方式走向畫作即可測試。特效在 Play 時建立。

選取 `Painting portal | to 02 night hanging gardens`，在 `Painting Portal Effects` 調整 `Cyan`、`Gold`、`Approach Distance`、`Fade Out Duration` 與 `Fade In Duration`。Shader 已直接引用在場景元件中，供建置包含。

亮度可用 `Idle Intensity`（4.5）及 `Approach Intensity`（9）調整；吸入時間用 `Suction Duration`（1.3 秒）調整。`Pull Player Into Painting` 控制是否同時將玩家拉向畫中。頭部追蹤持續生效。粒子上限為 224，未新增動態燈光。加強前的視覺腳本、Shader 和截圖保存在 `PortalFX_Backup_BeforeBoost/`。

視覺腳本：`Assets/BabelBlockout/Scripts/PaintingPortalEffects.cs`。跨場景遮罩：`PortalSceneTransition.cs`。遮罩使用跟隨相機的球殼，包含 XR stereo shader 支援，跨場景後自動清除。

吸入腳本為 `PaintingPortalSuction.cs`。拉入時暫停原場景的移動 Provider、XRBodyTransformer 與 CharacterController，讓前進動線穿過原有觀看欄杆。載入失敗會退回拉入前位置並還原控制；正常抵達時使用目的場景原有的 XR Rig。吸入版前的場景與視覺腳本在 `PortalFX_Backup_BeforeSuction/`。

目的場景在淡入完成前也會暫停移動 Provider 與 XRBodyTransformer，保留頭部追蹤；淡入完成後，仍須等兩手移動／轉向輸入回中（桌面版為放開方向鍵），才還原原先啟用的控制。轉場物件停用／銷毀時也會清理並還原控制。這可避免玩家持續推著前進時，在遮罩內及淡入結束後繼續移動，導致偏離指定落點。

02 場景的 `Teleportation point` 現在掛有 `PortalArrivalPoint`，標記的是抵達時眼睛的位置與水平朝向。轉場在追蹤姿態更新後、淡入前，使用 `XROrigin.MoveCameraToWorldLocation` 校正整個 XR Origin，使實際相機對齊標記；不清空或停用頭部追蹤。之後調整落點請移動這個標記，不能只看 XR Origin 的座標。

XR Interaction Simulator 的 WASD／FPS 模式直接移動模擬 HMD，會累積跨場景的相機本地位移，不經過 Move Provider。轉場會暫停模擬器的平移倍率並保留旋轉，等 WASD／滾輪輸入放開後才還原。2026-10-31 實際讀到的錯誤狀態為原點 Z=-21.7362、相機 Z=-11.3257，相差 10.4105 公尺。`AgentScripts/VerifyTrackedPortalArrival.cs` 使用真正模擬 HMD 輸入，累積超過 30 公尺偏移後穿過畫作，確認淡入及持續按住時相機皆為 `(-0.0940, 1.4300, -21.7362)`；放開後停留一秒沒有漂移，再按可正常移動。搖桿路徑也已重測。資料為 `PortalFX_Preview/arrival-tracked-head-verification.json`，未重建 APK，Quest 尚未實測。

2026-10-31 以 `AgentScripts/VerifyPortalArrival.cs` 補測正常時間（Time.timeScale = 1）且持續前進的真實轉場：修正前淡入期間位移 1.978 公尺，修正後為 0；抵達相機座標為 `(-0.0940, 1.4300, -21.7362)`，與指定截圖一致，且恢復控制後可正常移動。資料為 `PortalFX_Preview/arrival-input-fix-verification.json`。未重建 APK。

後續補測淡入結束後仍按住前進 0.5 秒：只暫停淡入期間的版本會再前移約 0.951 公尺。加入回中後才恢復控制的修正後，淡入期間與淡入後持續按住時的位移皆為 0；放開再按下可正常前進。測試會在放開並重新按下後才停止輸入，資料為 `PortalFX_Preview/arrival-release-gate-verification.json`。Quest 頭盔尚未實測，未重建 APK。

2026-10-31 編輯器 Play 測試通過：光點、靠近增亮、實際進入觸發區、18 條內吸光流、視點向畫內移動、保持頭部朝向、轉場全遮蔽、目前儲存的花園出生點、目的場景移動控制、淡入清除、唯一啟用相機／Audio Listener；亦檢查 Time.timeScale = 0 時的吸入與轉場。Quest 裝置尚未實測，未重建 APK。

截圖與測試資料在 `PortalFX_Preview/`。修改前的博物館場景及原傳送腳本在 `PortalFX_Backup_20261030/`。
