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
