# 開發進度

## 基線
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

## P4 最終結果
完成 final 本機正式四關、Unity Play Mode、Windows x64 建置及封裝載入。直接使用 Builds/Windows/DoomsdayGuardian3D.exe，或完整解壓 Builds/DoomsdayGuardian3D-Windows-x64.zip。無需 Inspector 綁定。未提交或推送。後續以實體手把人工跑完一輪，聽音量、檢驗手感及量測 1080p 幀時間。展示順序見 DEMO_GUIDE.md。
