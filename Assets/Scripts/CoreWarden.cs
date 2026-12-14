using UnityEngine;
using V=UnityEngine.Vector3;
using Cue=GuardianAudio.Cue;

public sealed class CoreWarden : MonoBehaviour
{
    public enum Phase { Arrival, Rest, Mark, Strike, Exposed, Collapse }
    public enum Pattern { Palm, Spines, Meteors, Beam, Chain, Shock }
    static readonly Pattern[][] Cycles={
        new[]{Pattern.Palm,Pattern.Spines,Pattern.Palm,Pattern.Shock},
        new[]{Pattern.Meteors,Pattern.Beam,Pattern.Chain,Pattern.Palm},
        new[]{Pattern.Shock,Pattern.Beam,Pattern.Meteors,Pattern.Chain,Pattern.Palm}
    };

    [Header("V2 | 深淵魔神")]
    [Min(100)] public float maxHP=3000;
    [Min(1)] public float entrance=3.9f, deathTime=3;
    [Min(.05f)] public float armour=.32f, coreScale=1.45f, exposedScale=1.52f;
    [Tooltip("三階段蓄力秒數")] public V charge=new V(2.15f,1.9f,1.62f);
    [Tooltip("三階段輸出秒數")] public V opening=new V(3.65f,3.25f,2.75f);
    [Tooltip("三階段休息秒數")] public V rest=new V(1.25f,1,.65f);
    [Min(1)] public float palmRadius=3.6f, spikeRadius=2.05f, meteorRadius=2.65f, beamWidth=3.1f, shockRadius=6.4f;
    [Min(1)] public float palmDamage=32, spikeDamage=21, meteorDamage=26, beamDamage=30, shockDamage=32;
    public Collider weakPoint;
    public Renderer iris;
    public Material hot, exposed, struck;
    public AbyssRig rig;
    public float HP { get; private set; }
    public Phase Mode { get; private set; }
    public Pattern Attack { get; private set; }
    public bool Cinematic => Mode==Phase.Arrival || Mode==Phase.Collapse;
    public float Remaining => Mathf.Max(0,duration-clock);
    public float Fraction => Mathf.Clamp01(clock/duration);
    public int Stage => HP>maxHP*.7f?1:HP>maxHP*.3f?2:3;
    public bool Danger => (Mode==Phase.Mark || Mode==Phase.Strike) && Inside(run.player.transform.position);
    public int Count { get; private set; }
    public int Hand => hand;
    public float Radius { get; private set; }
    public readonly V[] Targets=new V[7];
    public string AttackName => Attack switch
    {
        Pattern.Palm=>"魔掌重壓", Pattern.Spines=>"裂地尖刺", Pattern.Meteors=>"天火墜落",
        Pattern.Beam=>"焚滅光束",Pattern.Chain=>"連環地刺",_=>"深淵衝擊波"
    };

    GuardianRun run;
    int observedStage, cycle, hand, series;
    float duration=1, clock, flashUntil;
    bool hit;
    void Awake() { HP=maxHP; }

    void Start()
    {
        run=GuardianRun.Active;
        observedStage=1;
        rig.Initialize(this,run);
        Enter(Phase.Arrival,entrance);
        run.sound.Play(Cue.Roar);
        run.player.viewModel.gameObject.SetActive(false);
    }

    public bool Hit(float damage,Collider target)
    {
        if (!run || !run.Playing || Cinematic || damage<=0 || HP<=0) return false;
        float scale=Mode==Phase.Exposed ? exposedScale : armour;
        HP=Mathf.Max(0,HP-damage*scale*(target==weakPoint?coreScale:1));
        flashUntil=Time.time+.08f;
        if (HP<=0)
        {
            rig.Clear();
            Enter(Phase.Collapse,deathTime);
            run.player.viewModel.gameObject.SetActive(false);
            run.sound.Play(Cue.Roar);
            run.sound.Play(Cue.Rift);
            rig.Burst(weakPoint.transform.position,145);
        }
        else if (Stage!=observedStage)
        {
            observedStage=Stage;
            cycle=0;
            run.sound.Intensity(Stage);
            run.sound.Play(Stage==3 ? Cue.Roar : Cue.Rift);
            run.Notify(Stage==3?"第三階段   /   深淵狂暴":"第二階段   /   裂隙擴張",2.2f);
            rig.Burst(weakPoint.transform.position,95);
        }
        return true;
    }

