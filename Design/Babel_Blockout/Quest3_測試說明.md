# Quest 3 真機測試

01、02 已加入專案原有的 `XR Origin (XR Rig)` 預設人物 Prefab，包含頭部追蹤、左右控制器與原有互動元件。

APK 已成功建置：`Builds/Quest3/Babel_Quest3.apk`（67,852,539 bytes，約 68 MB），建置錯誤為 0，APK v2 簽章驗證通過。建置報告：`VR_Preview/quest-apk-build.json`。完成時未偵測到連接的頭盔，因此尚未執行真機安裝。

## 操作

- 左搖桿：依頭部面向行走，速度 2 公尺／秒。
- 右搖桿左右：45 度分段轉向。
- 右搖桿向前：瞄準地面瞬移，放開搖桿確認；右握把可取消。
- 人物使用地板追蹤模式，眼睛高度由頭盔決定；場景出生點代表腳底，沒有強制抬頭角度。
- 01 中走近畫作，會在觀看欄杆前觸發傳送，載入 02 空中花園。
- 02 中可從水池兩旁繞行，或瞬移到可用的地面、階梯與平台。

## 場景設定

- `Assets/Scenes/01_Museum_Blockout.unity`：從入口走廊開始。
- `Assets/Scenes/02_Village_Blockout.unity`：從廣場抵達點開始，面向宮殿。
- 每場景只有一個啟用的相機與 Audio Listener；原桌面飛行人物已停用，保留供後續編輯使用。
- 畫作傳送偵測 XR 相機的位置，包含使用者在實體空間中的頭部位移。
- Android 使用 OpenXR、Meta Quest 支援與 Touch Plus 控制器設定、ARM64、IL2CPP、Vulkan 與 Single Pass Instanced / Multiview。
- 水流、星空與發光門的自訂 Shader 已補上雙眼渲染所需的 instance / stereo 資料。
- 專用 Build Profile：`Assets/Settings/Build Profiles/Quest 3 - Museum and Gardens.asset`，只包含 01、02；輸出路徑為 `Builds/Quest3/Babel_Quest3.apk`。

## 從 Mac 安裝

Quest Link 需要 Windows；目前 Mac 使用 Android APK 安裝至頭盔的方式。

1. Quest 3 開啟開發人員模式，用可傳輸資料的 USB 線連接 Mac。
2. 戴上頭盔，允許這台電腦的 USB 偵錯。
3. 在 Unity 的 `Quest 3 - Museum and Gardens` Build Profile 選擇 Quest 3 裝置，使用 Build And Run；或以 Meta Quest Developer Hub 安裝產生的 `Builds/Quest3/Babel_Quest3.apk`。
4. 從頭盔的應用程式清單「不明來源」啟動應用程式。

也可在專案目錄執行 `zsh AgentScripts/InstallQuest3.sh`。腳本會確認只有一台已授權的 Quest 3，然後安裝 APK；應用程式顯示名稱是 `first line`。

## 驗證範圍

編輯器中已用實際的 XR 移動與瞬移 Provider 測試走廊碰撞、畫作跨場景傳送、02 出生點、平台瞬移及唯一相機／Audio Listener。測試輸入與模擬眼高只在 Play 模式中暫時套用，停止後已還原。

結果：`VR_Preview/quest-play-verification.json`。頭盔畫面、控制器追蹤及裝置幀率仍需 Quest 3 真機確認。

原場景、傳送腳本與相關設定備份：`VR_Setup_Backup_20261029/`。
