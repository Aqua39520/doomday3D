using UnityEngine;
using UnityEngine.Audio;
using State=GuardianRun.ScreenState;
using Pattern=CoreWarden.Pattern;

// One owner per scene. Only layers of the same composition share a DSP start time.
[DefaultExecutionOrder(-50)]
public sealed class GuardianAudio : MonoBehaviour
{
    public enum Cue { Hit, Ready, Warning, Load, Stun, Hurt, Crash, Listen, Hunt, Reboot, Roar, Charge, Beam, Rift, Tremor, Fuse, Triumph, Windup }
    public enum Mood { Exploration, Listening, Pursuit, Search, Stunned }
    public SectorMix score;
    public Mood Current { get; private set; }
    public float PursuitWeight { get; private set; }
    public float DrumWeight { get; private set; }
    public float ChoirWeight { get; private set; }
    public AudioClip LastStrike { get; private set; }
    public int Contacts { get; private set; }
    public int Footfalls { get; private set; }
    public int ShockReleases { get; private set; }
    public bool VictoryStarted => finale && finale.clip==score.victory;
    public bool Charging => charging;
    public float MusicLevel => theme ? theme.volume : 0;
    public bool Routed => score && theme && theme.outputAudioMixerGroup==score.music &&
        air && air.outputAudioMixerGroup==score.ambient && notice.outputAudioMixerGroup==score.sfx &&
        run.player.audioSource.outputAudioMixerGroup==score.sfx && impact.outputAudioMixerGroup==score.enemy;
    static readonly string[] Buses={"Music","SFX","Enemy","Ambient"};
    readonly float[] gains=new float[4];
    readonly AudioClip[] bank=new AudioClip[17];
    readonly AudioSource[] effects=new AudioSource[4];
    readonly AudioSource[] local=new AudioSource[4];
    int effectIndex,localIndex;
    GuardianRun run;
    AudioSource theme,air,pursuit,drums,choir,finale,notice,steps,alert,chargingVoice,impact,call,breath;
    AudioSource broadcast,scan,siren,stomp;
    UnityEngine.AI.NavMeshAgent agent;
    float intro,duck=1,releaseDuck,listen=1,footDistance,stepAt,untilHit,timeToExit=1;
    bool charging;
    const int Rate=22050;
    const float Tau=2*Mathf.PI;

    public float Gain(int channel) => gains[channel];
    public void Adjust(int channel,int direction)
    {
        gains[channel]=Mathf.Clamp01(gains[channel]+direction*.05f);
        PlayerPrefs.SetFloat("DG."+Buses[channel],gains[channel]);
        ApplyLevels();
    }

    public static float Decibels(float gain) => gain<=.0001f?-80:Mathf.Max(-80,20*Mathf.Log10(gain));
    public void ApplyLevels()
    {
        AudioListener.volume=run.Volume<=0 ? 0:1;
        SetLevel("Master",run.Volume);
        for(int i=0;i<4;i++) SetLevel(Buses[i],gains[i]);
    }
    void SetLevel(string channel,float value)
    {
        if (!score.mixer.SetFloat(channel,Decibels(value))) Debug.LogError("Unbound audio bus "+channel,this);
    }

    AudioSource Source(string label,AudioMixerGroup bus,Transform follow=null,bool world=false)
    {
        var t=new GameObject(label).transform;
        t.SetParent(follow?follow:transform,false);
        var a=t.gameObject.AddComponent<AudioSource>();
        Configure(a,bus,world);
        return a;
    }

    void Configure(AudioSource a,AudioMixerGroup bus,bool world)
    {
        a.outputAudioMixerGroup=bus;
        a.playOnAwake=false;
        a.spatialBlend=world?1:0;
        a.rolloffMode=AudioRolloffMode.Linear;
        a.minDistance=score.minDistance;
        a.maxDistance=Mathf.Max(a.minDistance+1,score.maxDistance);
        a.dopplerLevel=0;
        a.spread=world?23:0;
        a.priority=world?84:115;
        a.volume=0;
    }