    void Enter(Phase next,float time)
    {
        Mode=next;
        clock=0;
        duration=Mathf.Max(.05f,time);
    }

    void Mark(bool repeat=false)
    {
        if (!repeat)
        {
            var cycleList=Cycles[Stage-1];
            Attack=cycleList[cycle++%cycleList.Length];
            series=Attack==Pattern.Chain ? Stage==3?3:2 : 1;
            if (Attack==Pattern.Palm) hand=1-hand;
        }
        var center=run.player.transform.position;
        center.y=.062f;
        Count=Attack switch { Pattern.Meteors=>Stage==3?7:5,Pattern.Spines=>5,Pattern.Chain=>3,_=>1 };
        Radius=Attack switch
        {
            Pattern.Palm=>palmRadius,Pattern.Meteors=>meteorRadius,Pattern.Beam=>beamWidth*.5f,
            Pattern.Shock=>Stage==3?shockRadius:shockRadius*.8f,_=>spikeRadius
        };
        Targets[0]=center;
        for(int i=1;i<Count;i++)
        {
            float theta=Attack==Pattern.Meteors?cycle*33+(i-1)*360f/(Count-1):series*26+(i-1)*360f/(Count-1);
            Targets[i]=center+Quaternion.Euler(0,theta,0)*V.forward*(Radius*2.17f);
        }
        float windup=charge[Stage-1];
        if (repeat) windup=1.18f;
        if (Attack==Pattern.Shock) windup=Mathf.Max(windup,Radius/3.8f+.33f);
        Enter(Phase.Mark,Mathf.Max(1.1f,windup));
        run.sound.Play(Cue.Charge);
        rig.Prepare();
    }

    bool Inside(V p)
    {
        if (Attack==Pattern.Beam) return Mathf.Abs(p.x-Targets[0].x)<=Radius;
        p.y=Targets[0].y;
        for(int i=0;i<Count;i++)
            if ((Targets[i]-p).sqrMagnitude<=Radius*Radius) return true;
        return false;
    }

    void Resolve()
    {
        if (hit || !Inside(run.player.transform.position)) return;
        if (Attack==Pattern.Shock)
        {
            V p=run.player.transform.position;
            p.y=Targets[0].y;
            if ((p-Targets[0]).magnitude>Radius*Fraction+.22f) return;
        }
        hit=true;
        run.health.TakeDamage(Attack switch{
            Pattern.Palm=>palmDamage,Pattern.Meteors=>meteorDamage,Pattern.Beam=>beamDamage,
            Pattern.Shock=>shockDamage,_=>spikeDamage
        });
    }

    void Strike()
    {
        hit=false;
        Enter(Phase.Strike,Attack==Pattern.Shock?.89f:Attack==Pattern.Beam?.74f:.54f);
        rig.Impact();
        run.player.Shake(Attack==Pattern.Beam?.42f:.9f,.36f);
        run.sound.Play(Attack==Pattern.Beam?Cue.Beam:Attack==Pattern.Shock?Cue.Tremor:Cue.Crash);
        Resolve();
    }

    void Update()
    {
        if (!run.Playing) return;
        clock+=Time.deltaTime;
        iris.sharedMaterial=Time.time<flashUntil?struck:Mode==Phase.Exposed?exposed:hot;
        rig.Animate();
        if (Mode==Phase.Strike && (Attack==Pattern.Beam || Attack==Pattern.Shock)) Resolve();
        if (Remaining>0) return;
        switch(Mode)
        {
            case Phase.Arrival:
                run.player.playerCamera.localRotation=Quaternion.identity;
                run.player.viewModel.gameObject.SetActive(true);
                Enter(Phase.Rest,1.5f);
                break;
            case Phase.Rest: Mark(); break;
            case Phase.Mark: Strike(); break;
            case Phase.Strike:
                rig.Clear();
                if (--series>0) { Mark(true); break; }
                run.sound.Play(Cue.Ready);
                Enter(Phase.Exposed,opening[Stage-1]);
                break;
            case Phase.Exposed: Enter(Phase.Rest,rest[Stage-1]); break;
            case Phase.Collapse: run.Victory(); break;
        }
    }
}
