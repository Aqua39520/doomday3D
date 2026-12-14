# 修改紀錄

目前交付版本為 V3，以下由 V1 基線起依實作順序記錄。最新驗收見 [測試報告](TEST_REPORT.md)。

## 2026-12-14 V1 基線
- 新增開發文件及 GuardianSurvey 批次場景尺寸與元件盤點工具。未切換分支，未改寫原場景。

## P0 控制與傷害
沿用 Input Actions，加入扳機、換彈及暫停。加入射線命中、彈匣、傷害冷卻、攻擊延遲和視線二次確認，接死亡與任務計數。

## P1 正式關卡流程
新增 GuardianRun 與音訊管理，任務分流為一般擊殺、B → C → A 供電及核心首領。加入傳送鎖、重試、暫停和設定。

## P2–P3 首領、選單與介面
加入核心守衛重拳、隕石、半血狂暴、虛弱和崩解。加入共用繁中 HUD、方向提示、設定保存、遊戲流程與合成音效。

## P3 正式場景整合
直接調整既有前三關，建立 Level04_Core、GuardianNav1–3 及 URP 材質。以 GuardianSetup 統一角色碰撞、燈光、培養槽、設備、解謎、傳送門、介面、首領。原 SampleScene 保留並停用建置。

## P4 第一次 Play Mode
新增僅在 Editor 批次啟動的 GuardianPlayCheck。以虛擬手把和正式關卡進行狀態與物理測試，不新增測試關卡。

## P4 畫面與輸入複驗
修正第一人稱模型朝向、比例、閃光預播放、發光關鍵字、地面板材、牆面、傳送門粒子及首領倒數。提示改成 B 最先、A 最後，錯序保留進度。修正批次模式無 Game View 焦點時鍵鼠測試未收到輸入，正式焦點設定不變。

## P4 封裝與邊界測試
GuardianBuildCheck 新增 Windows 封裝自檢。場景在 NavMeshSurface 註冊後啟用敵人。核心、內圈及外殼改用相符的網格碰撞，玩家從出生點到弱點的射線加入驗收。

## P4 最終結果
修正啟動時 NavMeshAgent 的啟用順序、玩家到核心弱點的命中判定和遮擋警示。完成 43 個 Play Mode 檢查點。輸出 Windows x64、展示指南、八張驗收畫面及測試摘要。封裝排除 Unity 指定不可散布的備份目錄。還原 Unity 建置期間自動變更的 UnityConnectSettings 開關，保留引擎產生的渲染設定與預篩選欄位。

## V2 控制、追蹤及解謎
加入可調射擊、有限備彈、冷卻補給站、靜步、噪音感知、500 韌性及供電、紀錄排序、密碼、逃生流程。Windows 輸出移至 Builds/WindowsV2。

## V2 正式場景整合與初次實測
新增 GuardianSupply 共用 Prefab、八個解謎節點、可充能補給、噪音與韌性 HUD、事故密碼盤及可互動的閘門。用 Editor API 替換原第四關的首領實例，加入程序網格、三階段六種招式、裂隙材質、動作節點、粒子、光束、音效及結局。

## V2 畫面和操作複驗
加入 Storm 天幕、Carapace 熔岩表皮、眼睛光暈、火星及第四關獨立 Bloom。避免魔掌碰撞卡住角色，補上玩家已在出口內時的開門判定。測試改用虛擬左搖桿和 L3 跑出危險區。

## V2 Windows x64 交付

- 新增程序光束流紋與隕石火焰 Shader、抗性恢復擴散動作、提示音取樣檢查、射擊命中核心與實際跑位檢查。整合並檢閱正式第四關。
- 執行 GuardianSetup.VerifyPlay、GuardianSetup.Windows 與 WindowsV2 獨立程式的 -guardian-check。僅將 Unity 建置時自動切換的 UnityConnectSettings 恢復既有值。
- 更新開發規範、計畫、進度、測試及展示指南。產出 V2 獨立執行目錄、測試摘要與壓縮檔，保留既有 V1 成品。

## V3 基線與原創聲音素材
加入 Tools/GuardianScore 離線 C# 作曲器及 Assets/AudioV3 的 36 個 32 kHz WAV。分為八個配樂檔、四個環境循環及 24 個動作和角色聲音。作曲器使用音色表、共振器、打擊樂、聲道定位和帶阻尼的混響，未下載第三方素材。

## V3 正式關卡整合與首輪驗收
- GuardianAudio 依關卡建立有限數量的音源，透過 Guardian.mixer 分送五組音量，沿用 DG.Volume 和 DG.Look，追加 DG.Music、DG.SFX、DG.Enemy 與 DG.Ambient。主選單及暫停選單共用設定。
- HearingEnemyAI 與 PlayerSoundEmitter 僅增加聲音播放通知及調整首次追擊提示的位置，保留噪音事件與戰鬥參數。依實際狀態控制警笛頭 3D 方向聲、追擊交叉淡化及預警。一般感染者新增追敵與近戰音效。
- CoreWarden 在原有登場、蓄力、命中、階段轉換與崩解位置發聲。第四關三條配樂在相同 DSP 時刻起播，按階段加入戰鼓與合唱，撤離後播放獨立樂曲。
- GuardianSetup.VerifyPlay 改用唯讀 Validate，解除與舊場景生成程序的關聯。增加音檔、混音、設定介面、關卡生命週期與戰鬥時機的自動檢查。

## V3 Windows x64 交付與數位音訊複驗
- 新增 GuardianMixProbe，僅在明確啟動的編輯器批次測試擷取遊戲內混音。GuardianBuildCheck 於獨立程式測試額外讀取音樂播放進度、音源數及數位輸出。一般啟動沒有測試或錄音程序。
- 使用 Unity 6000.6.4f1 重新驗證並建置 Windows x64 V3。備份工具目錄留在本機，壓縮包另附 DEMO_GUIDE.md。維持原 ProjectSettings，僅將建置自動開啟的 UnityConnectSettings.m_Enabled 恢復為開工前的 0。
- 更新維護規範、開發與測試紀錄、[展示指南](DEMO_GUIDE.md)和[音訊來源及重製說明](Tools/GuardianScore/README.md)。保存 20 張測試畫面、5 段混音 WAV、遊戲啟動與通關證據。
