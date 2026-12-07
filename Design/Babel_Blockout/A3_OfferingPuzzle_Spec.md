# A3 Map2「供品之庭」解謎：實作規格（交給 Codex 執行）

日期：2026-12-08。先讀專案根目錄 `AGENTS.md` 並遵守。目標場景只有 `Assets/Scenes/Map2.unity`（Build Profile 使用中）；`05.unity` 不要動。

> 2026-12-08 實作註記：Map2 已改名為 `Assets/Scenes/05.unity`（建置清單同步）。石台材質實為 NightFire／Scribe／Water／Wheat，截圖中的太陽是方向光圖示；實際配對為 Pot_2→水、Bread→麥田、Scribe→書吏、Pot_!→夜火，謎語見 `AgentScripts/InstallOfferingPuzzle.cs`。

## 目標

把 Map2 從「走過去拿碎片」改成解謎：玩家依泥板上的謎語，把桌上 4 件物品放進 4 座符號石台的八角凹槽。4 件全放對後才解封水晶台上的 A3_01 碎片，回程門沿用現有「拿到碎片才開」。

## 場景現有物件（Prefab 實例，`Assets/Texture_Prefabs/Prefabs/`）

- 石台：`Puzzle_Stand_1`～`4`，頂面八角凹槽，側面符號依截圖推測為：月＋星＋雲（夜）、太陽、水紋、捲雲紋（天空／雨）。**先在 Editor 確認哪個編號對應哪個符號**，結果寫入報告。
- 桌上物品：`Pot_!`（陶罐）、`Scribe`（刻紋泥板）、`Bread`（麵包）、`Pot_2`（陶碗）、桌子 `Table`。
- `Crystal_Stand`、懸浮太陽圖示（推測為 `Assets/Prefabs/Cube (15).prefab`，請確認）。
- 由 `AgentScripts/ConnectMap2Boss.cs` 建立的 `Main story | XR and portals` 根物件，含 `A3_01 | trial fragment`（`FragmentPickup`，kind=Symbol，`symbolReadyOnApproach = true`）、回程門 `TrialDoorPortal`（gate=A3Return）、XR Origin。

## 謎題資料

| 順序 | 謎語（場內英文） | 正確擺放 |
| --- | --- | --- |
| 1 | The river fills the jar. | Pot_! → 水紋台 |
| 2 | The sun bakes the bread. | Bread → 太陽台 |
| 3 | The sky fills the bowl. | Pot_2 → 捲雲紋台 |
| 4 | The night is written in clay. | Scribe → 月夜台 |

語言規則（呼應主線逐詞恢復）：
- 已放對 N 件時，第 1～N+1 句完整可讀；其餘句子用 `NarrativeStory.Load().Render()` 顯示（全域已知詞照常可讀，其他是 `*`）。不要隨機逐字母揭露。
- 放置對錯只看「物品 ↔ 石台」配對，不強制照順序；任一配對正確都算一件。
- 謎語顯示在泥板旁或桌面上方的世界空間 TMP 字板（沿用 `Inter-Regular SDF`），最多 2–3 行一屏；拿起泥板時也要能讀到（可跟隨泥板或固定在桌上方，擇一並說明理由）。

## 互動與回饋

- 4 件物品：`XRGrabInteractable`（沿用場景現有 XRI 與 Near-Far Interactor，可近抓也可射線抓）。必要時加 Rigidbody／Collider，不改 Prefab 原檔，只在場景實例上加。
- 4 個凹槽：`XRSocketInteractor`，吸附半徑放寬，方便坐姿或不想彎腰的玩家放置。
- 放對：凹槽與石台符號亮青藍（沿用 `Assets/BabelBlockout/Narrative/Materials/Fragment teal.mat` 或 `Guide gold.mat`），播成功音，物品鎖定不可再取出，解鎖下一句。
- 放錯：低音、短暫紅色或抖動提示，物品自動退回桌上原位；不扣進度、不重載。
- 物品掉落地面或掉出場外超過約 3 秒：回到桌上原位。
- 完成：4 台全亮 → 光線（簡單線條或粒子）匯向水晶台 → 解封碎片。碎片提示文字與封印 cage 沿用 `FragmentPickup` 現有行為。
- 卡關提示：無進展約 20 秒，下一個未完成配對的石台脈動；有進展立即重置，轉場中不計時。
- 已取得 A3_01 後重返 Map2：謎題直接顯示完成狀態，碎片不再出現。

## 程式整合

- 新增執行期腳本，例如 `Assets/BabelBlockout/Narrative/OfferingPuzzle.cs`（namespace `BabelBlockout.Narrative`），提供 `public bool IsComplete`。
- `FragmentPickup.Ready` 目前只認 `SymbolTrialController puzzle`。以最小改動擴充：例如新增 `public OfferingPuzzle offering;` 欄位並在 Symbol 分支加 `|| (offering != null && offering.IsComplete)`；Map2 的碎片設 `symbolReadyOnApproach = false`。不要破壞 `SymbolTrialController` 既有行為。
- 完成狀態刷新碎片：`reward.SendMessage("Refresh", ...)` 或公開方法，沿用 SymbolTrialController 的做法。
- 不改 `TrialProgress`、全域詞表、套件、XR／URP／建置設定。

## 工具腳本（AgentScripts/）

- `InstallOfferingPuzzle.cs`：檔頭註明會寫入 Map2；可冪等重跑（已安裝則只更新自有物件）；Edit Mode、場景未 dirty 才執行；完成後存檔。
- `VerifyOfferingPuzzle.cs`：Play Mode 驗證——初始碎片封印；錯配退回且不計；4 個正確配對逐句解鎖；完成後碎片解封；模擬玩家走近取得 A3_01（前置 Pool/A1/A2 可用測試 fixture 補入）；回程門開啟；物品掉落歸位。結果寫到 `Design/Babel_Blockout/OfferingPuzzle/Verification.json`。
- 執行方式：`unity cmd script run --file AgentScripts/<檔名>.cs --entry <類別>.Main`；改程式後 `unity recompile`。

## 交付

1. `unity recompile` 零錯誤；`VerifyOfferingPuzzle` 與既有 `VerifyMap2Boss` 通過。
2. 玩家入場視角與完成狀態各一張截圖，放 `Design/Babel_Blockout/OfferingPuzzle/`。
3. 在 `Design/Babel_Blockout/開發對話摘要.md` 末尾補 2–3 行。
4. 結束時 Map2 已存檔、Editor 回到 Edit Mode。用繁體中文簡短回報；註明 Quest 實機未測。

## 補充（2026-12-08）

- 允許修改 `AgentScripts/VerifyMap2Boss.cs` 中斷言 `reward.Ready == true` 的那一處：改為檢查供品謎題已連接、`symbolReadyOnApproach` 已關閉、碎片初始為封印。其餘 XR 視角、可達性與回程門檢查保留不動。
