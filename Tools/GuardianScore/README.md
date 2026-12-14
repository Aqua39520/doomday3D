# 末日守護 3D V3 原創音訊

## 素材來源

本目錄的 Score.cs 與 Voices.cs 是本專案的離線作曲、編曲及聲效合成程式。Assets/AudioV3 的 36 個 WAV 全部由這兩個檔案產生，未使用第三方樂曲、取樣包、演員錄音或外部下載。銅管、弦樂、合唱與怪物嗓音均為合成音色。既有的 Assets/winman sound.mp3 由原專案提供，這次沿用射擊片段，未變更檔案或授權狀態。原有選單與命中回饋仍由 GuardianAudio 產生。

|場景|配樂、速度|聲音設計|
|---|---|---|
|病毒爆發|01_Afterglass，72 BPM|留白的玻璃音色與低音，搭配 Plant 風扇、機械和警報|
|感染擴散|02_Quarantine，128 BPM|切分節奏與打擊樂，搭配 Pumps 的金屬泵浦聲|
|失控實驗區|03_DeadAir，76 BPM 和 03_Pursuit，152 BPM|12 與 24 小節等長，聆聽時降低配樂，追擊與搜索時切換比重。Numbers 提供廣播與電流背景|
|最終核心|04_Throne、04_Engines、04_AshChoir，108 BPM|相同長度的 16 小節聲部同時啟動，依戰鬥階段加入戰鼓及合唱，搭配 Furnace|
|撤離|05_Sunrise，88 BPM|一次播放 8 小節終曲，有獨立結尾|

音訊為 32 kHz、16 位元 PCM。配樂及環境聲為立體聲，角色與動作聲採單聲道，警笛頭在遊戲內由 Unity 3D 音源定位。音效包括玩家鞋底、兩個感染者聲音、九個警笛頭聲音及十二個魔神聲音。合成器固定亂數種子，循環曲將跨小節尾音繞回開頭，含早期反射和有阻尼的混響。大於四秒的檔案在 Unity 匯入為 Vorbis，其餘為 PCM。

## 重新製作

遊玩、編譯或調音時不必執行。只在要更新合成素材時，於 final 專案根目錄使用下列 PowerShell 命令。第二行會重寫 Assets/AudioV3 下的同名 WAV，保留 .meta 和關卡設定。先確認 Builds 資料夾已存在。

```powershell
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /optimize+ /out:Builds\GuardianScore.exe Tools\GuardianScore\Score.cs Tools\GuardianScore\Voices.cs
.\Builds\GuardianScore.exe
```

在 Inspector 開啟 Sector01 至 Sector04，調整音樂、環境、角色及警示相對音量。玩家個人設定優先於資產的預設值。更換追擊或第四關分軌時須保持相同取樣數與拍點。Guardian/2 檢查引用和聲部長度。不要執行場景重建工具。
