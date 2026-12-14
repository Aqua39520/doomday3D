using UnityEngine;
using UI=GuardianInput;

// 0,1 fuse cases; 2 breaker; 3..5 research archives; 6 security; 7 extraction.
public sealed class IsolationPuzzle : MonoBehaviour
{
    public Transform[] points;
    public Renderer[] lamps;
    public GameObject[] fuseModels;
    public Light[] workLights;
    public Material lit;
    [Min(2)] public float reach=2.45f;
    [Min(2)] public float chargeTime=10;
    [Min(25)] public float evacuationTime=42;
    public bool Keypad { get; private set; }
    public int Cursor { get; private set; }
    public int Nearby { get; private set; }=-1;
    public int Fuses { get; private set; }
    public int Records { get; private set; }
    public bool Powered => complete[2];
    public bool Authorized => complete[6];
    public bool Escape => complete[7];
    public float Left => Mathf.Max(0,deadline-Time.time);
    public float Charging => Mathf.Max(0,openAt-Time.time);
    public bool ChargingGate => openAt>0 && !Escape;
    public string Journal { get; private set; }="";
    public string Hint { get; private set; }="";
    public string Entry => $"{digits[0]}    {digits[1]}    {digits[2]}";
    public readonly static string[] Labels={"西庫 保險絲","東庫 保險絲","A 總電源","病理檔案","低溫檔案","觀測檔案","B 安全控制","C 閘門同步"};
    readonly bool[] complete=new bool[8];
    readonly int[] digits=new int[3], samples=new int[3];
    readonly string[] stamps={"07:42","06:18","09:05"};
    readonly string[] events={"血清失效","樣本入庫","隔離破裂"};
    GuardianRun run;
    float repeat,deadline,openAt,lastHelp;
    int debounce;
    public string Objective => Escape ? "撤離  /  進入傳送門" :
        ChargingGate ? "維持同步，準備撤離" :
        Authorized ? "啟動 C 區閘門同步" :
        Records==3 ? "破解 B 區安全控制" :
        Powered ? $"收集研究紀錄   {Records} / 3" :
        Fuses==2 ? "在 A 區恢復電力" : $"蒐集保險絲   {Fuses} / 2";

    public string Prompt => Nearby<0 || ChargingGate || Escape ? "" : "[ Y / E ]  "+Labels[Nearby];
    public bool CanUse(int id)
    {
        if (complete[id] || ChargingGate) return false;
        if (id<2) return true;
        if (id==2) return Fuses==2;
        if (id<6) return Powered;
        return id==6 ? Records==3 : Authorized;
    }

    void Start()
    {
        run=GuardianRun.Active;
        int first=Random.Range(1,10);
        samples[0]=first;
        samples[1]=(first+Random.Range(1,5))%10;
        samples[2]=(first+Random.Range(5,10))%10;
        foreach (var l in workLights) l.enabled=false;
        lastHelp=Time.time;
    }

    public bool ShowMark(int id)
    {
        if (!CanUse(id)) return false;
        return id==2 || id>=6 || Time.time-lastHelp>13 ||
            (points[id].position-run.player.transform.position).sqrMagnitude<90;
    }

    public void Tick()
    {
        if (Escape)
        {
            if (Left<=0) run.health.TakeDamage(run.health.maxHealth+1);
            return;
        }
        if (ChargingGate)
        {
            if (Charging<=0)
            {
                deadline=Time.time+evacuationTime;
                Finish(7);
                run.sound.Play(GuardianAudio.Cue.Rift);
            }
            return;
        }
        Nearby=-1;
        float best=reach*reach;
        for (int i=0;i<points.Length;i++)
        {
            if (complete[i]) continue;
            float d=(points[i].position-run.player.transform.position).sqrMagnitude;
            if (d>best || !run.CanReach(points[i],i<2?.85f:1.36f)) continue;
            best=d;
            Nearby=i;
        }
        if (Nearby<0 || !UI.Interact.WasPressedThisFrame()) return;
        int id=Nearby;
        if (!CanUse(id)) { run.Notify(Objective); return; }
        if (id==6)
        {
            Keypad=true;
            Time.timeScale=0;
            AudioListener.pause=true;
            debounce=Time.frameCount+1;
            Cursor=0;
            repeat=0;
            Hint="依事件時間從最新到最早輸入三個樣本編號";
            return;
        }
        if (id==7)
        {
            openAt=Time.time+chargeTime;
            run.noise.EmitSound(points[7].position,55);
            run.sound.Play(GuardianAudio.Cue.Charge);
            run.Notify("同步訊號已暴露位置，先離開控制台",3);
            Nearby=-1;
            return;
        }
        Finish(id);
    }

    void Finish(int id)
    {
        complete[id]=true;
        lamps[id].sharedMaterial=lit;
        Nearby=-1;
        lastHelp=Time.time;
        if (id<2)
        {
            Fuses++;
            fuseModels[id].SetActive(false);
            run.Notify($"保險絲已收納    {Fuses} / 2");
        }
        else if (id==2)
        {
            foreach (var l in workLights) l.enabled=true;
            run.Notify("供電恢復   /   找出三份事故紀錄");
        }
        else if (id<6)
        {
            int i=id-3;
            Records++;
            Journal+=$"{stamps[i]}   {events[i]}     樣本 {samples[i]}\n";
            run.Notify($"{events[i]}   /   已加入左側紀錄");
        }
        else if (id==6) run.Notify("驗證成功   /   前往 C 區");
        run.noise.EmitSound(points[id].position,id==2 || id>=6 ? 55 : id<2?7:14);
        run.sound.Play(GuardianAudio.Cue.Fuse);
        run.mission.RegisterTerminal();
    }

    void Close()
    {
        Keypad=false;
        AudioListener.pause=false;
        Time.timeScale=1;
        run.SuppressInput();
    }

    public void ReadCode()
    {
        if (Time.frameCount<=debounce) return;
        if (UI.Cancel.WasPressedThisFrame() || UI.Pause.WasPressedThisFrame()) {Close();return;}
        if (UI.Submit.WasPressedThisFrame())
        {
            if (digits[0]==samples[2] && digits[1]==samples[0] && digits[2]==samples[1])
            {
                Close();
                Finish(6);
            }
            else
            {
                Close();
                run.noise.EmitSound(points[6].position,55);
                run.Notify("錯誤警報！從最新事件往回讀，保留已輸入的數字",3);
                run.sound.Play(GuardianAudio.Cue.Warning);
            }
            return;
        }
        var axis=UI.Navigate.ReadValue<Vector2>();
        if (axis.sqrMagnitude<.31f) { repeat=0;return; }
        if (Time.unscaledTime<repeat) return;
        repeat=Time.unscaledTime+(repeat==0?.34f:.14f);
        if (Mathf.Abs(axis.x)>Mathf.Abs(axis.y)) Cursor=(Cursor+(axis.x>0?1:2))%3;
        else digits[Cursor]=(digits[Cursor]+(axis.y>0?1:9))%10;
        run.sound.Play(GuardianAudio.Cue.Hit);
    }
}
