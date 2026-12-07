# 巴別塔新手引導與敘事主線

在 Unity `6000.6.7f1` 開啟 [01_Museum_FinalRender.unity](../../../Assets/Scenes/01_Museum_FinalRender.unity)，確認 **Quest 3 - Museum and Gardens** 為有效 Build Profile，再按 Play。點一下 Game 視窗，沿展廳走近主畫作，畫作會把玩家帶往廣場。有效 Profile 的場景清單覆寫全域清單，正式流程依序使用 01_Museum_FinalRender、02_Village_Blockout、03_LavaPillar_Blockout、04_Archery_Trial、05、Boss，FinalRender 為起始場景。 [Build Profile](<../../../Assets/Settings/Build Profiles/Quest 3 - Museum and Gardens.asset>)

## 主線場景

| 場景 | 走法與完成條件 |
| --- | --- |
| `01_Museum_FinalRender` 博物館 | 靠近畫作，逐句顯示劇本 MUSEUM 獨白；讀完後走入畫作。返家沿用 `MuseumReturn`、`YOU ARE HOME` 與 `NEW GAME`。 |
| `02_Village_Blockout` 廣場 | 抵達先播 AFTER TELEPORTING。老蒼蠅先說三行原文亂碼，再直接交付 `Pool_01`（第 1 片）並說完整英文，A1 解封。池邊舊拾取停用保留。short 在第 2 片前說亂碼，之後說英文；tall 在第 4 片前說亂碼，之後說英文。 |
| `03_LavaPillar_Blockout` A1 熔岩 | 沿原練習與九柱流程，終點取得 `A1_01`（第 2 片），回到 `A1Return`，解鎖 A2。 |
| `04_Archery_Trial` A2 失語之庭 | 依序完成三輪共 15 次有效命中，沿展開的紙橋領取 `A2_01`（第 3 片），回到 `A2Return`，解鎖 A3。 |
| `05.unity` A3 | 到既有水晶台領 `A3_01`（第 4 片），回到 `A3Return`。前四片齊備且已讀老蒼蠅英文敘事（真相）便開放塔門。 |
| `Boss` 塔內 | 沿原 room-scale 閃避戰鬥。`onBossDefeated` 勝利事件直接給 `Boss_01`（第 5 片），出現紙藝光柱與 GOD 台詞。讀完後送至 02 的 `BossReturn`。 |
| `02 → 01_Museum_FinalRender` 結局 | 塔外老蒼蠅播放劇本第二段 OLD FLY，讀完後送回博物館 `MuseumReturn`，顯示既有結局。無筆記收集。 |

所有劇本台詞逐字匯入 [3036_script.txt](3036_script.txt)，舞台指示不顯示。唯一新增句子 `Press Y on your left controller to see the controls.` 接在老蒼蠅第一句英文之後。所有主線氣泡已移除 NEXT／SKIP 按鈕。氣泡顯示且玩家在範圍內時，任一手板機按一下讀下一句；持續按住不連翻，也可等每句計時自動前進。XRI 選取／抓取或射箭拉弓時不翻頁。博物館、抵村獨白與神沒有 REPLAY；NPC 的 REPLAY 紙籤在段落結束後顯示，供重聽完整原文，塔門重聽仍保留。離開範圍暫停閱讀。主劇本完整顯示英文，不用星號遮字；舊 `NarrativeDirector.Replay`／`DialoguePresenter.Show` 短提示 API 與遮字仍保留，供相容與既有回歸驗證使用。正常 REPLAY 紙籤重播當前劇本段落。

`TowerFragmentsRestored` 表示前四片，`LanguageRestored` 表示五片全齊，`LanguageLevel` 為 0–5。塔門使用前者加 `TruthRevealed`，第五片不會阻擋進塔。先讀完老蒼蠅英文、後集齊四片也會自動確認真相。第 5 片與 `WorldReunited` 都跨場景保留，新遊戲全部清除。原 ExitKey 畫框路線由新劇本結局接管，結局畫面保留。

Mushin 為主字型，Noto Sans 為 fallback，兩者使用專案內靜態 SDF atlas。含組合符號的文字群組連同底字使用 Noto，以同一字型的 Mark-to-Base／Mark-to-Mark GPOS 疊加；無組合符號的底字與英文維持 Mushin。TMP 跨字型錨點會偏移，保留同字群 Noto 的 GPOS；亂碼整句以 200% 字級顯示，配合較高的文字區與內邊距，帶符號字群禁止拆行，逐頁驗證符號與底字同一行且不出框。字型不依賴 Quest 系統字型。

