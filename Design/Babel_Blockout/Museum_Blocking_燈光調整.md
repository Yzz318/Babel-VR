# 原 Museum Blocking｜美術館畫作照明調整

修改場景：`Assets/Scenes/01_Museum_Blockout.unity`。

參考 ERCO 的美術館畫作照明原則：從垂直方向約 30° 照射，控制溢光，以較均勻的畫面亮度和較低的環境亮度建立焦點。

參考來源：https://www.erco.com/en/knowledge/culture/white-cube/vertical-lighting-single-picture/

## 調整內容

- 兩盞主畫作燈移至畫作前上方，中心照射方向與垂直向下約 30°。
- 色溫設為 4000 K，呈現中性偏暖白光。
- 使用非對稱配光遮罩補償上下距離差，兩道光在中央柔和交接，減少原本兩個圓形亮斑及明顯亮暗分界。
- 畫作及畫框設置照明圖層，讓主畫作燈不直接照亮旁邊整面牆。
- 展廳與走廊保留較弱的中性補光，維持空間和動線辨識。
- 未修改展廳模型、材質、碰撞或玩家動線；Final Render 場景保留。

## 備份與預覽

- 修改前場景：`Assets/BabelBlockout/Backup/01_Museum_Blockout_BeforeGalleryLighting.unity`。
- 修改前：`Museum_Blocking_Lighting_Before.png`。
- 修改後：`Museum_Blocking_Lighting_After.png`。
- 入口視角：`Museum_Blocking_Lighting_Entrance.png`。

配光遮罩位於 `Assets/BabelBlockout/Lighting/`。Unity 燈光強度是此遊戲場景的視覺設定，未將其當作實體展館的照度測量。

已檢查修改前後的非燈光物件配置一致，並重新載入場景確認燈光角度、遮罩與照明圖層設定持續有效。

## 依使用者照片調整的暗展廳版本

主畫作改用 3700 K 暖白照明；展廳補光由 2.1 降至 0.65，入口補光由 1.5 降至 0.45，降低周圍環境亮度。畫作後牆新增 3200 K 的大範圍柔和光暈，地面新增 3400 K 的低強度柔光，模仿參考照片中由上方照亮畫作、光線自然過渡到畫框周邊的效果。

後牆及地面光各自限制在對應物件，保留兩側暗部。新備份為 `Assets/BabelBlockout/Backup/01_Museum_Blockout_BeforeDarkGalleryLighting.unity`。目前的修改後及入口截圖已更新為此暗展廳版本。
