using UnityEngine;
using V=UnityEngine.Vector3;
using Phase=CoreWarden.Phase;
using Pattern=CoreWarden.Pattern;

// All telegraphs, trails and strikes reuse scene instances. Physics uses CoreWarden.Targets.
public sealed class AbyssRig : MonoBehaviour
{
    public Transform body,head,jaw,heart,rift,beamLane,shock,beam,beamFlare;
    public Transform[] hands,upperArms,forearms,marks,timers,stones,spikes,fragments;
    public TrailRenderer[] tails;
    public Renderer[] eyes;
    public ParticleSystem sparks,convergence,smoke,cinders;
    public LineRenderer[] arcs;
    public Light[] lights;
    public Light heartLight;
    public Color calm=new Color(.53f,.14f,1), rage=new Color(1,.035f,.075f);
    public Material purple,scarlet;
    public Transform[] bands;
    CoreWarden b;
    GuardianRun run;
    readonly V[] homes=new V[2];
    V[] floatHome;
    readonly V[] bolt=new V[15];
    V headHome,jawHome;
    int lastStage;
    float nextLightning;

    public void Initialize(CoreWarden warden,GuardianRun owner)
    {
        b=warden;
        run=owner;
        headHome=head.localPosition;
        jawHome=jaw.localPosition;
        floatHome=new V[fragments.Length];
        for (int i=0;i<floatHome.Length;i++) floatHome[i]=fragments[i].position;
        for (int i=0;i<2;i++) homes[i]=hands[i].position;
        Clear();
        body.position=V.down*14;
        smoke.Play();
        cinders.Play();
        // Contact damage is resolved exclusively by the marked areas. An animated palm must not trap the controller.
        var player=run.player.GetComponent<CharacterController>();
        foreach (var collider in GetComponentsInChildren<Collider>())
            Physics.IgnoreCollision(player,collider);
    }

