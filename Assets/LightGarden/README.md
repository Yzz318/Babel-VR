# Light Garden / 區域感應燈光展館

已加入 `Assets/Scenes/SampleScene.unity`，場景根物件為 **Light Garden Pavilion**。

## 學生資料

展館後方標示：

- 25204726 ZHUANG RONGZHAO
- 23228113 HUI HEI WAN BELLE
- 23216832 LO SUI SAN

## Play 模式 / Quest 桌面預覽

1. 開啟 SampleScene，按 Play，點一下 Game 視窗。
2. 沒有連接頭盔時，會自動啟動 Unity 官方 **XR Interaction Simulator**，使用原有 XR Rig 的第一人稱相機及模擬頭盔、左右控制器。
3. **WASD** 前後左右移動；**按住滑鼠右鍵並移動滑鼠** 轉頭。
4. **Tab** 切換頭部與控制器操作；**[ / ]** 選擇左／右控制器。
5. 控制器模式可用 **T** 模擬扳機、**G** 模擬握持；**R** 重設目前選取裝置。
6. 按模擬器 UI 的 **Y** 可展開操作提示。
7. 走入金色區域亮燈，走出熄燈。區域直接追蹤 XR 相機的位置，因此移動及傳送都可觸發。

預覽模擬 XR 輸入與第一人稱互動，並非 Quest 3 的精確雙眼顯示、鏡片或效能模擬。頭盔實機仍需另行測試。模擬器僅在 Editor 且未偵測到實體頭盔時建立，不會加入裝置版運行。

如要恢復原本的第三人稱自動示範，停止 Play，在 Light Garden Pavilion 的 **Quest Preview Mode** 元件取消 **Preview In Editor**，再按 Play；此模式用 WASD／方向鍵移動青色玩家，R 播放約 15 秒自動進出示範。

## 環境

展館包含木地板、格柵頂棚、黃銅框架、三座展示台、環形雕塑、陶瓷球、傾斜方塊、植栽及長椅。區域以外的冷色引導燈保持亮著。

可在 Light activation zone 的 LightZone 元件調整區域大小、燈光清單與淡入淡出時間；每個 3D 物件都可在 Hierarchy 個別編輯。

## 錄影

最新第一人稱 XR 示範：`Recordings/GroupNames_PlayOnly.mp4`，1280×720、24 fps、16 秒。影片只保留 Play 遊戲畫面，三位同學姓名學號是場景內的物件，沒有額外字幕或橫條。

若要重新錄製：在 Play 模式找到 Light Garden Pavilion 上的 ZoneDemoCapture，呼叫 `StartRecording` 並指定資料夾，會輸出 384 張遊戲畫面及 verification.txt。錄製器會依 Preview In Editor 狀態自動錄製第一人稱 XR 模擬或原第三人稱示範；XR 示範從入口開始，以模擬鍵盤輸入前進與後退。資料夾內也會保留逐幀位置、燈光狀態及進出驗證紀錄。

## 保留與還原

原有 XR 範例物件保留，XR Rig 起點移到新展館入口。修改前的場景完整備份：
`Assets/LightGarden/Backup/SampleScene_BeforeLightGarden.unity`。

原專案 Low 設定關閉了額外光源。展館使用獨立的 Light Garden Lighting 資產，僅在運行場景時套用；停止後恢復原有渲染、環境光及霧效設定。

VR 路徑已完成場景接線；原影片使用第三人稱桌面玩家，新增預覽已以官方 XR 模擬頭盔與控制器驗證移動及進出燈光區域，未進行實體頭盔測試。

加入學號與模擬器之前的場景備份：`Assets/LightGarden/Backup/SampleScene_BeforeStudentQuestPreview.unity`。
