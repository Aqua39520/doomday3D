# 開發進度

## 目前交付版本為 V3（2026-12-15）

基於 final 的 84a0eb7，保留手動調整的戰鬥和關卡配置。這次已在四關接入 36 個新音檔、狀態驅動配樂、3D 角色聲與五項混音設定。Unity 自動通關和 Windows x64 成品音訊驗收通過。無須重建場景或手動綁定。

- 執行 [Windows V3](Builds/WindowsV3/DoomsdayGuardian3D-V3.exe) 或完整解壓 [V3 壓縮檔](Builds/DoomsdayGuardian3D-V3-Windows-x64.zip)。
- [展示指南](DEMO_GUIDE.md) 提供試聽和通關路線。[測試報告](TEST_REPORT.md) 區分自動檢查、靜態比對及真人待驗事項。聲音參考保存在 Builds/ReviewV3。
- 本機變更未提交或推送。Builds 與 Logs 已由原專案忽略。後續保留各版成品，從目前工作區接續。

## V2 歷史交付

已在 final / 6c7ed17 的本機工作區完成四關、Unity Play Mode、Windows x64 建置與獨立程式啟動驗收。可從 [展示及操作指南](DEMO_GUIDE.md) 開始。V1 段落為歷史進度。

- 直接執行 Builds/WindowsV2/DoomsdayGuardian3D-V2.exe，對外交付用 Builds/DoomsdayGuardian3D-V2-Windows-x64.zip。Inspector 無需手動補綁。
- Builds/ReviewV2 保存 19 張相機圖與最後一輪測試摘要。Logs/V2Play4.log、V2Windows.log、V2Package.log 是原始證據。建置與日誌資料夾不進 Git。
- 待展示筆電人工操作的項目為實體手把、聲音與難度、連續 1080p 幀率和長時間遊玩。詳見 [測試報告](TEST_REPORT.md)。未提交或推送。

## V1 基線
- 2026-12-14 已確認 final，起點 9339006。原建置只列 SampleScene，缺少第四關。已盤點 Input Actions、前三關、Prefab、AI、射擊、任務及傳送。
- 下一步以 Unity 取得場景碰撞及實際尺寸，整合 P0 至 P2。優先解決錯誤命中介面、只記錄日誌的攻擊和多重角色。

## P0 控制與傷害
已完成第一輪核心程式調整。下一步接入關卡控制、首領及共用 HUD，之後一起編譯。

## P1 正式關卡流程
已改為直接編輯原三關，未建立展示副本。下一步完成核心首領、HUD 及 Editor 場景整合。

## P2–P3 首領、選單與介面
核心腳本已經 Unity 編譯。下一步寫入四個正式關卡並驗證。

## P3 正式場景整合
四關已寫入正式場景，已啟用正確的建置路徑。下一步以模擬手把執行 Play Mode 及 Windows 建置。

## P4 第一次 Play Mode
Play1 已完成全流程自動化冒煙測試，下一輪檢查相機輸出、畫面比例與打包。

## P4 畫面與輸入複驗
Play5 重新通關。已檢查相機渲染，進行 Windows 建置及封裝載入驗證。

## P4 封裝與邊界測試
首版 Windows 成功。修正載入時序與首領外殼遮擋後需重跑，以最後一輪為準。

## V1 P4 最終結果
完成 final 本機正式四關、Unity Play Mode、Windows x64 建置及封裝載入。直接使用 Builds/Windows/DoomsdayGuardian3D.exe，或完整解壓 Builds/DoomsdayGuardian3D-Windows-x64.zip。無需 Inspector 綁定。未提交或推送。後續以實體手把人工跑完一輪，聽音量、檢驗手感及量測 1080p 幀時間。展示順序見 DEMO_GUIDE.md。

## V2 控制、追蹤及解謎
沿用正式場景，程式與升級工具已接入第三關新規則。下一步建立魔神、場地及介面後整體編譯。

## V2 正式場景整合與初次實測
四關已套用 V2。原四個 Scene 直接儲存，前三關重烘導航。已跑到勝利並返回主選單，後續檢查演出、異常路徑與獨立版。

## V2 畫面和操作複驗
接續確認四份場景與既有修改均在。V2Play3 已通過。追加波形、光束與玩家弱點命中複驗，待 Windows 成品驗收。

## V2 交付完成

最終驗收有 100 行 DG PASS，四個 Windows 場景均 ready=True。ZIP 逐項驗證 200 個遊戲檔及一份操作指南，V1 的 210 個原檔及舊 ZIP 未變動。

## V3 基線與原創聲音素材
final / 84a0eb7，開始時工作區乾淨，Unity 6000.6.4f1。先記錄 436 份歷代成品雜湊。接續整合新混音器、AI 狀態與關卡音訊。

## V3 正式關卡整合與首輪驗收
四關已各自引用 SectorMix。首輪編輯器模擬通關通過，接下來取樣數位混音、複測並建置獨立 WindowsV3。

## V3 Windows x64 交付與數位音訊複驗
四關動態音訊和五組音量已整合。兩輪 Play Mode 均通過，Windows 成品完成四關載入及音訊檢查。ZIP 逐項驗證相符，V1 與 V2 的 436 個既有檔案雜湊未變。下一步為在展示設備上試聽、實體手把走關及長時間效能複驗。
