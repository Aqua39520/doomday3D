# 測試與驗收

**最終狀態**　Unity Play Mode、Windows 建置與封裝載入皆通過。以下按執行順序記錄，早期測試的失敗已在最後一輪複驗。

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
