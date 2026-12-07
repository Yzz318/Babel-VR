# 01 Museum｜Final Render

場景：`Assets/Scenes/01_Museum_FinalRender.unity`

這個場景以古典博物館為美術方向，沿用灰盒的 12 × 8u 展廳與 3.2 × 5u 入口走廊。原 `01_Museum_Blockout.unity` 保留，方便比較 Blocking 與美術版。

## 本次完成的美術內容

- 石材拱門、拱頂楔形石、凹槽柱、階梯柱座與金屬柱環。
- 木質護牆、鑲框分格、踢腳線、簷口與格狀天花板。
- 淺色／深綠大理石地面、黃銅嵌線與酒紅色織物地毯。
- 主畫作的多層鍍金畫框、珠飾邊與說明牌。
- 原創巴別塔油畫材質，透過內建 imagegen 生成，存於 `Assets/MuseumFinal/Art/Babel_OilPainting.png`。博物館成品截圖由 Unity 實際渲染。
- 天球儀、雙耳陶罐、石材展台、矮凳、綠植、壁面浮雕與吊燈。
- 五組有表面細節的材質貼圖及對應法線圖：淺色大理石、深綠大理石、胡桃木、石灰岩、酒紅織物。
- 獨立的 Museum Final URP 與 Renderer，包含接觸陰影、HDR、局部光源與後製；原專案的 VR 管線資產保留。

## 照明與後製

主畫作以兩盞 3700 K 聚光燈均勻提亮。3200 K 暖光掃過畫框外的後牆、內側石柱和簷口，3400 K 地面光池在繩欄周圍向外漸淡。吊燈、壁燈及烘焙間接光維持展廳暗部的層次。

Global Volume：`Museum Global Volume | ACES warm gallery`。

- Tonemapping：ACES。
- Color Adjustments 為曝光 +0.38 EV、對比 −9、飽和 −5。
- Bloom 的 Threshold／Intensity／Scatter 為 1.40／0.10／0.58。
- Vignette 的 Intensity／Smoothness 為 0.13／0.65。
- 五台相機均啟用 Post Processing，Volume Layer Mask 包含 Default。

## 查看方式

開啟場景後可直接 Play。WASD／方向鍵移動，按住右鍵轉動視角，Q／E 升降，Shift 加速，R 回展廳入口。

主相機提供可操作的入口視角；另外保留集合景、拱門入口、畫作細節與剖面相機。它們預設關閉，可在 Inspector 預覽構圖。主畫作前的觸發區仍為後續穿越劇情的佔位。

## 檔案

- `Assets/MuseumFinal/`：本次場景的模型、材質、貼圖、後製與渲染設定。
- `Museum_Final_Hero.png`：集合景。
- `Museum_Final_Entrance.png`：拱門入口構圖。
- `Museum_Final_Detail.png`：畫作與畫框細節。
- `Museum_Final_Game.png`：可操作主相機畫面。
- `Museum_Final_圖像提示.md`：油畫生成提示。

## 最終驗證

已完成間接光與反射烘焙，並在 Play 模式確認影格持續更新。入口至畫作前的通道暢通，走廊側牆與展廳天花板可阻擋角色；五台相機的後製設定有效。檢查結果為 0 缺失腳本、0 無效材質，本次場景製作及 Play 驗證區間沒有新增 Console 錯誤。檢查完成後已退出 Play 模式、回復出生位置並保存新場景。

## 2026-12-07 暗展廳照明

沿用 Blockout 的照明關係，讓暖白畫作成為焦點，後牆和畫前地面有柔和暖光，兩側展品保留輪廓。平坦環境光為 RGB `(0.11, 0.12, 0.14)`，環境反射強度為 0.24。FinalRender 專用 URP 啟用 Rendering Layers，沿用已啟用的 Light Cookies。

| 燈光 | 數量與模式 | 強度 | 色溫 |
| --- | --- | ---: | --- |
| 畫作左右聚光 | 2 盞 Realtime Spot | 各 87.26 | 3700 K |
| 後牆光暈／畫前地面 | 各 1 盞 Realtime Spot | 58／10.5 | 3200／3400 K |
| 展廳／入口補光 | 各 1 盞 Realtime Point | 0.65／0.45 | 中性微冷 RGB |
| 廣域暗部補光 | 1 盞 Realtime Directional | 0.32 | 中性微冷 RGB |
| 吊燈／壁燈 | 2／4 盞 Mixed Point | 0.55／0.23–0.32 | 2850／2700 K |
| 側展品點綴 | 2 盞 Mixed Spot | 各 1.65 | 3000 K |

