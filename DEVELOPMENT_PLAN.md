# 末日守護 3D 開發計畫

目標是讓玩家可從標題畫面一路通關，死亡時可從當關再試，以單人 Windows、1080p 為驗收環境。

|順序|實作|驗收|
|---|---|---|
|P0|核對 Unity、分支及素材。修正輸入、控制器、命中、血量、導航、動畫、傷害及死亡|玩家可移動射擊，敵人繞障、有效命中只結算一次，重試完整重置|
|P1|整合既有實驗室、任務及傳送。第一關教學、第二關五人戰、第三關追逐和電力解謎|未達標無法通過，依序載入，追逐者暈眩五秒後恢復，無法靠擊殺通關|
|P2|核心場地、大型首領、範圍重擊和落體、階段及結局|預警與判定同步、範圍可躲、擊敗後停戰並顯示勝利|
|P3|科幻燈光、環境佈置、受擊與音效、繁中介面、選單和手把教學|每關有不同輪廓、導航線索及狀態回饋，設定能保存|
|P4|可重入編輯工具、場景與引用檢查、流程測試、Windows 建置驗證及展示文件|記錄實測證據、限制及實機複驗清單，不推測實機 FPS|

先以 Editor 讀取實際尺寸與元件，再決定關卡配置。依更新後授權直接改造 Level01–03_Laboratory，新增 Level04_Core。保留原始素材引用，避免另一套展示關卡。

## 可重現驗收

1. 使用 Unity 6000.6.4f1 的 Editor，在 final 執行 Guardian/2。此步驟會打開四個正式場景，檢查建置順序、角色、HUD、出口、首領、導航和失效引用。
2. 若要重跑自動驗收，關閉同專案的 Unity，於專案根目錄執行下列 PowerShell。VerifyPlay 包含重複初始化驗證及 Play Mode，請勿另加 -quit。場景已就緒時不用另行初始化。
3. Windows x64 建置可用 Guardian/3。於封裝資料夾執行帶有 -batchmode -guardian-check 的程式可單獨核對封裝是否能載入四關。展示時直接執行程式，不加參數。

```powershell
if ((Get-Content -LiteralPath '.git/HEAD') -ne 'ref: refs/heads/final') { throw '必須在 final' }
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Unity.exe'
$project = (Get-Location).Path
$argsPlay = '-batchmode -projectPath "' + $project + '" -executeMethod GuardianSetup.VerifyPlay -logFile "Logs/Replay.log"'
$check = Start-Process -FilePath $unity -ArgumentList $argsPlay -WindowStyle Hidden -PassThru
$check.WaitForExit()
$check.ExitCode
Select-String -LiteralPath 'Logs/Replay.log' -Pattern 'DG PASS|DG FAIL|DG CHECK RESULT'
```

一般啟動與人工作業請見 [展示與通關指南](DEMO_GUIDE.md)。實作過程記錄在 [進度](PROGRESS.md) 及 [修改紀錄](CHANGELOG.md)，以 [驗收報告](TEST_REPORT.md) 區分實測及待驗收項目。

## V2 正式關卡追加開發

以 final 的 6c7ed17 為基線。保留 Builds/Windows、Builds/Review、V1 ZIP，V2 使用 Builds/WindowsV2 與獨立 ZIP。先建立 V1 清單，封裝後比對 SHA-256。

1. 控制器採用可調的 25 傷害、0.25 秒間隔、20 發、1.8 秒換彈，加入有限備彈、充能補給站、擴散、噪音及後座。
2. 將第三關全圖追蹤改成聲源記憶與近距離感知。500 韌性，5 秒停擺及短暫抗性。設計尋物、供電、閱讀時間線與密碼、傳送門蓄能及逃離。死後重試完整重置。
3. 重製第四關為巨型深淵魔神，原創網格、骨架節點及程序動畫。三階段用重擊、刺群、隕石、光束與衝擊波。每招共用預警與傷害幾何，實測有效輸出及閃避。
4. 用 Editor API 在原關卡遷移，驗證導航、物件引用、動畫聲音、UI、完整流程和 Windows V2 封裝，更新展示文件。

### V2 實作和驗收範圍

- 在原四關執行可重入的 GuardianUpgrade 及 GuardianFinish。用同一份專案 Input Actions、場景出生點、事件與傷害分派驗證。V2 攻擊值、韌性與供應量以場景實例和 Inspector 為準。
- 進入第四關後用虛擬手把測試實際奔跑閃避，用場景內的相機取景檢查魔神、預警、光束、隕石、地刺與衝擊波。音效檢查區分波形資料和人耳聆聽。
- 新增 WindowsV2 啟動檢查，驗證輸入、20 發彈匣、補給、韌性、魔神、粒子與傳送門。Play Mode 成功後才建置。使用獨立版讀取四關，並以 SHA-256 確認兩代成品完整性。
- 實體手把、混音與 1080p 持續幀率由實際展示設備複驗。

## V3 音樂與聲場（2026-12-15）

以 final 的 84a0eb7 為基線。以檔案雜湊保留 Builds/Windows、WindowsV2、Review、ReviewV2 及兩個壓縮檔。禁止執行 Prepare、UpgradeV2、FinishV2 或會間接呼叫這些方法的舊 VerifyPlay。

1. 保留現有射擊音。用可重製的離線合成器作曲、製作循環與獨立聲效。按關卡載入素材。
2. 在四個正式關卡既有 GuardianAudio 綁定配樂和音效。Unity Mixer 分出 Master、Music、SFX、Enemy、Ambient。沿用音量及靈敏度偏好，新增四個分軌設定。
3. 第三關依 Listening、Tracking、Searching 和 Stunned 混音。保留 V2.1 的 EndChase、距離、時間、韌性及衝擊波邏輯。第四關在既有蓄力、命中、階段和崩解事件發聲。音效不反向產生遊戲噪音。
4. 比對正式關卡非音訊資料、驗證輸入及音樂狀態、場景生命週期、音源上限與素材波形，通關後獨立建置 WindowsV3。記錄實測範圍及未經真人聆聽的限制。

### V3 驗收狀態

四項計畫已完成。實際編譯、兩輪 Play Mode、五段數位混音取樣、Windows 版四關啟動與 ZIP 內容比對均通過。展示前依 [操作指南](DEMO_GUIDE.md) 在現場耳機、擴音設備及實體手把試玩。數位輸出與真人驗收範圍見 [測試報告](TEST_REPORT.md)。