六個主線場景的 Controls 預設隱藏，左手 Y 開關；開啟時顯示於視線正前方約 1.2 公尺、略低於視線，固定在開啟位置。提示板開啟時氣泡暫隱並暫停計時，關閉後接續原句。01–04 的左欄為通用操作，右欄為場景提示：01 走近畫作，02 沿用既有 A1 提示，03 身體跳躍與 A2 射箭說明原文完整保留。A2 原位僅留 `Press Y for help` 小牌；開啟 Y 面板時暫隱弓的顯示，關閉恢復，避免擋住左欄。05 與 Boss 僅顯示通用操作，專屬提示待玩法定稿；沒有新增這兩場景的提示文字。原提示物件保留為停用備份。

## 操作與重試

| 動作 | Editor 桌面 | Quest 控制配置 |
| --- | --- | --- |
| 行走與看向目標 | `WASD` 移動，按住滑鼠右鍵轉視角。 | 用既有 XR 搖桿行走與轉向。A3 和迷宮採連續行走。 |
| 對話翻句 | 可等計時自動前進，或用 XR 模擬器板機。 | 任一手板機，放開後再按；互動選取中不翻頁。 |
| 操作提示板 | 使用 XR 模擬器左手 Y。 | 左手 Y 開關 Controls，預設隱藏。 |
| 選取石板及新遊戲 | 走近後用左鍵點石板。 | 射線對準石板後選取。 |
| A1 跳躍與滑翔 | 短按 `Space` 跳起，下落時按住可短暫滑翔。 | 同樣動作用右手 `A`。 |
| A2 瞄準與射擊 | 游標瞄準，按住左鍵蓄力，放開射箭。按住右鍵轉視角時，從畫面中心瞄準。 | 任一手靠近弓架，按住該手握把拿弓。另一手靠近弓弦，按住扳機往後拉，放開扳機發射。鬆開持弓手的握把讓弓歸位。 |
| A2 重試 | 在入口射擊區按 `R`。 | 在入口射擊區按右手 `B`。 |

A1、A2 與 05（A3）的碎片靠近指定地面範圍便自動收取，第一片由老蒼蠅交付，第五片由 Boss 勝利事件交付。轉場前若持續前進，等淡入後放開移動輸入再重新操作。A1 跌落回試煉入口，A2 重試重置字板、箭與成績。Boss 沿用房間尺度躲避、三次機會與既有重試規則，勝利後由神的板機／自動翻頁對話銜接返村與返家。

## 本次遊戲進度與新遊戲

`TrialProgress` 在同一次遊戲內跨場景保留碎片、教學、已讀對話、真相、鑰匙、第五片、重聚旗標及結局。結局後畫作停止吸入，可自由留在博物館。要重玩時走近結局牌，選 `NEW GAME` 清空進度並回博物館入口。停止 Editor Play 或重啟遊戲也會從零開始，目前無磁碟存檔或跨次續玩。

## 可調參數

| 位置 | 設定 |
| --- | --- |
| `Assets/BabelBlockout/Narrative/Resources/NarrativeStory.asset` | `requiredFragments`、詞彙與碎片對應、英文台詞、每頁秒數及紙偶動作。現用五片，塔門仍只要求前四片與已讀真相；若增減碎片，連同 `TrialProgress` 的 ID／語言階段、門條件及場景接線一起調整。 |
| 02 場景 `NarrativeDirector`、`DialoguePresenter` | 相容用短提示 API 依序在 10／20／35 秒重指、讓目標脈動加短音、顯示簡短文字。字幕距離約 5 公尺，版面與字級在字幕物件調整。 |
| 02 場景 `NpcGuideController`、`NarrativePlacement` | 紙偶步速、朝向、相容用池邊路點及三個試煉回程的站位。改路點後檢查膠囊行走與紙偶前進範圍。 |
| 05 場景 `FragmentPickup` | A3 由既有水晶台靠近收取，維持 `safeFloors` 範圍。02 舊池邊拾取已停用，`Boss_01` 由勝利事件寫入進度。 |
| 03 場景 `LavaTrialFlight` | 短跳、重力、空中移動與有限滑翔。現行滑翔上限 0.55 秒，入口提示依真實跳躍與滑翔狀態更新。 |
| 舊 06（非目前主線）`MazeGuardian`、`MazeCheckpoint` | 視距 7 公尺、視野 70°、警戒 1.1 秒、搜尋 3 秒、巡邏 0.85 公尺／秒、追逐 1.65 公尺／秒、捕捉距離 0.72 公尺。另可調巡邏／導航路點、遮擋層、安全區及重生眼點。 |
| 各場景 `TrialDoorPortal`、`PortalArrivalPoint` | 存取條件、目標場景、對應抵達 ID、眼點與水平朝向。移動 `PortalArrivalPoint` 調整畫面抵達位置。 |

