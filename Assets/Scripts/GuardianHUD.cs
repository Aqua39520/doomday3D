using UnityEngine;
using UnityEngine.UI;
using static GuardianRun;
using UI = GuardianInput;

public sealed class GuardianHUD : MonoBehaviour
{
    static readonly Color Ink = new Color32(7,17,24,231);
    static readonly Color Teal = new Color32(96,248,218,255);
    static readonly Color Frost = new Color32(224,240,247,255);
    static readonly Color Red = new Color32(255,108,83,255);
    const TextAnchor Left = TextAnchor.MiddleLeft;
    const TextAnchor Mid = TextAnchor.MiddleCenter;
    public RectTransform canvas;
    public RectTransform legacyHealth;
    GuardianRun run;
    RectTransform hud, panel, bossFill, bossPanel, stateBar;
    Image caution;
    Text signal, journal, dial, dialHint, recordView, acoustic;
    RectTransform decoder, selection, noiseFill;
    readonly RectTransform[] reticle=new RectTransform[4];
    int cachedReserve=-1;
    Font font;
    Text task, ammo, vital, status, prompt, alert, impact, banner, bossName, header, intro, footer;
    readonly Text[] names = new Text[7];
    readonly Image[] buttons = new Image[7];
    readonly Text[] markers = new Text[9];
    readonly Image[] steps = new Image[8];
    int selected, length;
    float repeat;
    Vector2 lastMouse;
    int cachedAmmo = -1, cachedHP = -1, cachedStep = -1;
    float nextText;

    RectTransform Rect(Transform parent, string id, float x, float y, float w, float h, float ax = 0, float ay = 1)
    {
        var t = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
        t.SetParent(parent, false);
        Place(t,x,y,w,h,ax,ay);
        return t;
    }

    static void Place(RectTransform t,float x,float y,float w,float h,float ax,float ay)
    {
        t.anchorMin = t.anchorMax = new Vector2(ax,ay);
        t.pivot = new Vector2(0,1);
        t.sizeDelta = new Vector2(w,h);
        t.anchoredPosition = new Vector2(x,-y);
    }

    static void Stretch(RectTransform t)
    {
        t.anchorMin = Vector2.zero;
        t.anchorMax = Vector2.one;
        t.offsetMax = t.offsetMin = Vector2.zero;
    }

