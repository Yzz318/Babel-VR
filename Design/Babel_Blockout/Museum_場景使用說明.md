# 01 Museum｜Unity Blocking Scene

場景：`Assets/Scenes/01_Museum_Blockout.unity`

已搭建一個 12 × 8u 的封閉展廳與 3.2 × 5u 的入口走廊，展廳淨高 4.5u，走廊淨高 3.2u。地板、牆壁、天花板、展台與畫框都有碰撞。這是一個可直接編輯的獨立場景，原 SampleScene 保留。

## 玩家體驗

從狹窄入口看見遠端的主畫作，穿過深色門框後進入較寬展廳。中央通道保持暢通，兩側放置較暗的灰盒展台與展板；暖色聚光集中在巴別塔畫作佔位模型。畫中以階梯狀方塊表達高塔，頂端小型青藍光作為未來穿越畫作的提示。

主畫作前有低矮觀看邊界。飛行角色可越過低欄杆，場景四周與天花板仍有實體阻擋。

## Play 模式控制

- WASD／方向鍵：水平移動。
- 按住滑鼠右鍵：轉動視角。
- Q／E：下降／上升。
- 左 Shift：加速。
- R：回入口並重設視角。

操作前先點一下 Game 視窗。使用專案已安裝的 Input System，不需要另外匯入控制套件。

## 便於修改的群組

- `01_Architecture`：地板、牆壁、入口門框與引導地面細線。
- `02_Ceiling [hide for cutaway]`：天花板；需要俯視時可暫時關閉。
- `03_Focal Painting | future portal`：主畫作、塔形佔位與觀看邊界。
- `04_Secondary Exhibit Blocks`：側邊展品。
- `05_Lighting | warm focus + cool ambient`：兩盞暖色聚光與兩盞環境補光。
- `06_Cameras and Player`：可操作的主相機、展廳構圖與剖面預覽相機。只有主相機預設啟用。
- `07_Layout Markers`：出生點與畫作通往夜間村落的傳送觸發區。

專案原 VR 效能設定關閉局部燈光，因此 Museum 使用獨立的 `Museum_URP.asset`。場景元件在載入時啟用這個設定，離開／卸載時恢復先前設定；沒有改寫原 VR 管線資產。

## 截圖

- `Museum_FirstSight.png`：入口的實際主相機畫面。
- `Museum_GalleryReveal.png`：展廳內看向主畫作。
- `Museum_Cutaway.png`：隱藏天花板與部分前／側牆的配置檢查圖；額外檢查補光只用於這張截圖，已從場景移除。

## 檢查結果

已進入 Play 模式並確認影格持續更新。主通道可由入口抵達畫作前；角色控制器受到走廊側牆與展廳天花板阻擋；檢查後回復出生位置。場景腳本編譯成功，建立場景後的檢查區間沒有新的 Console 錯誤。

畫作傳送已連接 `Assets/Scenes/02_Village_Blockout.unity` 的夜間空中花園廣場。Play 模式向前接近並穿過畫作前的觸發區後，會自動載入村落，玩家面向中央水池與花園宮殿。傳送使用 `PaintingScenePortal`，兩場景已加入 Build Settings；本流程已實際測試。