    AudioSource Loop(AudioClip clip,AudioMixerGroup bus,double start,Transform follow=null)
    {
        var a=Source(clip.name,bus,follow,follow!=null);
        a.loop=true;
        a.clip=clip;
        a.PlayScheduled(start);
        return a;
    }

    void Awake()
    {
        run=GetComponent<GuardianRun>();
        if(!score) { Debug.LogError("Missing V3 sector mix",this); enabled=false; return; }
        for(int i=0;i<4;i++) gains[i]=Mathf.Clamp01(PlayerPrefs.GetFloat("DG."+Buses[i],score.Default(i)));
        MakeFeedback();
        notice=Source("Interface",score.sfx);
        notice.ignoreListenerPause=true;
        steps=Source("Player soles",score.sfx);
        for(int i=0;i<effects.Length;i++)
        {
            effects[i]=Source("Feedback "+i,score.sfx);
            local[i]=Source("Infected "+i,score.enemy,null,true);
        }
        impact=Source("Impact",score.enemy);
        chargingVoice=Source("Telegraph",score.enemy);
        chargingVoice.priority=12;
        impact.priority=32;
        call=Source("Vocal",score.enemy);
        finale=Source("Extraction",score.music);
        finale.ignoreListenerPause=true;
        run.player.audioSource.outputAudioMixerGroup=score.sfx;
    }

    void Start()
    {
        ApplyLevels();
        double sync=AudioSettings.dspTime+.16;
        theme=Loop(score.theme,score.music,sync);
        air=Loop(score.ambience,score.ambient,sync);
        if(run.siren)
        {
            var root=run.siren.transform;
            agent=root.GetComponent<UnityEngine.AI.NavMeshAgent>();
            pursuit=Loop(score.pursuit,score.music,sync);
            broadcast=Loop(score.broadcast,score.enemy,sync,root);
            scan=Loop(score.scanner,score.enemy,sync,root);
            siren=Loop(score.klaxon,score.enemy,sync,root);
            stomp=Source("Footfalls",score.enemy,root,true);
            foreach(var a in new[]{broadcast,scan,siren,stomp,impact,chargingVoice,call})
            {
                a.transform.SetParent(root,false);
                a.transform.localPosition=Vector3.up*(a==stomp?.025f:.15f);
                Configure(a,score.enemy,true);
            }
            chargingVoice.priority=12;
            impact.priority=21;
        }
        if(run.boss)
        {
            drums=Loop(score.drums,score.music,sync);
            choir=Loop(score.choir,score.music,sync);
            breath=Loop(score.breath,score.enemy,sync,run.boss.rig.head);
            breath.spatialBlend=.54f;
        }
    }

    static float Approach(float from,float to,float seconds,float dt) =>
        Mathf.MoveTowards(from,to,dt/Mathf.Max(.015f,seconds));
    static void Blend(AudioSource a,float to,float dt) =>
        a.volume=Mathf.MoveTowards(a.volume,to,dt*1.96f);