畫框外框為 4.60 × 3.27u，畫布中心為 `(0, 2.84, 7.66)`。兩盞畫燈位於 `(±1.145, 4.593, 6.648)`，由畫布目標向上移 1.753u、向觀眾移 `1.753 × tan(30°)`，與垂直向下成 30°。兩盞各用原本的 `Painting_Wallwash_Left/Right.png`，外／內角 140°／138°，用 Realtime 保留配光重疊及接收圖層限制。遮罩 2 給畫布與畫框、4 給展示後牆、8 給地面與地毯。吊燈、壁燈和展品燈維持 Mixed，提供少量烘焙間接光，吊燈和壁燈的有效範圍分別縮至 3.3u 與 2.0u。

全域 Volume 沿用 ACES，曝光 +0.38 EV、對比 −9、飽和 −5。Bloom Threshold／Intensity／Scatter 為 1.40／0.10／0.58，Vignette Intensity／Smoothness 為 0.13／0.65。

微調時可等量改左右畫燈強度，保留角度和 Cookie 的中央重疊。後牆和地面亮度各用對應的聚光燈調整，入口可讀性由 0.45 補光和廣域暗部補光控制。變更即時光或後製後可用原視角比對，涉及環境光或 Mixed 燈時，沿用 `Museum_Lighting` 重新烘焙間接光與反射探針。

沿用 Progressive CPU、Shadowmask 及 16 texels/u，最終烘焙含反射探針共 21.51 秒。單張 512 × 512 lightmap 的光照、方向及 Shadowmask 共 2.94 MiB，另有一顆 256 解析度的烘焙反射探針。重載後缺失腳本與材質各 0，Play Mode 以鍵盤從入口走 11.08u 至畫前，更新 1,030 幀，既有碰撞檢查通過，無新增 Console 錯誤。

預覽位於 [MuseumFinal_Lighting](MuseumFinal_Lighting/)，含原 Hero、Entrance、Detail、Game 四個視角和 Blockout 同角度的[並排比對](MuseumFinal_Lighting/Museum_Lighting_Comparison.png)。並排圖左為 Blockout，右為 FinalRender。

## 2026-12-07 畫作暖暈加強

| 即時聚光燈 | 色溫 | 強度（前 → 後） | 外角／內角（前 → 後） |
| --- | --- | ---: | --- |
| 畫作左右聚光 | 3700 K | 各 87.26 → 187 | 140°／138° |
| 後牆暖暈 | 3200 K | 58 → 102 | 112°／77° → 110°／34° |
| 畫前地面光池 | 3400 K | 10.5 → 25 | 91°／31° → 90°／28° |

後牆聚光從 `(0, 2.80, 4.10)` 指向 `(0, 2.72, 8.00)`。左右內側石柱的柱身與柱頭頂板，以及後牆簷口，加入後牆暖光接收圖層（遮罩 4）。地面聚光保留位置 `(0, 3.90, 5.19)`，改瞄 `(0, 0.05, 6.20)`，以繩欄附近為光池中心。兩者範圍均為 8u。畫作聚光沿用 30° 安裝角與原有左右 Cookie。

靜態接收圖層更新後，以原 `Museum_Lighting` 設定重烘焙，重載確認有一張 512 × 512 lightmap 與烘焙反射探針。Hero 同區域取樣的畫布平均亮度由 35.3 升到 61.4（8-bit 亮度），四個畫布分區均提亮，取樣最高色階 208／255。繩欄前一塊淺色地磚的取樣平均亮度由 59.1 升到 101.9。

Unity 編譯與場景重載通過，缺失腳本、無效材質與新增 Console 錯誤均為 0。Editor Play Mode 用模擬鍵盤從入口走 10.90u 至畫前，走廊側牆與天花板碰撞檢查通過。

存檔後重新截取 [Hero](MuseumFinal_Lighting/Museum_Final_Hero_HaloBoost.png)、[Entrance](MuseumFinal_Lighting/Museum_Final_Entrance_HaloBoost.png)、[Detail](MuseumFinal_Lighting/Museum_Final_Detail_HaloBoost.png)、[Game](MuseumFinal_Lighting/Museum_Final_Game_HaloBoost.png) 和 [Blockout 同角度](MuseumFinal_Lighting/Museum_Final_Blockout_Angle_HaloBoost.png)。[並排比對](MuseumFinal_Lighting/Museum_Lighting_Comparison_HaloBoost.png)左為 Blockout，右為調整後的 FinalRender。
