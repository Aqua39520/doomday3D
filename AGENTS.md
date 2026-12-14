# 《末日守護 3D》維護規範

- 僅在 C:\Users\a0927\末日守護、Git final 工作目錄開發。每次先檢查分支。Git 可用 Visual Studio 18 Community 內建的 Team Explorer/Git/cmd/git.exe。不得切換分支、push、merge、reset 或 clean。
- 以 ProjectSettings/ProjectVersion.txt 指定的 Unity 6000.6.4f1 開啟，使用 URP 17.6、Input System 1.20、AI Navigation 2.0.14。不得擅自升級、下載素材或安裝套件。
- 保留既有 GUID 與重要素材。使用 Editor API 直接修改正式關卡，禁止複製出另一套展示流程。執行批次前先確認沒有 Unity 開著同一專案，不掃描生成目錄。
- Assets/Scenes/Level01–03_Laboratory 與 Level04_Core 是唯一正式流程。Assets/Prefabs 包含玩家、兩種怪物、傳送門及 UI。玩家傷害統一走 PlayerHealth.TakeDamage，輸入沿用 Assets/InputSystem_Actions.inputactions。
- 修改任務、重生或載入時必須檢查四關流程、暫停、手把返回和重試。每階段更新 DEVELOPMENT_PLAN.md、PROGRESS.md、CHANGELOG.md、TEST_REPORT.md，分開記錄測試事實和待驗收項目。

## 整合位置

- 在第一關顯示主選單，沒有第二套展示關卡。GuardianRun 管理當關生命週期、遊戲狀態、時間與暫停。MissionManager 儲存當關目標及進度，PortalTeleport 驗證出口，FadeTransition 跨場景存活。死亡重試重載當關。
- ShooterController 用 GuardianInput 的專案動作與 Bullet.ApplyHit 分派命中。EnemyHealth 只對一般感染者計數。HearingEnemyAI 專責第三關，CoreWarden 專責第四關。避免在正式怪物身上同時啟用 DamageZone 與 AI 近戰。
- GuardianHUD 依場景上的 Canvas、HealthSlider 和受傷遮罩在執行時建立其餘畫面。GuardianAudio 合成環境音與短提示，射擊保留原音檔。字型使用 Windows 內建繁中字型。
- Assets/Editor/GuardianSetup.cs 及其 partial class 負責正式關卡。Guardian/1 首次整合會取代已知的舊場景測試實例。已有 GuardianRun 時，只做已知修復和缺少的版本化美術步驟，不會自動套用整個產生器的新值。後續改關卡請用 Editor 編輯正式場景，或加入可重複執行的升級步驟。不要移除 GuardianRun 或 Sector details 來強迫重建。
- 更動可行走幾何後，使用 Laboratory | navigation 的 NavMeshSurface 更新烘焙，並執行 Guardian/2。Guardian/3 會驗證後打包到 Builds/Windows。執行工具前先儲存手邊的場景。工具會拒絕仍有未儲存內容的場景。
- GuardianPlayCheck 只在 Editor 明確呼叫的批次驗收啟動。GuardianBuildCheck 只在 Windows 的 -batchmode -guardian-check 同時存在時檢查封裝。後者不接收互動操作，也不作通關測試。