    void LateUpdate()
    {
        var state=run.State;
        bool exit=state==State.Loading;
        if(state==State.Dead || state==State.Victory || (AudioListener.pause && !exit)) return;
        float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
        if(exit) timeToExit=Approach(timeToExit,0,.35f,dt);
        intro=Approach(intro,1,score.fadeIn,dt);
        if(run.siren && !exit) FollowSiren(dt);
        bool collapse=run.boss && run.boss.Mode==CoreWarden.Phase.Collapse;
        if(collapse) timeToExit=Approach(timeToExit,0,1.1f,dt);
        float headroom=charging || Time.unscaledTime<releaseDuck ? score.warningMusic : 1;
        duck=Approach(duck,headroom,headroom<duck?.13f:.82f,dt);
        float master=intro*timeToExit;
        float bed=master*duck*listen;
        air.volume=master*score.ambientGain*Mathf.Lerp(.53f,1,listen);
        if(run.boss)
        {
            DrumWeight=Approach(DrumWeight,run.boss.Stage>=2?1:0,score.stageFade,dt);
            ChoirWeight=Approach(ChoirWeight,run.boss.Stage>=3?1:0,score.stageFade,dt);
            bed/=1+.12f*DrumWeight+.12f*ChoirWeight;
            drums.volume=bed*DrumWeight*score.drumGain;
            choir.volume=bed*ChoirWeight*score.choirGain;
            breath.volume=master*score.breathGain*(charging?.32f:1);
        }
        float angle=PursuitWeight*Mathf.PI*.5f;
        theme.volume=bed*score.themeGain*Mathf.Cos(angle);
        if(pursuit) pursuit.volume=bed*score.pursuitGain*Mathf.Sin(angle);
    }

    void FollowSiren(float dt)
    {
        var s=run.siren;
        // Searching keeps Tracking true in V2.1, so the narrower state has priority.
        Current=s.Stunned>0 ? Mood.Stunned : s.Searching ? Mood.Search : s.Tracking ? Mood.Pursuit :
            s.Listening ? Mood.Listening : Mood.Exploration;
        bool hunt=Current==Mood.Pursuit, search=Current==Mood.Search, listening=Current==Mood.Listening;
        bool stunned=Current==Mood.Stunned;
        float goal=hunt?1:search?score.searchLevel:0;
        PursuitWeight=Approach(PursuitWeight,goal,hunt?score.pursuitIn:stunned?.48f:search?1:score.pursuitOut,dt);
        listen=Approach(listen,stunned?score.stunLevel:listening?score.listeningLevel:search?.78f:1,hunt?.25f:.56f,dt);
        Blend(broadcast,stunned || hunt || listening ? 0:score.idleGain,dt);
        Blend(scan,listening?score.listenGain:search?score.listenGain*.46f:0,dt);
        Blend(siren,hunt?score.chaseGain*(charging?.23f:1):search?score.chaseGain*.22f:0,dt);
        float speed=agent && agent.isOnNavMesh ? agent.velocity.magnitude:0;
        if(stunned || listening || search || speed<.2f) {footDistance=0;return;}
        footDistance+=speed*Time.deltaTime;
        if(footDistance>=score.strideLength && Time.time>=stepAt)
        {
            footDistance=0;
            stepAt=Time.time+.28f;
            Footfalls++;
            Trigger(stomp,score.stride,score.strideGain,Footfalls%2==0?.93f:1.035f);
        }
    }

    static void Trigger(AudioSource a,AudioClip clip,float gain,float pitch=1)
    {
        if(!clip || !a)return;
        a.Stop();
        a.loop=false;
        a.clip=clip;
        a.pitch=pitch;
        a.volume=gain;
        a.Play();
    }
    void Warn(AudioClip clip,float duration,float gain)
    {
        charging=true;
        Trigger(chargingVoice,clip,gain,Mathf.Clamp(clip.length/Mathf.Max(.1f,duration),.4f,2.4f));
    }
    void EndWarning()
    {
        chargingVoice.Stop();
        charging=false;
        releaseDuck=Time.unscaledTime+.32f;
    }

    public void PlayerStep(bool quiet,bool sprint)
    {
        Trigger(steps,score.bootstep,score.stepGain*(quiet?.27f:sprint?1:.72f),sprint?1.08f:.94f);
    }
    public void Infected(Vector3 point,bool swing)
    {
        var a=local[localIndex++%local.Length];
        a.transform.position=point+Vector3.up*1.4f;
        Trigger(a,swing?score.skid:score.gasp,score.infectedGain,.92f+.04f*(localIndex%5));
    }

