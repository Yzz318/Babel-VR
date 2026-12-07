# 01 展館紙藝 VR 測試副本

場景：`Assets/Scenes/01_Museum_Paper_VR_Test.unity`。

由 `01_Museum_Blockout.unity` 複製而來，保留原展館格局、XR Origin、控制器、移動、傳送區域與畫框互動。這是獨立美術測試場景，未加入正式 Build Settings；畫框仍保留原本連往 02 的設定，走進畫框會離開測試場景。

## 測試內容

- 展館使用獨立複製的紙材質、URP 與 Forward Renderer，不改寫原材質與原管線資產。
- 兩棵樹各有三個封閉摺紙樹冠，具備實體樹幹與樹冠碰撞，可從正面、側面、背面觀察。
- 18 叢草由帶彎折與厚度的封閉草葉組成。沒有朝向鏡頭的 billboard、透明片或僅靠雙面材質遮掩的背面。
- 三位角色沿用原圖片、原輪廓網格；沒有重畫、改色或重設計。角色仍為平面角色展示，這次未另設計角色背面。
- 使用原場景的 `MuseumSceneLighting` 管理場景專用管線，載入副本時套用，離開時恢復。光影為紙藝觀感的美術測試，仍需依 Quest 實機結果調整。

## 開啟方式

在 Unity 開啟上述場景並按 Play。未連接頭盔時，沿用專案的 XR Interaction Simulator；先點 Game 視窗取得輸入焦點。樹位於展廳左右兩側，中央保留原本通道。

`Paper VR Preview` 開頭的四台相機僅用於截圖，平常停用，不接管 XR 玩家視角。

## 紙片手試玩

單獨開啟 `01_Museum_Paper_VR_Test` 再進入 Play Mode。測試桌在入口右前方，桌上有赭色小罐和青綠按鈕。

- 目前使用 Unity 官方 XR Hands 的五指立體手與原附 `HandsDefaultMaterial` 半透明材質，已取消青綠紙藝渲染。手的位置與旋轉跟隨左右手柄，已取消掌心朝向玩家的鎖定；翻腕能看見手掌、手背和有厚度的側面。
- 輕按側握鍵可讓五指逐步彎曲。把任一手掌移到小罐旁，握緊同側握鍵可拿起小罐，套用這件小罐專用的握姿。放開握鍵會放下小罐並回到放鬆張手姿勢。
- 張手後用任一手的食指尖碰按鈕正面，指示燈會在按住時亮起，移開就熄滅。握拳或持罐時不觸發按鈕。
- 使用 Editor 的 XR Interaction Simulator 時，先點 Game 視窗。`[`／`]` 切換操作左／右手柄，`WASD` 和 `Q`／`E` 移動所選手柄，`G` 模擬側握鍵的按下和放開。中間力度由驗證腳本注入測試。

左右 `Unity Official Hand` Prefab 位於 `Assets/BabelBlockout/PaperHands/Visuals/`，直接引用已匯入的 `Assets/Samples/XR Hands/1.8.1/HandVisualizer/Models/LeftHand.fbx` 與 `RightHand.fbx`。原始官方模型和第三方範例未修改。左右手直接引用官方 `HandVisualizer/Materials/HandsDefaultMaterial.mat`，沿用原始透明度與渲染設定。先前的紙藝 Shader 與材質資產保留，但目前手部沒有使用。`PaperHandPose` 以手柄輸入驅動骨架，沒有使用裸手追蹤來決定手的顯示或姿勢。舊四指紙片／摺紙資產仍保留，測試場景已換成官方五指模型。

`Palm` 是近距離抓取的位置，官方 `L_IndexTip`／`R_IndexTip` 是觸碰點。`Jar Grip` 與五指關節角度為小罐校準，罐身跟著手柄旋轉。此為專用抓握姿勢，尚非任意物件的自動物理貼合。安裝器選單為 `Babel > Paper Hands > Install in Paper Museum Test`，作用範圍是已載入且已儲存的紙藝測試場景。

2026-11-17 在 Unity Editor Play Mode 通過雙手抓放小罐、持罐翻腕、五指漸進彎曲及雙手食指按鈕亮燈。官方半透明材質已確認引用、Shader 編譯與實際畫面。前次自動抓罐失敗是模擬握鍵事件在渲染前被處理，抓取器錯過按下訊號。`AgentScripts/VerifyPaperHands.cs` 改在 Input System 的 Dynamic 階段送出控制器狀態。右握鍵取消傳送、鬆手後重新握取小罐也驗證通過。紀錄為 `Design/PaperStage/TransparentHands_Verification.json`，截圖位於 `Design/PaperStage/HandScreenshots/`。Quest 3 實機、雙眼顯示與效能尚未驗證。

官方半透明材質可由 `Babel > Paper Hands > Use Official Transparent Hands` 重套，原地更新專案自有左右手 Prefab 的材質引用。先前的 `Apply Paper Style to Official Hands` 選單仍保留供需要時手動還原紙藝外觀。本次不變更全域 URP、XR 或建置設定。

## 驗證

Editor 中檢查正面、側面與背面截圖；24 個樹冠／草叢網格皆封閉，邊緣拓撲檢查無開口。兩棵樹各八個繞行採樣位置可容納玩家膠囊。保留雙眼 XR 相機與四個原傳送區域。

實際 Play Mode 繞行與碰撞測試紀錄位於 `Design/PaperStage/MuseumVR_Walk_Verification.json`，網格與原場景完整性紀錄位於 `Design/PaperStage/MuseumVR_Verification.json`。這些是 Editor 模擬結果；尚未進行 Quest 頭盔實測、效能量測或傳送至 02 的回歸測試。

原 01 場景 SHA-256：`40b4bc28e685be07abc6783ced099065e7f2620789de91a58946c23bd8f1b423`。
