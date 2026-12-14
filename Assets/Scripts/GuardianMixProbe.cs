#if UNITY_EDITOR
using UnityEngine;
using System.IO;

// Batch play checks only. A passive tap on the in-game listener, never on the system or microphone.
public sealed class GuardianMixProbe : MonoBehaviour
{
    short[] buffer;
    int rate,channels;
    volatile int used;
    float peak;
    string label;
    public static void Attach(string label)
    {
        var listener=FindAnyObjectByType<AudioListener>();
        var tap=listener.gameObject.AddComponent<GuardianMixProbe>();
        tap.label=label;
        tap.rate=AudioSettings.outputSampleRate;
        tap.buffer=new short[90*2*tap.rate];
    }

    void OnAudioFilterRead(float[] data,int count)
    {
        var pcm=buffer;
        int offset=used;
        if(pcm==null || offset+data.Length>pcm.Length || count>2) return;
        channels=count;
        for(int i=0;i<data.Length;i++)
        {
            float s=data[i];
            if(s>peak) peak=s;
            if(-s>peak) peak=-s;
            pcm[offset+i]=(short)(s>=1?32767:s<=-1?-32767:s*32767);
        }
        used=offset+data.Length;
    }

    void OnDestroy()
    {
        int samples=used;
        Debug.Log($"V3 MIXDOWN {label} samples={samples} channels={channels} rate={rate} peak={peak:F5}");
        if(samples<=0 || string.IsNullOrEmpty(label))return;
        using (var w=new BinaryWriter(File.Create("Logs/V3-Mix-"+label+".wav")))
        {
            w.Write(0x46464952); w.Write(36+samples*2); w.Write(0x45564157);
            w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)channels);
            w.Write(rate); w.Write(rate*channels*2); w.Write((short)(channels*2)); w.Write((short)16);
            w.Write(0x61746164); w.Write(samples*2);
            var bytes=new byte[16384];
            for(int i=0;i<samples*2;i+=bytes.Length)
            {
                int n=System.Math.Min(bytes.Length,samples*2-i);
                System.Buffer.BlockCopy(buffer,i,bytes,0,n);
                w.Write(bytes,0,n);
            }
        }
    }
}
#endif
