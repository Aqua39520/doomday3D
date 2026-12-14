# 測試與驗收

## V3 交付摘要（2026-12-15）

Unity 兩輪自動通關各通過 128 項檢查。Windows x64 成品已實際啟動，四關均有數位音訊輸出。壓縮檔已驗證，V1、V2 保持原狀。[V3 驗收細節](#v3-windows-x64-交付與數位音訊複驗) 包含各關取樣、測試限制和檔案雜湊。

## V2 歷史交付摘要

四個正式關卡通過結構檢查，Play Mode 日誌共 100 行 DG PASS，結束時 errors=0。Windows x64 建置成功，執行檔載入四關均 ready=True。ZIP 共 201 個項目，逐項 SHA-256 一致。[V2 遊玩驗收](#v2-最終-play-mode-驗收) 與文末的 Windows 結果列出證據和限制。以下保留上一版的測試紀錄。

**V1 歷史紀錄**　Unity Play Mode、Windows 建置與封裝載入皆通過。以下按執行順序記錄，早期測試的失敗已在最後一輪複驗。

## 2026-12-14 初始盤點
- Git 實查工作目錄與分支為指定的末日守護 / final，原追蹤檔無工作區差異。Unity 6000.6.4f1 及 Windows Standalone 支援已在本機。
- 靜態檢查發現 Bullet 僅處理 TargetHealth，EnemyHealth 未接任務，ZombieWander.cs 類別名不符且只列印攻擊記錄。傳送未檢查任務，第二、三關缺少任務 UI，第三關沒有門。尚待編譯及執行驗證。

## P0 控制與傷害
基線 Unity 批次 GuardianSurvey.Inspect 回傳 0。Unity 可解析原本的 ZombieWalkWander 類別，故保留檔案與 GUID。實測原玩家縮放 9、追逐者 70、三關房間比例不一致。原第三關玩家沒有 PlayerHealth。新程式尚待整合編譯。

## P1 正式關卡流程
程式檢查完成，等待正式場景接線後進行 Play Mode 測試。

## P2–P3 首領、選單與介面
GuardianCompile.log 顯示 Unity 6000.6.4f1 正常結束，無 C# 編譯錯誤。此時未生成場景，不能視為功能通過。

## P3 正式場景整合
首次檢查發現 Unity 6.6 已移除 objectReferenceInstanceIDValue，改用 objectReferenceEntityIdValue。GuardianPrepare2 批次回傳 0，四關重新載入後必要引用、MonoBehaviour 遺失參照檢查、單一玩家、出生點地面及前三關到敵人、出口和終端的 NavMesh 路徑通過。

## P4 第一次 Play Mode
Logs/Play1.log 在 NVIDIA GeForce RTX 4050 Laptop GPU 回報 DG CHECK RESULT PASS errors=0。通過標題、手把選單與移動瞄準、暫停、殭屍近戰扣血、RT 命中、X 換彈、鎖門、任務、跨場景、五殺、追逐者五秒暈眩與抗性、錯序拒絕、Y 互動、死亡重置、BCA、首領兩階段與結局返回。測試會定位玩家至檢查點、部分擊殺用近距離物理射線及直接傷害，未代表真人手動通關。無 FPS 結論。

## P4 畫面與輸入複驗
Play2 截圖發現模型與發光問題。Play3、Play4 的虛擬鍵盤測試失敗，日誌記錄 W=False。僅在批次測試複製 InputSettings 並調整焦點路由後，Play5 記錄 W=True、Sprint=True，WASD 前進軸為 (0,1)，位移約 1.27 m。手把設定及音量、滑鼠轉向瞄準、完整任務及結局通過，回傳 0。圖片由 1280×720 渲染目標暫時改成相機空間 UI 取得，與實際 Overlay 字型銳利度可能有差異。後續微調警告位置與材質釋放，另做最後複驗。

## P4 封裝與邊界測試
GuardianWindows.log 首次建置成功。GuardianPackage.log 四關 ready=True，但記錄 7 次導航尚未載入警告。Play6 的靈敏度、隔牆近戰與左鍵射線測試通過，新增的核心命中測試失敗，已定位球形碰撞體比可見外殼厚。

## P4 最終結果
最後一輪 Play7、GuardianWindowsFinal、GuardianPackageFinal 均成功，前三關不再出現 NavMesh 註冊時序警告。下方為驗收範圍。

### 已實測

|範圍|結果與證據|
|---|---|
|分支及工程|Unity 6000.6.4f1，final。在原三關改造，保留三個原場景 GUID。只啟用四個正式場景，SampleScene 停用。專案 Input Actions ID 無重複、格式錯誤。|
|Editor 結構檢查|GuardianSetup.VerifyPlay 與 Windows 建置前重開四個正式關卡。4/4 通過，檢查單一玩家、相機與 AudioListener、必需引用、載入的物件元件及可見的 MonoBehaviour 失效物件引用、出生地面、前三關出口與可達路徑、核心弱點視線。多次執行未重複增加玩家或敵人。未遍歷無關素材的所有引用。|
|Play Mode|Logs/Play7.log 有 43 行 DG PASS，含載入檢查與其中一次第三關重載，最終 DG CHECK RESULT PASS errors=0。摘要見 Builds/Review/PlayMode.txt。|
|輸入及介面|虛擬 Gamepad 操作說明、設定導覽、音量、靈敏度、暫停與恢復、雙搖桿與 LT、RT 命中、X 換彈、Y 互動、A 重試與返回。虛擬鍵鼠 W + Shift 移動、轉向及右鍵瞄準、左鍵射線。|
|第一、二關|實體掩體擋下近戰與左鍵射線。移除測試掩體後殭屍可扣玩家血。鎖門、擊殺完成、開門及淡場進入第二關。五隻敵人、代理移動、重複傷害不重複計數及進第三關。|
|第三關|擊中停止移動與攻擊，暈眩無法刷新。約 4.75 秒仍靜止，5 秒後恢復追擊且暫時免疫。錯序拒絕、首次終端成功、死亡重試滿血及謎題和敵人重置，B → C → A 後解鎖並載入第四關。|
|第四關|出生點視線直達弱點。重拳有預警，暫停時倒數凍結。留在圈內扣 35 HP。單次基礎 25 點在虛弱核心命中結算 60 點。半血轉階、移出隕石區不扣血、擊破崩解、勝利停止戰鬥及返回主選單。|
|Windows x64|Logs/GuardianWindowsFinal.log 有 Build Finished, Result: Success 及 CAMPAIGN BUILD PASS 227690127。Logs/GuardianPackageFinal.log 為實際執行檔的批次載入，四關均 ready=True、DG PACKAGE RESULT errors=0，結束碼 0。Direct3D 11、RTX 4050 Laptop GPU。|
|可攜封裝|Builds/DoomsdayGuardian3D-Windows-x64.zip 共 82,922,579 bytes，含 200 個已逐檔比對 SHA-256 的遊戲檔及 DEMO_GUIDE.md。ZIP 的 SHA-256 為 39DC2979D0601FC11C6C54DA93BB0669521A0A312C58FD3719C2EF620D897A63。|

### 測試限制及待人工複驗

- 這是程式控制的 Play Mode 冒煙測試。部分路段直接定位 CharacterController、以近距離 Physics.Raycast、Bullet.ApplyHit 或 TakeDamage 完成測試。首領閃避測試以移動到圈外驗證判定。未用真人操作連跑整段，也未用實體手把。封裝測試只驗證各關獨立載入與元件初始化。
- Builds/Review 內畫面來自 Unity 相機渲染，測試時短暫切換 Canvas 至相機空間。最終應以 Windows 實際螢幕檢查 HUD 清晰度、遊戲音量、搖桿手感與多次重試穩定性。
- 只經設定或程式檢查的項目包括跨程式重啟後讀回偏好、不同廠牌手把熱插拔、離開按鈕與長時間資源使用。警笛頭抗性期 7 秒與瞄準靈敏度曲線未逐點計時或量測。未直接量測 1080p 連續幀率，不能據此宣稱穩定 60 FPS。
- 原傳送門 Shader Graph 有負值 pow 的潛在警告，原 TextMeshPro 行動版材質有過時 pragma 提示。皆未阻止建置，傳送門已做相機畫面檢查。無新增外部套件或付費素材。
- 實機流程及操作見 [DEMO_GUIDE.md](DEMO_GUIDE.md)。Logs 與 Builds 屬 Git 忽略路徑，請獨立保存或交付 ZIP。在別台電腦只拉原始碼時需重新建置。

## V2 控制、追蹤及解謎
基線為 final / 6c7ed17，工作區乾淨。V1 ZIP SHA-256 為 39DC2979D0601FC11C6C54DA93BB0669521A0A312C58FD3719C2EF620D897A63，另記錄 210 個 V1 成品檔案雜湊。此階段待整合驗收。

## V2 正式場景整合與初次實測
第一次批次 V2Play1 發現程序網格函式的材質和位置引數錯序，已更正。V2Play2 四關結構與導航、85 行 DG PASS、DG CHECK RESULT PASS errors=0，結束碼 0。使用虛擬輸入、檢查點移位、測試射線和傷害注入。此時尚未做 V2 Windows 建置。

## V2 畫面和操作複驗
Logs/V2Play3.log 的 97 行 DG PASS 包括以角色實際衝刺避開地刺、隕石、光束、連環地刺及衝擊波。確認暫停、掌擊扣血和勝利流程。渲染檢閱發現舊光束與拖尾過於平面，已新增兩種動態材質，待最後一輪複驗。

## V2 最終 Play Mode 驗收

Unity 6000.6.4f1、Direct3D 11、NVIDIA GeForce RTX 4050 Laptop GPU。Logs/V2Play4.log 記錄 4 次 CAMPAIGN PASS、100 行 DG PASS 和 DG CHECK RESULT PASS errors=0。此數字包含每次載入與相同檢查點的重試。摘要位於 Builds/ReviewV2/PlayMode.txt，另保留 19 張相機截圖。

|範圍|已實際檢查|
|---|---|
|結構和重新執行|直接重開四個正式場景。驗證 Build Settings 順序、單一相機及玩家、UI、必要引用和可見失效 MonoBehaviour 引用。前三關 NavMesh 可自出生點到關鍵物件、補給和出口。第四關檢查網格、弱點視線、特效引用與七個自製 Shader。32 個新素材或腳本附有各自的 .meta，新增檔案間未見重複 GUID。|
|輸入與前兩關|虛擬鍵鼠和手把測試選單、設定調整、瞄準、奔跑、轉向、暫停及返回。隔牆攻擊和射線遭阻擋，移除掩體後玩家受傷，RT 命中。測試連發數與擴散、換彈時間和備彈轉移、補給與重取冷卻。第一關鎖門、完成及傳送，第二關五名敵人、移動與不重複計數。|
|警笛頭|聆聽期間安靜不觸發、B 輕步、聲源記憶、空間音源。測試射線命中後 475，19 發剩 25，第 20 發觸發暈眩，不能刷新。檢查特效、約 4.65 秒後仍靜止且未造成傷害，超過 5 秒恢復 500、暫時免疫、能再追蹤。|
|第三關解謎|未收集保險絲時無法開電。取走一顆後死亡、手把重試，滿血、重置進度及門鎖。測試靠近八個節點操作、資料檢索、取消、錯誤警報，從實際日誌讀取號碼後以虛擬手把按時間逆序解碼、同步、撤離計時開始及傳送。|
|魔神戰|登場期間保護、預警、暫停凍結和掌擊扣 32 HP。由玩家視角調整滑鼠並按下 RT，消耗一發，虛弱核心命中約 55.1 HP。三階段轉換，使用左搖桿與 L3 經 CharacterController 跑出地刺、隕石、光束、兩波連刺及衝擊波，以上閃避都未扣血。檢查粒子、地面預警、光束、崩解、勝利、返回標題。|
|美術與音訊|檢閱魔神、裂隙、警笛頭、密碼盤、地刺、隕石尾焰、光束、衝擊波和結局相機畫面。檢查合成的 17 段提示與特效音 PCM 讀回有能量且取樣數值有效、射擊音檔長度可用、環境音源迴圈綁定。|

### V2 限制

- 此為程式驅動的 Play Mode 流程。部分移動採檢查點定位，部分擊殺、韌性與轉階採近距離測試射線或直接呼叫傷害介面。未逐段以一般速度從頭走到尾，不能將通關時間當作玩家遊戲時長。
- 4 秒恢復保護的完整邊界、耗盡備彈再補充、撤離逾時死亡、狂暴的第三次連刺、重開遊戲後的偏好保存與各廠牌手把熱插拔只經程式或設定檢查，未逐一走完。未做長時間壓力測試。
- 主角射擊使用專案原音檔。魔神為自製網格與程序動作，吼叫、警笛、能量及環境聲以合成音為主。尚未做真人混音、實體手把全程試玩或連續 1080p FPS 量測。1280×720 相機截圖因暫時改用相機空間 Canvas，字體清晰度與實際 Overlay 不同。

## V2 Windows 建置與交付驗收

|驗收項目|實測結果|
|---|---|
|Windows x64|Logs/V2Windows.log 再次開啟四個關卡通過，七種 Guardian Shader 進入編譯。Build Finished, Result: Success. 和 CAMPAIGN BUILD PASS 228560727。|
|獨立程式|執行 Builds/WindowsV2/DoomsdayGuardian3D-V2.exe，帶 -batchmode -guardian-check 和 1920×1080 視窗參數。Logs/V2Package.log 四關 ready=True，DG PACKAGE RESULT errors=0，程序回傳 0。只檢查場景逐一載入、玩家、輸入、導航、補給、第三關謎題與韌性、第四關 HP、煙霧及火星等初始化。完整通關測試在 Editor 執行。|
|打包|Builds/DoomsdayGuardian3D-V2-Windows-x64.zip 大小 83,243,588 bytes。排除 Unity 的備份資料夾。讀回比對 200 個遊戲檔和 DEMO_GUIDE.md，所有 SHA-256 相符。ZIP SHA-256 為 F84BE327C694D1DDA3CD2956C7FE599DA6F9F1682DC7A86FE0D5D3D6ED3AF482。|
|保留 V1|建置後比對 Builds/V1-preservation.sha256，Windows 和 Review 共 210 份檔案沒有差異。V1 ZIP SHA-256 仍為 39DC2979D0601FC11C6C54DA93BB0669521A0A312C58FD3719C2EF620D897A63。|
|未阻擋建置的警告|既有 SG_BlackHolePortal 的 pow 負值提醒，以及 TextMeshPro/Mobile/Distance Field 的舊版 pragma 提示。沒有 C# 或 Shader 編譯錯誤。保留原團隊這兩個資產。|

摘要在 Builds/ReviewV2/WindowsBuild.txt 和 WindowsPlayer.txt。操作及驗收路徑見 [DEMO_GUIDE.md](DEMO_GUIDE.md)。

## V3 基線與原創聲音素材
盤點確認專案原音檔為 winman sound.mp3。離線編譯及渲染成功，Builds/V3-PCM.txt 記錄峰值和均方根。抽聽原始片段後調整魔神咆哮共振，尚未驗收 Unity 混音。

## V3 正式關卡整合與首輪驗收
- V3Import.log 驗證五個混音參數。V3Play1.log 在 Unity 6000.6.4f1 與 RTX 4050 Laptop GPU 取得四個 CAMPAIGN PASS、128 行 DG PASS、DG CHECK RESULT PASS errors=0。第一輪中每個正式場景只有一個音訊管理元件，音源數未超過 30。Git 比對每個正式場景只新增一行 score 引用。
- 已用虛擬手把驗證設定介面五組混音的讀回值、追擊前聆聽、追擊、攻擊預警與扣血、蓄力被暈眩中斷、復原抗性、死亡重試、到達聲源後搜索及脫戰。已走完任務與密碼盤、首領三階段攻擊和勝利返回。檢查了設定畫面的擷取圖。
- 自動測試包含直接定位及呼叫命中分派，未用真人從頭走完。播放事件、參數和畫面通過不能代表實體耳機的方向感或現場聽感。

## V3 Windows x64 交付與數位音訊複驗
### 實際執行

- Unity 6000.6.4f1 批次執行 GuardianSetup.VerifyPlay。V3PlayFinal.log 共四個 CAMPAIGN PASS 和 128 行 DG PASS，最後 DG CHECK RESULT PASS errors=0。從標題、設定、暫停、戰鬥、死亡、重試、解謎、通關、勝利到返回標題，通過兩輪。詳見 [PlayMode.txt](Builds/ReviewV3/PlayMode.txt)。
- 額外在第二輪 Unity 遊戲端 AudioListener 取樣，錄得 48 kHz 雙聲道。V3-Mix-01、02、03-contact、03-search、04 的最大絕對取樣值依序為 0.48417、0.19639、0.51773、0.40692、0.47046。這些錄音片段均未達數位削波上限。錄音從測試掛載元件時開始，部分開場可能不完整。抽聽了設定、追擊、短路、首領攻擊、崩解與撤離等片段。
- 將錄音與各關原始聲部降採樣至 1 kHz 單聲道，對多個時窗計算標準化互相關。第三關搜索測試在錄音 0.05 秒處與探索曲吻合，3.2 秒與追擊曲吻合，7.8 秒探索曲回升。第四關 18.7 秒主題與鼓均對應原曲 18.647 秒，39.5 秒主題、鼓及合唱均對應循環後的 3.891 秒。48.8 秒能辨認獨立撤離曲。見 [TrackMatch.txt](Builds/ReviewV3/TrackMatch.txt)。相關值是聲部辨識的輔助證據，不代表主觀音質。
- GuardianSetup.Windows 使用 StrictMode，V3Windows.log 顯示 Build Finished, Result: Success 與 CAMPAIGN BUILD PASS 241168799。無 C# 編譯錯誤。既有 SG_BlackHolePortal 負值 pow 及 TextMeshPro/Mobile/Distance Field 早期 pragma 警告仍在，未變更相關資產。
- WindowsV3 的執行檔以 `-batchmode -guardian-check -screen-fullscreen 0 -screen-width 1920 -screen-height 1080` 啟動，Direct3D 11、RTX 4050 Laptop GPU。四關均 ready=True、配樂時間前進、單一音訊管理元件與聆聽器，結束碼 0，DG PACKAGE RESULT errors=0。見 [WindowsPlayer.txt](Builds/ReviewV3/WindowsPlayer.txt)。

|關卡|主題|當時場內音源數|Windows 左聲道短時間取樣峰值|
|---|---|---:|---:|
|病毒爆發|Afterglass|17|0.109133|
|感染擴散|Quarantine|17|0.170462|
|失控實驗區|DeadAir / Pursuit|23|0.084342|
|最終核心|Throne / Engines / AshChoir|20|0.210207|

### 封裝、靜態比對與限制

- Builds/DoomsdayGuardian3D-V3-Windows-x64.zip 共 95,681,769 位元組。203 份執行檔與資料及一份指南解壓讀回後逐一與來源做 SHA-256 比對，全數相符。ZIP SHA-256 為 `5A03FA9ACAE4B531B2510992B34A28FA6B4484AFDB927505AB197E07048ADFD0`。Builds/V3-baseline.sha256 記錄的 436 份舊檔含 V1 和 V2 壓縮包均相符。
- 靜態比對 final 的 84a0eb7。四個場景各增加一行 GuardianAudio.score。沒有 Prefab、武器、解謎、NavMesh、套件或 ProjectSettings 變動。比對 HearingEnemyAI、PlayerSoundEmitter、ZombieWander 與 CoreWarden 的差異，限發聲通知和時機，沒有重設 Inspector 數值。45 個新增 Unity 資產、腳本與目錄均有對應 .meta，這一批 GUID 互不重複。未執行舊關卡生成。
- 自動通關使用虛擬輸入、測試定位與直接命中，Windows 獨立程式實測範圍為逐關載入與音訊抽樣。尚未由真人全程通關、確認實體手把、耳機方向感、教室擴音設備的動態範圍或長時間循環與 1080p 穩定 60 FPS。聆聽方式及手動驗收見 [展示指南](DEMO_GUIDE.md)。
