# 失語之庭：A2 射箭試煉

2026-12-01：已重製 `Assets/Scenes/04_Archery_Trial.unity`。開啟場景按 Play 可直接練習；正式路線是完成 A1、從廣場 A2 門進入。三輪各六塊封印，共需 **18 次有效命中**。紅磚、砂岩、破損拱廊、木棚架、垂藤、月光與火把延續巴別塔空中花園主題。

## 玩法

| 階段 | 操作與回饋 |
| --- | --- |
| 1：水庭封印 | 射中六塊固定字板，順序不限；前方有不同距離、高度和左右位置。 |
| 2：辨認文字 | 比對石碑前的圖形提示，射中相同形狀；分叉、三條線、圓環循環兩次。射錯閃紅、發出低音，保留已有進度。 |
| 3：漂移字板 | 六塊字板緩慢左右浮動，射中任一有效字板即可修復。 |
| 領取與回程 | 每塊字板飛回石碑，三輪完成解除碎片封印；沿側邊步道靠近石碑領取，再走入右後方回程門。返回廣場保留 A2 進度並解鎖 A3。 |

命中整塊靶面即可修復，靶心另計數。箭有重力，遠處需稍微抬高。沒有時間限制或彈藥限制，最多保留 24 支箭。每輪結束等待字板歸位，再展開下一輪；飛行中的舊箭會回收，避免跨輪誤判。統計顯示射箭數、有效命中率、靶心次數；錯圖形或重複靶不算有效命中。

玩家可在入口射擊平台完成三輪；靶位集中在前方，水池邊界避免跌入。回程不必穿過水池。碎片從入場就可見，完成後仍需靠近才能取得。廣場 A2 門旁沿用原有紙偶角色：靠近時出現亂碼，取得碎片後可讀出 YOU、VOICE、TOWER 等詞。

## 操作

- 桌面：游標瞄準，按住左鍵蓄力、放開發射；按住右鍵轉動視角並從畫面中心瞄準；WASD 行走。
- Quest 控制器：左手靠近弓架，按住左握把拿弓；右手靠近弦中點，按住右扳機向後拉，放開右扳機射出；鬆開左握把讓弓歸位。目前固定左手持弓。
- 重試：在入口射擊區按 R，或 Quest 右手 B。重置三輪字板、箭矢和成績；已取得的 A2 碎片不會被清除。
- 失去追蹤、焦點、離開射擊區或轉場時取消尚未放出的箭。

場內文字使用現有 Inter 英文字型，本文件提供中文說明。進度僅保留在同一次遊戲，停止 Play 或重啟後重置，尚無磁碟存檔。

## 檔案與維護

- `Assets/ArcheryTrial/Scripts/`：弓箭、三輪封印、字板歸位、碎片與紙偶文字。
- `Assets/ArcheryTrial/Courtyard/`：庭院自有材質與合併網格；水面沿用專案已有花園流水 shader。
- `AgentScripts/RemakeArcheryCourtyard.cs`：從舊原型重製房間；拒絕覆寫已重製場景。`Polish` 與 `WaterAndCue` 是本次後續整理入口，勿把 Main 當作日常更新工具。
- `AgentScripts/ConnectArcheryCourtyard.cs`、`ConnectCourtyardGuide.cs`：廣場 A2 往返、有效 Quest Build Profile 與引導紙偶接線。
- `AgentScripts/VerifyArcheryCourtyard.cs`、`VerifyCourtyardEntry.cs`、`VerifyCourtyardTravel.cs`、`VerifyCourtyardGuide.cs`：目前庭院驗證。
- `Design/Babel_Blockout/ArcheryTrial/驗證紀錄.md`：測試範圍、JSON 與預覽。

有效的 `Quest 3 - Museum and Gardens` Build Profile 已加入 04 場景。未修改套件或全域 XR／渲染設定；本次未建置 APK，也未在 Quest 實機驗證。

## 舊版與備份

原三圓靶版本及修改前的廣場、Build Profile、腳本備份在 `Design/Babel_Blockout/ArcheryTrial/BeforeCourtyard/`。原 04 場景 GUID 保留。舊 `BuildArcheryTrial`、`VerifyArcheryTrial` 和不以 Courtyard 開頭的驗證檔為三靶原型歷史紀錄，不能代表目前庭院；勿直接用舊建置腳本覆蓋。

若需回復，先保存目前工作，再成套恢復備份場景、腳本、Build Profile 與相應 `.meta`，避免只還原單一場景而造成引用不相容。
