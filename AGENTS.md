# 《末日守護 3D》維護規範

- 僅在 C:\Users\a0927\末日守護、Git final 工作目錄開發。每次先檢查分支。Git 可用 Visual Studio 18 Community 內建的 Team Explorer/Git/cmd/git.exe。不得切換分支、push、merge、reset 或 clean。
- 以 ProjectSettings/ProjectVersion.txt 指定的 Unity 6000.6.4f1 開啟，使用 URP 17.6、Input System 1.20、AI Navigation 2.0.14。不得擅自升級、下載素材或安裝套件。
- 保留既有 GUID 與重要素材。使用 Editor API 直接修改正式關卡，禁止複製出另一套展示流程。執行批次前先確認沒有 Unity 開著同一專案，不掃描生成目錄。
- Assets/Scenes/Level01–03_Laboratory 與 Level04_Core 是唯一正式流程。Assets/Prefabs 包含玩家、兩種怪物、傳送門及 UI。玩家傷害統一走 PlayerHealth.TakeDamage，輸入沿用 Assets/InputSystem_Actions.inputactions。
- 修改任務、重生或載入時必須檢查四關流程、暫停、手把返回和重試。每階段更新 DEVELOPMENT_PLAN.md、PROGRESS.md、CHANGELOG.md、TEST_REPORT.md，分開記錄測試事實和待驗收項目。

## 整合位置

- 在第一關顯示主選單，沒有第二套展示關卡。GuardianRun 管理當關生命週期、遊戲狀態、時間與暫停。MissionManager 儲存當關目標及進度，PortalTeleport 驗證出口，FadeTransition 跨場景存活。死亡重試重載當關。
- ShooterController 用 GuardianInput 的專案動作與 Bullet.ApplyHit 分派命中。EnemyHealth 只對一般感染者計數。HearingEnemyAI 專責第三關，CoreWarden 專責第四關。避免在正式怪物身上同時啟用 DamageZone 與 AI 近戰。
- GuardianHUD 依場景上的 Canvas、HealthSlider 和受傷遮罩在執行時建立其餘畫面。GuardianAudio 透過 SectorMix 播放配樂和環境音，保留原射擊音與短提示。字型使用 Windows 內建繁中字型。
- Assets/Editor/GuardianSetup.cs 及其 partial class 負責正式關卡。Guardian/1 首次整合會取代已知的舊場景測試實例。已有 GuardianRun 時，只做已知修復和缺少的版本化美術步驟，不會自動套用整個產生器的新值。後續改關卡請用 Editor 編輯正式場景，或加入可重複執行的升級步驟。不要移除 GuardianRun 或 Sector details 來強迫重建。
- 更動可行走幾何後，使用 Laboratory | navigation 的 NavMeshSurface 更新烘焙，並執行 Guardian/2。Guardian/3 會驗證後打包到 Builds/WindowsV3。執行工具前先儲存手邊的場景。工具會拒絕仍有未儲存內容的場景。
- GuardianPlayCheck 只在 Editor 明確呼叫的批次驗收啟動。GuardianBuildCheck 只在 Windows 的 -batchmode -guardian-check 同時存在時檢查封裝。後者不接收互動操作，也不作通關測試。

## V3 音訊與驗收

- 以 84a0eb7 起的 V2.1 手調關卡為基礎。不要執行 Guardian/1、Prepare、UpgradeV2 或 FinishV2 覆寫關卡。保留 Builds/Windows、WindowsV2、Review、ReviewV2 以及對應 ZIP。
- 每個官方關卡現有 GuardianAudio 的 score 指向 Assets/AudioV3/Sector0N.asset。請在這些資產調音量、淡化、音檔、警笛頭的聲音範圍。Guardian.mixer 的五個同名公開參數供設定介面控制。射擊仍走玩家自己的 AudioSource。無須額外放置播放器或 AudioListener。
- HearingEnemyAI 的 Tracking 包含 Searching，先處理 Stunned 與 Searching。由 AI 和動畫時機單向觸發音效，勿用播放器觸發 PlayerSoundEmitter，也勿以聲音衰減距離判斷追擊。第四關三個聲部等長且同時排程。
- 原創來源與重製步驟見 Tools/GuardianScore/README.md。GuardianSoundSetup.Import 只處理錄音素材、匯入選項並建立缺少的資產，跳過已存在的 SectorMix。無須在一般開發中重跑。
- V3 起批次 GuardianSetup.VerifyPlay 先 Validate 再啟動測試。GuardianMixProbe 僅在編輯器批次採樣遊戲的 AudioListener，寫入 Logs/V3-Mix-*.wav，Windows 成品不含採樣元件。GuardianSetup.Windows 建置 WindowsV3，封裝測試額外取樣 AudioListener 數位峰值。新版本另建輸出目錄。

## V2 歷史維護紀錄

- 6c7ed17 是 V1。保留 Builds/Windows、Builds/Review 和 DoomsdayGuardian3D-Windows-x64.zip。在 Builds/WindowsV2 建置 DoomsdayGuardian3D-V2.exe，以獨立 V2 ZIP 交付，不包含 Unity 的 BackUpThisFolder_ButDontShipItWithYourGame 目錄。
- 正式場景已套用 GuardianUpgrade 及 GuardianFinish。不可移除 V2 | Containment 或 V2 | Storm 以強制升級。AbyssSculpt.asset 內的 Mesh 是場景直接引用的子資產，須保留 GUID 與 fileID。
- 射擊調整請檢查各關 ShooterController 實例覆寫。補給站共用 GuardianSupply.prefab，數量與冷卻依關卡設定。PlayerSoundEmitter 只發送聲音事件，HearingEnemyAI 負責判斷聲源、近距離遮擋、韌性與抗性。
- IsolationPuzzle 使用 0、1 保險絲，2 供電，3 至 5 研究紀錄，6 解碼，7 同步。GuardianRun 控制暫停、輸入與重載。第三關的任務值為 8。CoreWarden 管理攻擊與傷害，AbyssRig 讀取相同的目標、半徑和時間製作演出。改動數值時需同步檢查驗收案例與 DEMO_GUIDE.md。
- 資料夾 Builds 及 Logs 不進 Git。保留本機驗收證據與 ZIP。正式測試需分別說明批次驗證、畫面檢閱與真人實測。