    public void Clear()
    {
        foreach (var t in marks) t.gameObject.SetActive(false);
        foreach (var t in spikes) t.gameObject.SetActive(false);
        foreach (var t in stones) t.gameObject.SetActive(false);
        beamLane.gameObject.SetActive(false);
        beam.gameObject.SetActive(false);
        beamFlare.gameObject.SetActive(false);
        shock.gameObject.SetActive(false);
        convergence.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void Prepare()
    {
        convergence.transform.position=b.weakPoint.transform.position-V.forward;
        convergence.Play();
        if (b.Attack==Pattern.Beam)
        {
            beamLane.gameObject.SetActive(true);
            beamLane.position=new V(b.Targets[0].x,.065f,-3.35f);
            beamLane.localScale=new V(b.Radius,1,1);
            return;
        }
        for (int i=0;i<b.Count;i++)
        {
            var t=marks[i];
            t.position=b.Targets[i];
            t.localScale=V.one*b.Radius;
            t.gameObject.SetActive(true);
            timers[i].localScale=V.one;
            if (b.Attack==Pattern.Meteors)
            {
                stones[i].position=t.position+V.up*13;
                stones[i].gameObject.SetActive(true);
                tails[i].Clear();
            }
        }
    }

    public void Burst(V point,int count)
    {
        sparks.transform.position=point;
        sparks.Emit(count);
    }

    public void Impact()
    {
        convergence.Stop();
        if (b.Attack==Pattern.Beam)
        {
            beam.gameObject.SetActive(true);
            beamFlare.gameObject.SetActive(true);
        }
        if (b.Attack==Pattern.Shock)
        {
            shock.position=b.Targets[0];
            shock.localScale=V.one*.02f;
            shock.gameObject.SetActive(true);
        }
        for (int i=0;i<b.Count;i++)
        {
            Burst(b.Targets[i],b.Count==1?98:38);
            if (b.Attack==Pattern.Spines || b.Attack==Pattern.Chain)
            {
                spikes[i].position=b.Targets[i];
                spikes[i].localScale=new V(1,.01f,1);
                spikes[i].gameObject.SetActive(true);
            }
        }
    }

    static void Link(Transform t,V start,V end,float width=1)
    {
        V d=end-start;
        t.position=start;
        if (d.sqrMagnitude>.001f) t.up=d.normalized;
        t.localScale=new V(width,d.magnitude,width);
    }

    public void Animate()
    {
        float u=b.Fraction, now=Time.time;
        bool mark=b.Mode==Phase.Mark, strike=b.Mode==Phase.Strike;
        bool intro=b.Mode==Phase.Arrival, dying=b.Mode==Phase.Collapse;
        float weight=intro ? 1-Mathf.SmoothStep(0,1,u*1.5f) : dying?u*u:0;
        float roar=intro||dying ? Mathf.Sin(u*Mathf.PI) : mark?u:0;
        body.position=V.up*(.2f*Mathf.Sin(now*1.82f)-weight*15);
        head.localPosition=headHome+new V(.23f*Mathf.Sin(now),.26f*roar,.23f*Mathf.Cos(now));
        head.localRotation=Quaternion.Euler(-roar*14,
            Mathf.Clamp(-run.player.transform.position.x*1.6f,-23,23),Mathf.Sin(now*1.6f)*3);
        jaw.localPosition=jawHome-V.up*(roar*.58f+.055f*Mathf.Sin(now*4));
        heart.Rotate(V.forward,(b.Stage*16+9)*Time.deltaTime);
        float bloom=1+.065f*Mathf.Sin(now*7)+.18f*roar;
        heart.localScale=V.one*bloom;
        heartLight.color=b.Mode==Phase.Exposed?Color.cyan:b.Stage==3?rage:calm;
        heartLight.intensity=14+roar*55;
        for (int i=0;i<2;i++)
        {
            float side=i==0?-1:1;
            V pivot=new V(side*6.6f,6.1f,11.3f)+body.position;
            V idle=homes[i]+new V(Mathf.Sin(now*1.21f+i)*.44f,Mathf.Cos(now*1.47f+i)*.26f-weight*12,0);
            V pos=idle;
            float tilt=0;
            if (i==b.Hand && b.Attack==Pattern.Palm && (mark||strike))
            {
                V end=b.Targets[0]+V.up*1.37f;
                var apex=V.Lerp(idle,end,.85f)+V.up*8.1f;
                float drop=Mathf.InverseLerp(.72f,1,u);
                pos=mark ? V.Lerp(V.Lerp(idle,apex,Mathf.SmoothStep(0,1,u*1.55f)),end,drop*drop) :
                    V.Lerp(end,idle,Mathf.SmoothStep(0,1,u));
                tilt=mark ? Mathf.SmoothStep(0,1,u*1.55f):1-u;
            }
            else if (mark && b.Attack!=Pattern.Palm) pos+=V.up*(u*2.6f);
            else if (strike && b.Attack!=Pattern.Palm) pos+=V.up*((1-u)*2.6f);
            hands[i].position=pos;
            hands[i].rotation=Quaternion.Euler(-24*tilt,side*7,side*(8+21*tilt));
            V elbow=V.Lerp(pivot,pos,.51f)+new V(side*2.25f,1.25f,1.75f);
            Link(upperArms[i],pivot,elbow);
            Link(forearms[i],elbow,pos);
        }
        if (intro || dying)
        {
            var camera=run.player.playerCamera;
            run.player.transform.rotation=Quaternion.Slerp(run.player.transform.rotation,
                Quaternion.LookRotation(V.ProjectOnPlane(new V(0,0,10)-run.player.transform.position,V.up)),Time.deltaTime*5);
            float aim=Mathf.Atan2(6,Mathf.Max(3,10-run.player.transform.position.z))*Mathf.Rad2Deg;
            camera.localRotation=Quaternion.Euler(-aim*(dying?1:Mathf.Sin(u*Mathf.PI))+.56f*Mathf.Sin(now*49)*roar,0,0);
            if (dying) Burst(new V(Mathf.Sin(now*23)*4,6+Mathf.Cos(now*7)*4,7),4);
        }

        if (mark)
        {
            for (int i=0;i<b.Count;i++)
            {
                timers[i].localScale=V.one*Mathf.Max(.04f,1-u);
                if (b.Attack==Pattern.Meteors)
                {
                    float fall=Mathf.InverseLerp(.45f,1,u);
                    stones[i].position=b.Targets[i]+V.up*(13-12.32f*fall*fall);
                    stones[i].Rotate(0,Time.deltaTime*125,Time.deltaTime*87);
                }
            }
        }
        if (strike)
        {
            if (b.Attack==Pattern.Beam)
            {
                float x=b.Targets[0].x;
                V hinge=new V(x,1.2f,7.5f);
                Link(beam,hinge,new V(x,1.2f,-14.5f),b.Radius*(.79f+.11f*Mathf.Sin(now*73)));
                Link(beamFlare,b.weakPoint.transform.position,hinge,.62f);
            }
            if (b.Attack==Pattern.Shock)
                shock.localScale=new V(1,.48f,1)*Mathf.Max(.01f,u*b.Radius);
            for (int i=0;i<b.Count;i++)
            {
                if (b.Attack==Pattern.Meteors) stones[i].position=b.Targets[i]+V.up*(.68f-2*u);
                if (b.Attack==Pattern.Spines || b.Attack==Pattern.Chain)
                    spikes[i].localScale=new V(1,Mathf.Max(.03f,Mathf.Min(u*4,(1-u)*3)),1);
            }
        }
        rift.localScale=V.one*(dying?Mathf.Max(.005f,1-u*u):intro?Mathf.SmoothStep(.22f,1,u*3):1);
        if (b.Stage==3 && lastStage!=3)
        {
            var fire=cinders.emission;
            fire.rateOverTime=79;
            var motion=cinders.velocityOverLifetime;
            motion.y=2.7f;
        }
        lastStage=b.Stage;
        var tint=b.Stage==3?rage:b.Stage==2?Color.Lerp(calm,rage,.58f):calm;
        foreach (var lamp in lights)
        {
            lamp.color=tint;
            lamp.intensity=(b.Stage*9+12)*(1+roar)+Mathf.Sin(now*7)*4;
        }
        foreach (var band in bands) band.Rotate(0,0,Time.deltaTime*(b.Stage*8+7));
        for (int i=0;i<floatHome.Length;i++)
        {
            fragments[i].position=floatHome[i]+V.up*(Mathf.Sin(now*(.52f+i*.025f)+i)*.55f+roar);
            fragments[i].Rotate(13*Time.deltaTime,23*Time.deltaTime,0);
        }
        if (now>=nextLightning)
        {
            nextLightning=now+(b.Stage==3?.067f:.13f);
            for (int i=0;i<arcs.Length;i++)
            {
                var arc=arcs[i];
                arc.enabled=mark || dying || intro || i<b.Stage;
                if (!arc.enabled) continue;
                V start=b.weakPoint.transform.position;
                V end=new V((i%2==0?-1:1)*(8+i),6+6*Mathf.Sin(now*2+i),11);
                if (mark && b.Attack==Pattern.Beam) end=new V(b.Targets[0].x,1,7);
                for (int j=0;j<bolt.Length;j++)
                    bolt[j]=V.Lerp(start,end,j/14f)+(j>0 && j<14?Random.insideUnitSphere*.52f:V.zero);
                arc.SetPositions(bolt);
                arc.sharedMaterial=i%2==0?purple:scarlet;
            }
        }
    }
}