    public void Spatial(Cue cue, AudioSource source)
    {
        if(!alert)
        {
            alert=source;
            Configure(alert,score.enemy,true);
            alert.priority=16;
        }
        switch(cue)
        {
            case Cue.Hunt:
                Contacts++;
                Trigger(alert,score.contact,score.contactGain);
                releaseDuck=Time.unscaledTime+.74f;
                break;
            case Cue.Listen: Trigger(call,bank[(int)cue],score.listenGain*.56f); break;
            case Cue.Windup: Warn(score.windup,run.siren.shockwaveSpawnDelay,score.abilityGain); break;
            case Cue.Crash:
                EndWarning();
                ShockReleases++;
                Trigger(impact,score.shockBurst,score.abilityGain);
                break;
            case Cue.Stun:
                EndWarning();
                stomp.Stop();
                alert.Stop();
                Trigger(call,score.shortCircuit,score.abilityGain);
                break;
            case Cue.Reboot: Trigger(call,score.boot,score.abilityGain); break;
        }
    }

    public void BossVoice(bool arrive,bool dying)
    {
        if(dying)
        {
            EndWarning();
            Trigger(impact,score.breach,score.strikeGain*.68f);
        }
        Trigger(call,dying?score.fall:arrive?score.roar:score.seethe,score.roarGain);
        releaseDuck=Time.unscaledTime+(dying?2:1.24f);
    }
    public void Telegraph(Pattern pattern,float duration)
    {
        Warn(pattern==Pattern.Meteors?score.incoming:score.gather,duration,score.chargeGain);
    }
    public void Strike(Pattern pattern)
    {
        EndWarning();
        LastStrike=pattern switch {
            Pattern.Palm=>score.palm, Pattern.Meteors=>score.impact, Pattern.Beam=>score.ray,
            Pattern.Shock=>score.pulse,_=>score.rupture };
        Trigger(impact,LastStrike,score.strikeGain);
    }

    public void Screen(State next)
    {
        if(next==State.Loading || next==State.Victory || next==State.Dead)
        {
            foreach(var a in local)a.Stop();
            foreach(var a in effects)a.Stop();
            foreach(var a in new[]{alert,chargingVoice,impact,call,steps,stomp,scan,siren,broadcast,breath,run.player.audioSource})if(a)a.Stop();
            charging=false;
            if(next==State.Loading) {finale.Stop();return;}
            foreach(var a in new[]{theme,pursuit,air,drums,choir}) if(a)a.Stop();
            if(next==State.Dead)Trigger(notice,bank[(int)Cue.Hurt],score.feedbackGain,.62f);
        }
    }

    public void Play(Cue cue)
    {
        if(cue==Cue.Triumph){Trigger(finale,score.victory,score.victoryGain);return;}
        bool ui=run.State!=State.Playing || run.InputHeld && run.puzzle;
        if(!ui && cue==Cue.Hit)
        {
            if(Time.unscaledTime<untilHit)return;
            untilHit=Time.unscaledTime+.05f;
        }
        var a=ui?notice:effects[effectIndex++%effects.Length];
        Trigger(a,bank[(int)cue],score.feedbackGain*(cue==Cue.Hit?.68f:1));
    }

    // Preserve the original interface and interaction tones.
    void MakeFeedback()
    {
        float[] tone = { 900, 520, 188, 270, 650, 98, 75 };
        float[] duration = { .07f, .45f, .82f, .24f, .7f, .36f, .8f };
        var noise = new System.Random(2042);
        for (int i = 0; i < tone.Length; i++)
        {
            var data = new float[(int)(duration[i] * Rate)];
            float phase = 0;
            for (int j = 0; j < data.Length; j++)
            {
                float u = (float)j/data.Length;
                float bend = i == 1 ? (u < .28f ? 1 : 1.5f) : i == 2 ? 1 + .32f*Mathf.Sin(u*11) : 1 - .68f*u;
                phase += Tau*tone[i]*bend/Rate;
                data[j] = (Mathf.Sin(phase)*.42f + (i>=5 || i==3 ? (float)noise.NextDouble()-.5f : 0))
                          * (1-u)*(1-u) * Mathf.Min(1, u*100);
            }
            bank[i] = Clip(((Cue)i).ToString(), data);
        }
        for (int i=tone.Length;i<bank.Length;i++) bank[i]=Synthesize((Cue)i,noise);
    }

