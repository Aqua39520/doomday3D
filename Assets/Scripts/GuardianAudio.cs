using UnityEngine;

// Short synthetic cues use one bank per scene. The original shooting clip remains on the player.
public sealed class GuardianAudio : MonoBehaviour
{
    public enum Cue { Hit, Ready, Warning, Load, Stun, Hurt, Crash, Listen, Hunt, Reboot, Roar, Charge, Beam, Rift, Tremor, Fuse, Triumph }
    readonly AudioClip[] bank = new AudioClip[17];
    AudioSource cues, bed;
    const int Rate = 22050;
    const float Tau = 2 * Mathf.PI;

    void Awake()
    {
        cues = gameObject.AddComponent<AudioSource>();
        cues.ignoreListenerPause = true;
        bed = gameObject.AddComponent<AudioSource>();
        bed.loop = true;
        bed.volume = .22f;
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
        int chapter = GetComponent<GuardianRun>().Level;
        var loop = new float[Rate*8];
        for (int j=0;j<loop.Length;j++)
        {
            float t = j * Tau/Rate;
            float pulse = Mathf.Pow(.5f + .5f*Mathf.Cos(t*(chapter==4 ? 2 : 1)), 6);
            loop[j] = .26f*Mathf.Sin(t*55) + .12f*Mathf.Sin(t*55.25f) +
                      .10f*Mathf.Sin(t*(chapter==3 ? 116.5f : 82.5f)) +
                      pulse*.24f*Mathf.Sin(t*73) + .07f*Mathf.Sin(t*165 + Mathf.Sin(t*.25f)*2);
        }
        bed.clip = Clip("Sector drone",loop);
        bed.Play();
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

    public void Spatial(Cue cue,AudioSource source) => source.PlayOneShot(bank[(int)cue],.93f);
    public void Intensity(int level)
    {
        bed.pitch=1+.16f*(level-1);
        bed.volume=.23f+.10f*(level-1);
    }

    static AudioClip Clip(string id, float[] data)
    {
        var clip = AudioClip.Create(id,data.Length,1,Rate,false);
        clip.SetData(data,0);
        return clip;
    }

    public void Play(Cue cue) => cues.PlayOneShot(bank[(int)cue], .68f);

#if UNITY_EDITOR
    public bool VerifyWaveforms()
    {
        if (!bed || !bed.loop || !bed.clip || !cues || bank.Length!=System.Enum.GetValues(typeof(Cue)).Length) return false;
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
        if (bed && bed.clip) Destroy(bed.clip);
        foreach (var clip in bank) if (clip) Destroy(clip);
    }
}
