# 失語之庭：A2 射箭試煉

2026-12-07 更新。場景為 2026-12-01 重製的 `Assets/Scenes/04_Archery_Trial.unity`。開啟場景按 Play 可直接練習；正式路線是完成 A1、從廣場 A2 門進入。三輪各五塊封印，共需 **15 次有效命中**。紅磚、砂岩、破損拱廊、木棚架、垂藤、月光與火把延續巴別塔空中花園主題。

## 玩法

| 階段 | 操作與回饋 |
| --- | --- |
| 1：水庭封印 | 射中五塊固定字板，順序不限。靶位有不同距離、高度及左右位置。 |
| 2：辨認文字 | 開場字幕與脈動提示指向石碑。照分叉、三條線、圓環、分叉、三條線的順序射中對應字板。射錯會閃紅並發出低音，保留已有進度。 |
| 3：漂移字板 | 開場字幕提示亮靶規則。五塊字板左右漂移，預判移動方向並提前瞄準帶綠光邊框的字板。只有它計分，命中後亮光會轉到另一塊尚未修復的字板。射中未亮的板會閃紅並發出低音，保留已有進度。 |
| 領取與回程 | 每塊字板飛回石碑。三輪完成後，碎片解封，14 片紙板依序展開成橋。從射擊平台直走過橋，或沿側邊步道靠近石碑領取，再走入右後方回程門。返回廣場保留 A2 進度並解鎖 A3。 |

命中整塊靶面即可修復，靶心另計數。箭速隨拉力由 **8 到 17 m/s** 線性增加，半拉為 **12.5 m/s**。箭矢專用 `GravityScale` 為 **0.90**，飛行與預測線共用同一套拋物線計算，箭頭隨速度方向轉動。滿弓射最遠的字板時，相對於直視靶心約需多抬 **7–8°**。沒有時間限制或彈藥限制，最多保留 24 支箭。每輪結束等待字板歸位，再展開下一輪；飛行中的舊箭會回收，避免跨輪誤判。統計顯示射箭數、有效命中率、靶心次數；錯圖形、未亮靶或重複靶不算有效命中。

玩家可在入口射擊平台完成三輪。水池兩端的護牆保持封閉，直到紙橋展開完畢。展開約 **2.55 秒**，伴隨輕聲封印音效，中央計分石板會讓出通道。平坦橋面寬 **2.46 m**，兩端斜坡接到射擊平台與碎片領取地板，兩側護欄提供碰撞。碎片從入場就可見，完成後仍需走到石碑旁才能取得。領取前重試會收起橋並重封水池，已取得碎片後重返庭院時橋面直接可走。廣場 A2 門旁的紙偶會在取得碎片後顯示 YOU、VOICE、TOWER 等詞。

## 操作

- 桌面：游標瞄準，按住左鍵蓄力、放開發射。準星指到字板時，系統按目前拉力補償落差；第三輪仍需預判字板漂移。按住右鍵可轉動視角，以畫面中心瞄準。WASD 行走。
- Quest 控制器：任一手靠近弓架，按住握把拿弓。另一手靠近弦中點，按住扳機向後拉，放開扳機射出。鬆開持弓手的握把讓弓歸位。拉弦手的震動隨拉力增加，發射時雙手短震。
- 重試：在入口射擊區按 R，或 Quest 右手 B。重置三輪字板、箭矢和成績；已取得的 A2 碎片不會被清除。
- 彈道輔助：第一輪蓄力時會顯示淡色預測線，涵蓋最多 1 秒飛行。可在 `ArcheryBow` 勾選 `Show Trajectory In All Rounds` 讓後兩輪也顯示。
- 失去追蹤、焦點、離開射擊區或轉場時取消尚未放出的箭。

場內文字使用現有 Inter 英文字型，本文件提供中文說明。進度僅保留在同一次遊戲，停止 Play 或重啟後重置，尚無磁碟存檔。

## 檔案與維護

- `Assets/ArcheryTrial/Scripts/`：弓箭、三輪封印、字板歸位、碎片、折紙橋與紙偶文字。
- `Assets/ArcheryTrial/Courtyard/`：庭院原有材質與合併網格。材質保留原資產引用，水面以紙面刷紋呈現流動。
- `AgentScripts/RemakeArcheryCourtyard.cs`：從舊原型重製房間；拒絕覆寫已重製場景。`Polish` 與 `WaterAndCue` 是本次後續整理入口，勿把 Main 當作日常更新工具。
- `AgentScripts/ConnectArcheryCourtyard.cs`、`ConnectCourtyardGuide.cs`：廣場 A2 往返、有效 Quest Build Profile 與引導紙偶接線。
- `AgentScripts/VerifyArcheryCourtyard.cs`、`VerifyCourtyardEntry.cs`、`VerifyCourtyardTravel.cs`、`VerifyCourtyardGuide.cs`：目前庭院驗證。
- `Design/Babel_Blockout/ArcheryTrial/CourtyardVerification.json`：三輪命中、實際箭路、紙橋、步行取碎片及重試的 Editor Play Mode 驗證。遊戲畫面截圖位於同目錄的 `ArcBridge/`。
- `Design/Babel_Blockout/ArcheryTrial/驗證紀錄.md`：庭院原版的驗證與預覽。

有效的 `Quest 3 - Museum and Gardens` Build Profile 已加入 04 場景。未修改套件或全域 XR／渲染設定；本次未建置 APK，也未在 Quest 實機驗證。

## 紙藝美術

- 01／02 可沿用 `Assets/BabelArtStyle/PaintedPaper.shader`。它繼承村落 Cardstock 的公尺投影，加入暖褐墨線與可發光紙色。從 `Courtyard/Materials/` 複製砂岩、燒磚、青金石、橄欖葉或棚架木材；在 `Textures/` 選用紙纖維、砌磚或乾刷木紋。
- 弓、裝飾和布旗可用 `Paper palette.mat` 的網格 UV 取樣；紙紋由專案內 `Assets/NPCS/paper texture.JPG` 製作。水面沿用 `PaperWater.shader` 的單張刷紋，夜空可套 `Paper twilight.mat`。04 的月光、火光與色彩 Volume 由本場景設定。
- `Assets/ArcheryTrial/PaintStyle/` 收錄反曲弓、同款預覽／飛行箭、切角字板、折紙碎片和流蘇旗的網格。弓尖對齊原弦端；生成工具為 `AgentScripts/StyleArcheryCourtyard.cs`。Editor 渲染截圖在 `Design/Babel_Blockout/ArcheryTrial/PaintStyle/`。

## 舊版與備份

原三圓靶版本及修改前的廣場、Build Profile、腳本備份在 `Design/Babel_Blockout/ArcheryTrial/BeforeCourtyard/`。原 04 場景 GUID 保留。舊 `BuildArcheryTrial` 與 `VerifyArcheryTrial` 對應三靶原型。勿直接用舊建置腳本覆蓋。

若需回復，先保存目前工作，再成套恢復備份場景、腳本、Build Profile 與相應 `.meta`，避免只還原單一場景而造成引用不相容。