    Image Block(Transform parent, float x,float y,float w,float h,Color color,float ax=0,float ay=1)
    {
        var image = Rect(parent,"Panel",x,y,w,h,ax,ay).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    Text Label(Transform parent, float x,float y,float w,float h,int size,Color color,
               string copy = "", TextAnchor align = Left, float ax=0,float ay=1)
    {
        var t = Rect(parent,"Label",x,y,w,h,ax,ay).gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        t.text = copy;
        t.supportRichText = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 1.12f;
        var shadow = t.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(1,-1);
        shadow.effectColor = new Color(0,0,0,.86f);
        return t;
    }

    public void Initialize(GuardianRun owner)
    {
        run = owner;
        font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft JhengHei", "Microsoft JhengHei UI",
            "Noto Sans CJK TC", "Microsoft YaHei", "Arial" }, 26);
        hud = Rect(canvas,"Telemetry",0,0,0,0);
        Stretch(hud);
        var job = Block(hud,28,25,333,112,Ink).rectTransform;
        Block(job,0,0,4,112,Teal);
        Label(job,18,9,300,26,16,Teal,$"SECTOR   0{run.Level}    /    {Titles[run.Level-1]}");
        task = Label(job,18,37,310,36,20,Frost);
        for (int i=0;i<steps.Length;i++)
            steps[i] = Block(job,18+i*37,88,32,5,Teal);
        var vitalPlate = Block(hud,28,-91,248,65,Ink,0,0).rectTransform;
        vital = Label(vitalPlate,15,2,220,34,19,Frost);
        legacyHealth.SetParent(vitalPlate,false);
        Place(legacyHealth,12,32,224,24,0,1);
        var mag = Block(hud,-236,-91,208,65,Ink,1,0).rectTransform;
        ammo = Label(mag,0,0,208,65,24,Teal,"",Mid);
        for (int i=0;i<4;i++)
        {
            float a = i*90*Mathf.Deg2Rad;
            reticle[i]=Block(hud,Mathf.Cos(a)*9-(i%2==0 ? 3 : 1),Mathf.Sin(a)*9-(i%2==1 ? 3 : 1),
                i%2==0 ? 6 : 2,i%2==1 ? 6 : 2,Frost,.5f,.5f).rectTransform;
        }
        impact = Label(hud,-30,-30,60,60,30,Red,"×",Mid,.5f,.5f);
        prompt = Label(hud,-330,60,660,40,19,Frost,"",Mid,.5f,.5f);
        alert = Label(hud,-360,95,720,42,23,Teal,"",Mid,.5f,.5f);
        caution = Block(hud,-217,124,434,44,new Color(.55f,.06f,.025f,.92f),.5f,.5f);
        signal = Label(caution.transform,0,0,434,44,22,Color.white,"",Mid);
        caution.gameObject.SetActive(false);
        banner = Label(hud,-350,-213,700,40,26,Frost,"",Mid,.5f,.5f);
        stateBar = Block(hud,-325,-84,650,56,Ink,.5f,0).rectTransform;
        status = Label(stateBar,0,0,650,56,17,Frost,"",Mid);
        bossPanel = Block(hud,-530,24,500,76,Ink,1,1).rectTransform;
        bossName = Label(bossPanel,18,7,460,32,18,Frost);
        Block(bossPanel,18,48,464,8,new Color(.2f,.25f,.28f));
        bossFill = Block(bossPanel,18,48,464,8,Red).rectTransform;
        bossPanel.gameObject.SetActive(run.Level>=3);
        if (run.Level==3)
        {
            var monitor=Block(hud,-357,104,327,57,Ink,1,1).rectTransform;
            acoustic=Label(monitor,14,3,300,31,16,Frost);
            Block(monitor,14,37,298,6,new Color(.2f,.25f,.28f));
            noiseFill=Block(monitor,14,37,298,6,Teal).rectTransform;
            journal=Label(hud,40,144,300,94,16,Frost);
        }
        for (int i=0;i<markers.Length;i++)
            markers[i] = Label(hud,0,0,140,32,16,Teal,"",Mid,.5f,.5f);
        if (run.Level==3)
        {
            decoder=Block(hud,-330,-224,660,448,new Color(.016f,.052f,.075f,.99f),.5f,.5f).rectTransform;
            Block(decoder,0,0,660,4,Teal);
            Label(decoder,35,20,600,35,19,Teal,"SECURITY   /   B      +      事故調查授權");
            dialHint=Label(decoder,35,61,590,46,22,Frost);
            recordView=Label(decoder,35,124,590,112,20,Frost,"",Mid);
            Block(decoder,35,253,590,1,Teal);
            selection=Block(decoder,0,274,66,67,new Color(.09f,.4f,.42f)).rectTransform;
            dial=Label(decoder,0,274,660,67,39,Color.white,"",Mid);
            Label(decoder,0,362,660,64,17,Teal,"左右選位    /    上下調整數字     ‧     方向鍵或左搖桿\nA / Enter 驗證        B / Esc 取消",Mid);
            decoder.gameObject.SetActive(false);
        }
        panel = Block(canvas,0,0,0,0,new Color(.015f,.045f,.07f,.48f)).rectTransform;
        Stretch(panel);
        var rail = Block(panel,0,0,610,0,Ink).rectTransform;
        rail.anchorMin = Vector2.zero;
        rail.anchorMax = Vector2.up;
        rail.offsetMin = Vector2.zero;
        rail.offsetMax = new Vector2(610,0);
        Block(rail,74,62,48,4,Teal);
        Label(rail,74,75,510,32,15,Teal,"D G    /    2 0 4 2       +       生物安全局    ‧    地下研究所   V3");
        header = Label(rail,70,112,506,92,55,Frost);
        intro = Label(rail,75,205,524,98,18,Frost);
        for (int i=0;i<buttons.Length;i++)
        {
            var button = buttons[i] = Block(rail,75,326+i*55,450,47,Teal);
            names[i] = Label(button.transform,19,0,418,47,20,Ink);
        }
        footer = Label(rail,75,-74,510,44,15,Teal,"",Left,0,0);
        Label(panel,-342,-80,300,36,16,Frost,"D O O M S D A Y   /   G U A R D I A N",TextAnchor.MiddleRight,1,0);
    }

    void Populate(string title, string description, params string[] choices)
    {
        header.text = title;
        intro.text = description;
        selected = 0;
        length = choices.Length;
        for (int i=0;i<buttons.Length;i++)
        {
            var rect=buttons[i].rectTransform;
            bool mix=length==7;
            Place(rect,75,mix?301+i*47:326+i*55,450,mix?41:47,0,1);
            Place(names[i].rectTransform,19,0,412,mix?41:47,0,1);
            buttons[i].gameObject.SetActive(i<length);
            if (i<length) names[i].text = choices[i];
        }
        footer.text = "方向鍵 / 搖桿 選擇     A / Enter 確認     B / Esc 返回";
        Highlight();
    }

    public void Show(ScreenState mode)
    {
        hud.gameObject.SetActive(mode==ScreenState.Playing);
        panel.gameObject.SetActive(mode!=ScreenState.Playing && mode!=ScreenState.Loading);
        lastMouse = UI.Point.ReadValue<Vector2>();
        repeat = 0;
        switch (mode)
        {
            case ScreenState.Title:
                Populate("末日守護 3D","2042 年，地下實驗室失去聯繫。\n封鎖線已被突破。穿越四區，摧毀感染核心。","開始遊戲","操作說明","設定","離開遊戲");
                break;
            case ScreenState.Controls:
                Populate("操作說明","左搖桿 / WASD 移動       右搖桿 / 滑鼠 轉向\n按住 L3 / Shift 奔跑       LT / 右鍵 瞄準\nRT / 左鍵 射擊      X / R 換彈      Y / E 互動","返回");
                footer.text = "B / C 輕步     Y / E 補給     選單鍵 / Esc 暫停";
                break;
            case ScreenState.Settings:
                Populate("系統設定","左右調整數值，設定會自動儲存。\n使用滑鼠時，點選選項左半減少、右半增加。","","","","","","","返回");
                RefreshSettings();
                break;
            case ScreenState.Pause:
                Populate("已暫停",$"SECTOR   0{run.Level}    /    {Titles[run.Level-1]}\n返回主選單會結束本次行動。","繼續遊戲","操作說明","設定","返回主選單","離開遊戲");
                break;
            case ScreenState.Dead:
                Populate("生命訊號中斷","本區已重新隔離。\n重試會從本區入口恢復，並重置本區任務。","重試本關","返回主選單");
                break;
            case ScreenState.Victory:
                Populate("成功撤離",$"感染核心已摧毀，四區封鎖解除。\n行動時間   {(int)TotalSeconds/60:00} 分 {(int)TotalSeconds%60:00} 秒        陣亡   {Deaths} 次","返回主選單","離開遊戲");
                break;
        }
    }

    public void RefreshSettings()
    {
        names[0].text = $"總音量                     <   {run.Volume*100:0} %   >";
        string[] buses={"背景音樂","遊戲音效","敵人音效","環境音效"};
        for(int i=0;i<buses.Length;i++)
            names[i+2].text=$"{buses[i]}                  <   {run.sound.Gain(i)*100:0} %   >";
        names[1].text = $"視角靈敏度              <   {run.Sensitivity:0.0}   >";
    }

    void Highlight()
    {
        for (int i=0;i<length;i++)
        {
            buttons[i].color = selected==i ? new Color(.08f,.44f,.42f) : new Color(.11f,.18f,.21f);
            names[i].color = selected==i ? Color.white : Frost;
        }
    }

    public void ReadMenu()
    {
        if (UI.Cancel.WasPressedThisFrame() || UI.Pause.WasPressedThisFrame()) { run.Back(); return; }
        var nav = UI.Navigate.ReadValue<Vector2>();
        var mouse = UI.Point.ReadValue<Vector2>();
        bool click = UI.Click.WasPressedThisFrame();
        if (click || (mouse-lastMouse).sqrMagnitude > 1)
        {
            lastMouse = mouse;
            for (int i=0;i<length;i++)
            {
                var rect = buttons[i].rectTransform;
                if (!RectTransformUtility.RectangleContainsScreenPoint(rect,mouse)) continue;
                selected = i;
                Highlight();
                if (click)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,mouse,null,out var local);
                    run.Select(i,local.x<rect.rect.center.x ? -1 : 1);
                    return;
                }
            }
        }
        if (UI.Submit.WasPressedThisFrame()) { run.Select(selected); return; }
        if (nav.sqrMagnitude < .3f) { repeat=0; return; }
        if (Time.unscaledTime < repeat) return;
        repeat = Time.unscaledTime + (repeat==0 ? .35f : .16f);
        if (Mathf.Abs(nav.y) > Mathf.Abs(nav.x))
        {
            selected = (selected+(nav.y>0 ? -1 : 1)+length)%length;
            Highlight();
        }
        else if (run.State==ScreenState.Settings && selected<6) run.Select(selected,nav.x>0 ? 1 : -1);
    }

    void Mark(int index, Vector3 world, string name, Color tint)
    {
        var text = markers[index];
        var pos = run.player.View.WorldToViewportPoint(world);
        var half = canvas.rect.size*.5f;
        float dx = pos.x-.5f;
        if (pos.z<0) dx = dx>0 ? -1 : 1;
        float x = Mathf.Clamp(dx*half.x*2, -half.x+90, half.x-90);
        float y = Mathf.Clamp((pos.z>0 ? pos.y-.5f : 0)*half.y*2,-half.y+116,half.y-156);
        text.rectTransform.anchoredPosition = new Vector2(x-70,y+16);
        text.color = tint;
        string displayed = dx<-.47f ? "<  "+name : dx>.47f ? name+"  >" : name;
        if (text.text!=displayed) text.text=displayed;
    }

    void LateUpdate()
    {
        if (!run || !run.Playing || !run.player.View) return;
        var player = run.player;
        int hp = Mathf.CeilToInt(run.health.currentHealth);
        if (cachedHP!=hp)
        {
            cachedHP = hp;
            vital.color = hp<=35 ? Red : Teal;
            vital.text = $"VITALS    /    {hp:000}   HP";
        }
        bool locked=run.InputHeld;
        if (decoder)
        {
            var p=run.puzzle;
            if (decoder.gameObject.activeSelf!=p.Keypad) decoder.gameObject.SetActive(p.Keypad);
            if (p.Keypad)
            {
                if (dial.text!=p.Entry) dial.text=p.Entry;
                if (recordView.text.Length==0) recordView.text=p.Journal.TrimEnd();
                dialHint.text=p.Hint;
                int spacing=0;
                if (font.GetCharacterInfo(' ',out var space,39) && font.GetCharacterInfo('0',out var zero,39))
                    spacing=space.advance*4+zero.advance;
                selection.anchoredPosition=new Vector2(297+(p.Cursor-1)*(spacing>0?spacing:65),-274);
                return;
            }
            noiseFill.localScale=new Vector3(run.noise.Meter,1,1);
        }
        int bullets = player.ReloadRemaining>0 ? -Mathf.CeilToInt(player.ReloadRemaining*10) : player.Ammo;
        if (cachedAmmo!=bullets || cachedReserve!=player.Reserve)
        {
            cachedAmmo = bullets;
            cachedReserve=player.Reserve;
            ammo.color=bullets>=0 && bullets<=4? Red : Teal;
            ammo.text = bullets<0 ? $"換彈   {-bullets*.1f:0.0} s" : $"{bullets:00}   /   {cachedReserve:000}";
        }
        for (int i=0;i<4;i++)
        {
            var t=reticle[i];
            if (t.gameObject.activeSelf==locked) t.gameObject.SetActive(!locked);
            float gap=8+player.Spread*8;
            t.anchoredPosition=new Vector2(i==0?gap-3:i==2?-gap-3:-1,i==1?-gap+3:i==3?gap+3:1);
        }
        impact.enabled = !locked && run.HitUntil>Time.time;
        var mission = run.mission;
        if (cachedStep!=mission.Progress)
        {
            cachedStep = mission.Progress;
            task.text = mission.IsMissionCompleted ? "封鎖解除  /  進入傳送門" :
                run.Level==3 ? run.puzzle.Objective :
                run.Level==4 ? "摧毀深淵魔神的核心" : $"清除感染者      {cachedStep}  /  {mission.requiredKills}";
            for (int i=0;i<steps.Length;i++)
            {
                steps[i].enabled = i<mission.requiredKills;
                steps[i].color = i<cachedStep ? Teal : new Color(.3f,.42f,.49f);
            }
        }
        int used=0;
        if (mission.IsMissionCompleted && run.gate)
        {
            used=1;
            Mark(0,run.gate.transform.position+Vector3.up*2.5f,"EXIT",Teal);
        }
        else if (run.Level==3)
        {
            for (int i=0;i<run.puzzle.points.Length;i++)
                if (run.puzzle.ShowMark(i))
                    Mark(used++,run.puzzle.points[i].position+Vector3.up*2.2f,IsolationPuzzle.Labels[i],Teal);
        }
        else if (run.Level<=2 && (run.Level==1 || cachedStep>=3 || run.Elapsed>32))
        {
            int i = 0;
            foreach (var enemy in run.enemies)
                if (enemy && !enemy.Dead)
                {
                    used++;
                    Mark(i++,enemy.transform.position+Vector3.up*2.25f,"INFECTED",Red);
                }
        }

        if (!mission.IsMissionCompleted && !locked && (player.Reserve<player.capacity || run.NearDepot))
        {
            SupplyDepot best=null;
            float distance=float.MaxValue;
            foreach (var depot in run.depots)
            {
                float d=(depot.transform.position-player.transform.position).sqrMagnitude;
                if (depot.Remaining==0 && d<distance) { distance=d; best=depot; }
            }
            if (best) Mark(used++,best.transform.position+Vector3.up*1.75f,"+ 補給",Teal);
        }
        for (int i=0;i<markers.Length;i++) markers[i].enabled=i<used;
        if (Time.time < nextText) return;
        nextText = Time.time+.08f;
        banner.text = run.Elapsed<2.8f ? $"0{run.Level}    /    {Titles[run.Level-1]}" : "";
        prompt.text = run.puzzle ? run.puzzle.Prompt : "";
        var cache=run.NearDepot;
        if (prompt.text=="" && cache && !locked)
            prompt.text=cache.Remaining>0 ? $"補給充能  {cache.Remaining} s" : $"[ Y / E ]   補充備彈  +{cache.amount}";
        alert.text = run.NoticeUntil>Time.time ? run.Notice : "";
        status.color = Frost;
        if (run.Level==1)
        {
            int page = (int)(run.Elapsed/4)%3;
            status.text = mission.IsMissionCompleted ? "走進青色標記的黑洞     /     選單鍵或 Esc 暫停" :
                page==0 ? "左搖桿 / WASD 移動      右搖桿 / 滑鼠 轉向      按住 L3 / Shift 奔跑" :
                page==1 ? "按住 LT / 右鍵 瞄準      RT / 左鍵 射擊      X / R 換彈" :
                "Y / E 互動與補給      按住 B / C 輕步      選單鍵 / Esc 暫停";
        }
        if (run.Level==2) status.text = mission.IsMissionCompleted ? "感染源已清除    /    前往出口" : "隔離大廳    /    利用設備阻隔追擊，注意兩側";
        if (run.Level==3)
        {
            var s = run.siren;
            var p = run.puzzle;
            task.text=p.Objective;
            journal.text=p.Authorized ? "" : p.Journal;
            string state=s.Stunned>0 ? $"暈眩   {s.Stunned:0.0} s" : s.Protected>0 ? $"抗性   {s.Protected:0.0} s" :
                s.Tracking ? "追蹤聲源" : s.Listening ? "正在聆聽" : "遊蕩";
            bossName.text=$"警笛頭    /    {state}       韌性   {s.Resolve:0} / {s.maxResolve:0}";
            bossFill.localScale=new Vector3(s.Resolve/s.maxResolve,1,1);
            acoustic.text=$"噪音   /   {(player.Quiet?"輕步":run.noise.Meter>.5f?"已發出強音":"環境監測")}     {run.noise.Meter*100:0} %";
            acoustic.color=run.noise.Meter>.5f ? Red : Teal;
            status.color = p.Escape || s.Listening ? Red : s.Stunned>0 ? Teal : Frost;
            status.text=p.Escape ? $"緊急撤離    /    封鎖倒數   {p.Left:0.0} s" :
                p.ChargingGate ? $"同步中   {p.Charging:0.0} s     /     離開聲源，朝傳送門移動" :
                s.Listening ? "警笛頭正在聆聽    /    停步，或按住 B / C 輕步移動" :
                s.Stunned>0 ? "韌性耗盡    /    立即拉開距離，恢復後短時間免疫" :
                s.Tracking ? "追蹤中    /    遠離最後的聲源，繞過隔間後放慢腳步" :
                "警笛頭無法擊殺    /    耗盡韌性可暈眩 5 秒     ‧     B / C 輕步";
        }
        if (run.Level==4)
        {
            var b = run.boss;
            bossName.text = $"深淵魔神   /   PHASE   0{b.Stage}    {(b.Stage==3?"狂暴":b.Stage==2?"裂變":"降臨")}       {Mathf.CeilToInt(b.HP)} HP";
            bossFill.localScale = new Vector3(b.HP/b.maxHP,1,1);
            bool warning = b.Mode==CoreWarden.Phase.Mark;
            if (caution.gameObject.activeSelf!=warning) caution.gameObject.SetActive(warning);
            if (warning)
            {
                caution.color = b.Danger ? new Color(.8f,.055f,.018f,.85f) : new Color(.02f,.33f,.28f,.88f);
                signal.text = (b.Danger ? "!   立即閃避     " : "已離開危險區     ") + b.Remaining.ToString("0.0") + "  s";
            }
            status.color = warning ? b.Danger ? Red : Teal : Frost;
            status.text = b.Mode==CoreWarden.Phase.Strike ? $"{b.AttackName}   /   避開衝擊區" :
                warning ? $"{b.AttackName}    {b.Remaining:0.0} s    /    {(b.Danger ? b.Attack==CoreWarden.Pattern.Beam?"向左右閃避！":"快離開紅圈！" : "已離開攻擊區")}" :
                b.Mode==CoreWarden.Phase.Exposed ?  $"防護卸除   {b.Remaining:0.0} s    /    射擊發光核心，傷害提升" :
                b.Mode==CoreWarden.Phase.Arrival ? "偵測到空間裂隙    /    深淵魔神正在降臨" :
                b.HP<=0 ? "核心正在崩解" : "瞄準發光核心    /    紅圈出現時向側面移動";
        }
    }

    void OnDestroy() { if (font) Destroy(font); }
}
