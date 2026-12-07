# 專案指引

## 專案速覽（免重新探索）

- Babel：巴別塔／古巴比倫背景的 VR 探索遊戲，目標裝置 Meta Quest 3，在 Mac 開發，建置 Android APK 安裝測試。
- Unity `6000.6.7f1`、URP、Input System、OpenXR、XR Interaction Toolkit；版本變動時以 `ProjectSettings/ProjectVersion.txt`、`Packages/manifest.json` 為準，平時不必重讀。
- 主線場景（`Assets/Scenes/`）：01_Museum_FinalRender 博物館 → 02_Village_Blockout 廣場 → 03_LavaPillar_Blockout（A1，A1_01 第 2 片）→ 04_Archery_Trial（A2，A2_01 第 3 片）→ 05.unity（A3，A3_01 第 4 片）→ Boss（第 5 片＋神）→ 回 02 老蒼蠅結尾 → 回 01_Museum_FinalRender 結局。Pool_01 第 1 片由老蒼蠅交付。建置用 `Quest 3 - Museum and Gardens` Build Profile，FinalRender 為起始場景。
- 非主線：`01_Museum_Paper_VR_Test`、`03_Paper_Stage_Study`（紙藝測試）、`01_Museum_Blockout`（舊入口）、`SampleScene`（LightGarden）。除非任務指定，不碰。
- 程式：執行期在 `Assets/BabelBlockout/Scripts/`；最終展館建置在 `Assets/MuseumFinal/Editor/`；燈光在 `Assets/LightGarden/`。
- 工具：`AgentScripts/` 依前綴分類：`Build*`／`Setup*`／`Install*` 會寫入或重建場景，`Verify*` 驗證，`Capture*` 截圖。檔名即用途，先 `ls` 或 `rg` 找對應檔，只讀要用的那個。
- 文件：`Design/Babel_Blockout/`。歷史背景只在需要時讀 `開發對話摘要.md` 的相關段落（先 `rg -n '^#'` 看標題再 `sed -n` 取段），不要整份讀；主線細節在 `NarrativeOnboarding/`。

## Token 節省規則

- 只做使用者要求的範圍，沿用現有架構；不做無關重構、不順手整理。
- 搜尋：`rg` 精準定位 → 讀必要行段（`sed -n`／Read offset+limit）。資訊不足才擴大範圍，避免開 Explore 型智能體做全專案掃描。
- 一律略過：`Library/`、`Temp/`、`Logs/`、`.utmp/`、`Builds/`、`build/`、`Recordings/`、`UserSettings/`、`*Backup*`、`Assets/Samples/`、第三方套件、圖片與影片。
- `.unity`／`.prefab`／`.asset` 是大型 YAML：不要整份讀或 diff；用 `rg -n` 找物件名或欄位，或透過 Unity CLI 查詢。
- 指令輸出要先過濾：加 `--quiet --no-banner`、`--result-only`，搭配 `| tail`、`| rg -m` 等取前幾筆；日誌只取第一個相關錯誤與其堆疊。
- 已在本次對話確認過的事實不重查；可獨立的讀取與指令放在同一回合並行執行。
- 簡單任務直接做，不寫長計畫；複雜任務列 3–5 點即可。
- 智能體成本高：只在工作真正可獨立並行且量大時才分派，並給精簡指示；同一時間只讓一個流程操作 Unity Editor 或修改同一檔案。

## Unity 操作

- 優先用 Unity CLI（`/Users/sven/.unity/bin/unity`）：`unity status` 看 Editor 連線、`unity recompile` 編譯並回報錯誤、`unity cmd --query <詞>` 找可用指令、`unity cmd <指令>` 操作執行中的 Editor、`unity build`／`unity test` 建置測試。CLI 做不到或卡住時才改用 Unity MCP。
- 執行 `AgentScripts` 前先看檔頭確認是否寫入場景；會重建場景的腳本先確認使用者沒有未儲存修改，並告知影響範圍。
- 保留使用者修改、GUID、`.meta` 與序列化引用；搬移資產一併搬 `.meta`。
- 改場景／Prefab 前確認目標場景、物件與 dirty 狀態，完成後儲存。
- 不改產生檔、第三方套件與範例；新行為放專案自有目錄。套件、全域渲染、XR 與建置設定只在任務需要時動。

## 驗證與交付

- 只驗受影響範圍：程式改動 → `unity recompile`；互動改動 → 相關場景 Play Mode 或既有 `Verify*` 腳本；視覺改動 → 目標畫面截圖。通過即交付，失敗或再修改後才重跑。
- APK 建置與 Quest 實機測試只在任務要求時做；無法執行的驗證要註明，並分清 Editor 模擬與 Quest 實機結果。
- 有設計決策或重大進度時，在 `開發對話摘要.md` 補 2–3 行重點，不要重寫整份。
- 用繁體中文簡短回報修改、驗證與未解問題；不貼完整程式碼或大段工具輸出。
