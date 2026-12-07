# 紙藝測試場景

開啟 `Assets/Scenes/03_Paper_Stage_Study.unity`，按 Play，再點一下 Game 視窗。

- `1` 或 `R`：全景。
- `2`：三位角色近景。
- `3`：紙屋與紙張材質近景。

本場景是桌面美術測試，包含紙板地台、疊紙樹、摺紙山、紙盒小屋、剪紙花草與三位原角色。沒有變更既有展館場景、Build Settings、XR 設定或套件。

## 角色保留方式

`Reference/Original_Character_Design.png` 與使用者提供的原始附件位元組完全相同。未重新生成、重畫、改色或改比例。角色網格依原圖外部紙邊建立 UV 輪廓；原始米白紙邊、棕色線條、筆觸和紙面橫線都保留。側面厚度為展示載體，不另設計角色背面，背面沿用相同圖片。

目前素材是合併設計稿，輪廓為手動取樣。之後若有原始透明角色圖，可沿用相同構圖替換素材，改善邊緣精度。

## 渲染

場景材質使用 URP Lit、Metallic 0、低 Smoothness 與細微紙紋。暖色主光、環境補光與實際投影表現紙張交疊。角色保留原貼圖，接受柔和光照，不接收其他物件投影。

`PaperStagePreview` 僅在 Play Mode 套用本場景獨立的 URP／Forward Renderer：陰影距離 40、4× MSAA、無 HDR／後製。停止或卸載時恢復先前的品質管線。原專案管線陰影距離較短，因此請以 Play Mode 與 Preview 截圖檢視完整光影。

這是桌面預覽設定，未完成 Quest 實機效能與雙眼顯示驗證。場景相機為一般螢幕預覽，沒有加入 XR Rig。

## 製作與預覽

- `AgentScripts/BuildPaperStage.cs`：透過 Unity CLI `script run` 建立場景。已存在時會拒絕覆寫，也會拒絕離開任何未儲存的場景。
- `Preview/Overview.png`、`Preview/Characters.png`、`Preview/Materials.png`：Unity 實際渲染截圖。

角色原圖 SHA-256：`fd4dea4dd5cb51c24b9439ced4eb3eef19061e449ec071910ecb63837e34d347`。