    static AudioClip Synthesize(Cue cue, System.Random rng)
    {
        float[] seconds={1.85f,1.15f,1.65f,2.9f,1.3f,.93f,1.6f,1.65f,.6f,3.4f};
        float[] tones={530,318,182,54,84,290,64,46,460,220};
        int k=(int)cue-7;
        var data=new float[(int)(Rate*seconds[k])];
        float phase=0, breath=0;
        for (int j=0;j<data.Length;j++)
        {
            float t=j/(float)Rate,u=j/(float)data.Length;
            breath=.9f*breath+.1f*((float)rng.NextDouble()*2-1);
            float pitch=k switch {
                0=>.96f+.1f*Mathf.Sin(9*t),
                1=>1+.43f*Mathf.Sin(7*t),
                2=>.7f+1.8f*u,
                3=>.68f+.8f*Mathf.Sin(Mathf.PI*Mathf.Pow(u,.58f))+.08f*Mathf.Sin(t*37),
                4=>1+u*u*5,
                9=>u<.16f?1:u<.33f?1.25f:u<.5f?1.5f:2,
                _=>1.4f-u
            };
            phase+=Tau*tones[k]*pitch/Rate;
            float voice=Mathf.Sin(phase)+.52f*Mathf.Sin(phase*1.51f)+.33f*Mathf.Sin(phase*2.02f);
            float sound=k switch {
                0=>Mathf.Sin(phase)*Mathf.Pow(Mathf.Abs(Mathf.Cos(t*6)),8)+breath*2,
                1 or 2=>voice*.63f+.32f*Mathf.Sin(phase*1.02f),
                3=>(float)System.Math.Tanh(1.6f*voice+breath*5)*.83f+breath*2+.18f*Mathf.Sin(phase*3.8f),
                4=>Mathf.Sin(phase+Mathf.Sin(phase*.73f)*3)*u+breath,
                5=>Mathf.Sin(phase+Mathf.Sin(t*190)*4)*.74f+breath*2.2f,
                6 or 7=>Mathf.Sin(phase)*.65f+breath*3.8f+.32f*Mathf.Sin(phase*.75f),
                _=>voice*.65f
            };
            float env=Mathf.Min(1,t*18)*Mathf.Clamp01((1-u)*(k==3?1.65f:2.4f));
            if (k==9) env*=.66f;
            data[j]=Mathf.Clamp(sound*env*.57f,-.96f,.96f);
        }
        return Clip(cue.ToString(),data);
    }

    static AudioClip Clip(string id, float[] data)
    {
        var clip = AudioClip.Create(id,data.Length,1,Rate,false);
        clip.SetData(data,0);
        return clip;
    }

#if UNITY_EDITOR
    public bool VerifyWaveforms()
    {
        if (!Routed || !theme.loop || theme.clip!=score.theme || !air.loop || air.clip!=score.ambience) return false;
        foreach (var clip in bank)
        {
            if (!clip || clip.samples<512) return false;
            var pcm=new float[clip.samples];
            if (!clip.GetData(pcm,0)) return false;
            double energy=0;
            foreach (float sample in pcm)
            {
                if (float.IsNaN(sample) || Mathf.Abs(sample)>1) return false;
                energy+=sample*sample;
            }
            if (energy/pcm.Length<.0001) return false;
        }
        return true;
    }
#endif
    void OnDestroy()
    {
        foreach (var clip in bank) if (clip) Destroy(clip);
    }
}
