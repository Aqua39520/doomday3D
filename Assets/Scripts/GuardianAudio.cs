using UnityEngine;

// Short synthetic cues use one bank per scene. The original shooting clip remains on the player.
public sealed class GuardianAudio : MonoBehaviour
{
    public enum Cue { Hit, Ready, Warning, Load, Stun, Hurt, Crash }
    readonly AudioClip[] bank = new AudioClip[7];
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
        for (int i = 0; i < bank.Length; i++)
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

    static AudioClip Clip(string id, float[] data)
    {
        var clip = AudioClip.Create(id,data.Length,1,Rate,false);
        clip.SetData(data,0);
        return clip;
    }

    public void Play(Cue cue) => cues.PlayOneShot(bank[(int)cue], .68f);

    void OnDestroy()
    {
        if (bed && bed.clip) Destroy(bed.clip);
        foreach (var clip in bank) if (clip) Destroy(clip);
    }
}
