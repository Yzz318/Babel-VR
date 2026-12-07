# 02 Village｜夜晚抵達空中花園

場景：`Assets/Scenes/02_Village_Blockout.unity`

玩家通過 `01_Museum_Blockout.unity` 中的巴別塔畫作後，傳送至空中花園前的夜間廣場。抵達點為 (0, 1.6, -13.5)，視角向上 15 度，面向宮殿與中央階梯。廣場保留圓形水池，沒有 NPC 或收集物。

## 建築與景觀

主建築已由狹長高塔重做為寬約 44.8u 的階梯花園宮殿，包含厚重的藍金基座、8u 寬中央儀式階梯、雙側翼樓、三層退台、拱廊及頂層亭殿。場地因應水道與住宅退讓調整至約 64 × 68u。八棟平頂庭院住宅保留，側排住宅退至水道外側。

植物包含 24 棵棕櫚、20 棵喬木、68 組花壇、56 組追加闊葉植物及加密的垂藤。這是以使用者提供的空中花園圖像為造型方向的遊戲場景，不是精確的考古復原。

主要網路參考：[Minecraft 空中花園設計](https://www.reddit.com/r/Minecraftbuilds/comments/xzlrzl/the_hanging_gardens_of_babylon_minecraft_survival/)。另依使用者後續提供的夜景及瀑布花園圖片調整中央階梯、層級、花木與流水。

## 夜景、水流與門口引導

天空包含月亮、星點與雲層，冷色月光對比暖色火盆。六段瀑布分別落入各層水池，再透過水道銜接下層。廣場有水道跨橋，中央水池保留。

水使用 `Babel/Flowing Garden Water`：瀑布採透明的細水絲與底部泡沫；池面採深色水體、微小法線波動、Fresnel 與燈光高光，移除了早期的粗條紋和格狀波紋。這是流動視覺材質與靜態池岸，不是流體物理模擬。

`Next interior warm doorway` 已加入獨立的琥珀色發光材質、微弱呼吸變化、細門框光、門內暖色補光、照向平台與階梯頂端的聚光，以及近處的金色光塵。它是本區的下一目標；門後仍為 03 關卡連接佔位。

## 操作與轉場

WASD／方向鍵移動，右鍵轉向，Q／E 升降，Shift 加速，R 回到本場景出生點與原始朝向。移動速度為 5u/s。進入 Play 模式後先點 Game 視窗。

從博物館測試完整流程：開啟 `Assets/Scenes/01_Museum_Blockout.unity`，進入 Play，向前靠近並穿過畫面前的傳送範圍，即會載入夜間村落。兩個場景已加入啟用的 Build Settings 場景清單，保留原有其他場景。傳送腳本為 `Assets/BabelBlockout/Scripts/PaintingScenePortal.cs`。

## 驗證與備份

已實際從 Museum 移動穿越畫作觸發區，確認載入 Village，出生位置和抬頭視角正確。使用 CharacterController.Move 驗證水池左右兩路、中央階梯與門口平台；兩側各五個路點皆通過，中央階梯將角色由廣場帶至約 +7.5u 平台。

Play 模式影格持續更新。瀑布專用相機在不同時間取得的像素雜湊不同，確認流動材質持續變化。金色光塵正常播放；水與門口發光 Shader 編譯無錯誤，最後檢查區間沒有新的 Console 錯誤或遺失腳本。停止 Play 後儲存場景與資產。

備份在 `Assets/BabelBlockout/Village/Backups/`：包括日景版、夜間初版、花園宮殿重做前版本，以及博物館接上傳送之前的備份。

預覽在本資料夾：`Village_FirstSight.png`、`Village_Basin.png`、`Village_Overview.png`、`Village_Courtyard.png`。

主要編輯腳本：`AgentScripts/VillageLushPalace.cs`、`AgentScripts/VillageDoorGuidance.cs`。驗證腳本：`AgentScripts/VillageWaterVisualCheck.cs`。這些腳本只在明確執行時工作，不會在資產匯入時自動重建場景。