## 安裝與維護

正式場景與資料已存於專案，日常遊玩可直接開 01。維護工具位於 [AgentScripts](../../../AgentScripts)，用 Unity Editor 腳本執行環境呼叫個別入口。先保存手上的場景修改並停用 Play，再使用會寫入資產的工具。

| 工具入口 | 作用範圍 |
| --- | --- |
| `InstallMainlineFinalRender.Main`、`A3Connections`、`BuildList` | 在 FinalRender 保留美術、補 XR／畫作傳送與結局，修正主線目的地與 02↔05 的 A3 抵達點；設定六場景 Profile 與全域清單。 |
| `InstallNarrativeInput.Main` | 在六場景接入板機翻頁／左手 Y，重用提示板並只調整顯示位置、尺寸與可見性，不重建關卡。 |
| `VerifyControlsUI.Main`、`Play` | 分別查核六場景已儲存設定／原內容，以及模擬 XR Y 鍵開關、防長按連切、面板四角可見與氣泡避讓。 |
| `InstallScriptFonts.Main`、`InstallScriptDialogue.Main` | 從指定字型建立靜態 TMP atlas 與 GPOS 表，逐字匯入劇本，寫入 01／02／Boss 的新流程。 |
| `InstallNpcCutoutRig.Additional` | 參數 `short, Short fly \| NPC1, 1.25` 或 `tall, Tall fly \| NPC2, 2.1`，建立共用紙偶骨架；所有手臂向玩家前移、眼睛眨眼。 |
| `VerifyScriptDialogue.Main` | 從 01 的全新 Play Session 執行，模擬 0→5 片，驗證原文、字形、FinalRender 開場／返家、A3 門進 05／實際拾取返村、塔門進 Boss、神與老蒼蠅結尾及 NEW GAME，輸出到 `ScriptDialogue/`。 |
| `InstallNarrative.Story` | 建立台詞資料，或用初始詞彙與台詞覆寫同一資產；有手改內容時直接編輯 `.asset`。 |
| `InstallNarrativeVillage.Main` | 在 02 將既有紙偶接入共用導覽、字幕、池片與 A3／塔門。已安裝的 02 會回傳狀態。 |
| `InstallNarrativeVillage.RepairPoolAndType`、`Lava` | 分別修正 02 水池碰撞／字幕位置，及在 03 入口加安全練習。 |
| `BuildNarrativeRooms.*`、`VerifyMap2Boss` 等舊工具 | 保留歷史工具；仍有舊博物館／Map2／05／06 路徑，勿用來重建目前主線。正式路徑以本表、`InstallMainlineFinalRender` 與 `VerifyScriptDialogue` 為準。 |
| `PolishNarrative.Main` | 寫入 02 的字幕與提示物件，以及 05／06 的場景整理與迷宮接線。執行前先檢查局部排版與場景修改。 |
| `AuditNarrative.Main`、`VerifyNarrative*.cs` | 分別查核已儲存場景／有效 Profile，以及執行個別 Editor 驗證流程。測試方式與證據見驗證紀錄。 |

改動前的 01–04、相關腳本、設定與對應 `.meta` 備份在 [BeforeNarrative](BeforeNarrative)，[manifest.json](BeforeNarrative/manifest.json) 記錄相對路徑、修改時間與 SHA-256。回退前先備份目前工作，依 manifest 成套恢復相互引用的資產與 `.meta`，並核對有效 Profile 和新增 05／06、Narrative 資產的引用。A2 最新三輪庭院的既有備份與驗證另存於 [ArcheryTrial](../ArcheryTrial)。

Editor 測試覆蓋與限制詳見 [驗證紀錄](驗證紀錄.md)。Quest 欄列出控制配置，APK 與頭盔試玩待測。
