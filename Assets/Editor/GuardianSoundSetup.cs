using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Deliberately independent from the level generation tools.
public static class GuardianSoundSetup
{
    const string Folder="Assets/AudioV3/";
    static void Safe()
    {
        if (File.ReadAllText(".git/HEAD").Trim()!="ref: refs/heads/final" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("V3 requires final and Edit Mode");
        for(int i=0;i<SceneManager.sceneCount;i++)
            if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save edited levels first");
    }
    static T Asset<T>(string file) where T:Object
    {
        var asset=AssetDatabase.LoadAssetAtPath<T>(Folder+file);
        if (!asset) throw new InvalidDataException("Missing audio asset "+file);
        return asset;
    }

    static AudioClip Clip(string id) => Asset<AudioClip>(id+".wav");
    public static void Check(GuardianRun r)
    {
        var m=r.sound.score;
        if(!m || !m.mixer || !m.music || !m.sfx || !m.enemy || !m.ambient)
            throw new InvalidDataException("Missing audio routing in "+r.gameObject.scene.name);
        foreach (string bus in new[]{"Master","Music","SFX","Enemy","Ambient"})
            if(!m.mixer.GetFloat(bus,out _)) throw new InvalidDataException("Missing "+bus);
        void Require(params AudioClip[] clips)
        {
            if(clips.Any(x=>!x || x.samples<2048 || x.loadState==AudioDataLoadState.Failed))
                throw new InvalidDataException("Missing music or cue in "+m.name);
        }
        Require(m.theme,m.ambience,m.bootstep);
        if(r.Level<3) Require(m.gasp,m.skid);
        if(r.Level==3)
        {
            Require(m.pursuit,m.broadcast,m.scanner,m.klaxon,m.stride,m.contact,m.windup,m.shockBurst,m.shortCircuit,m.boot);
            if(m.theme==m.pursuit || m.theme.samples!=m.pursuit.samples) throw new Exception("Invalid chase loop");
        }
        if(r.Level==4)
        {
            Require(m.drums,m.choir,m.victory,m.breath,m.roar,m.seethe,m.fall,m.breach,m.gather,m.palm,
                m.rupture,m.incoming,m.impact,m.ray,m.pulse);
            if(m.theme.samples!=m.choir.samples || m.theme.samples!=m.drums.samples) throw new Exception("Stem alignment");
        }
        Debug.Log($"V3 ROUTE {r.Level} {m.theme.name} / {m.ambience.name}");
    }

    public static void Import()
    {
        Safe();
        var mixer=Asset<AudioMixer>("Guardian.mixer");
        foreach(string name in new[]{"Master","Music","SFX","Enemy","Ambient"})
        {
            var g=mixer.FindMatchingGroups(name).Single(x=>x.name==name);
            if(!g || !mixer.GetFloat(name,out var level)) throw new Exception("Missing mixer bus "+name);
            Debug.Log($"V3 MIX {g.name} {level}");
        }
        foreach(var file in Directory.GetFiles(Folder,"*.wav"))
        {
            var path=file.Replace('\\','/');
            var importer=(AudioImporter)AssetImporter.GetAtPath(path);
            var sample=importer.defaultSampleSettings;
            bool longTrack=Clip(Path.GetFileNameWithoutExtension(file)).length>4;
            var kind=longTrack ? AudioCompressionFormat.Vorbis:AudioCompressionFormat.PCM;
            var mode=longTrack ? AudioClipLoadType.CompressedInMemory:AudioClipLoadType.DecompressOnLoad;
            if(sample.loadType==mode && sample.compressionFormat==kind && (!longTrack || Mathf.Approximately(sample.quality,.84f)) && sample.preloadAudioData) continue;
            sample.compressionFormat=kind;
            sample.loadType=mode;
            sample.quality=.84f;
            sample.preloadAudioData=true;
            importer.defaultSampleSettings=sample;
            importer.SaveAndReimport();
        }
        for(int l=1;l<=4;l++)
        {
            var path=Folder+"Sector0"+l+".asset";
            if(AssetDatabase.LoadAssetAtPath<SectorMix>(path)) continue;
            var mix=ScriptableObject.CreateInstance<SectorMix>();
            mix.mixer=mixer;
            mix.music=mixer.FindMatchingGroups("Music").Single();
            mix.sfx=mixer.FindMatchingGroups("SFX").Single();
            mix.enemy=mixer.FindMatchingGroups("Enemy").Single();
            mix.ambient=mixer.FindMatchingGroups("Ambient").Single();
            mix.theme=Clip(new[]{"01_Afterglass","02_Quarantine","03_DeadAir","04_Throne"}[l-1]);
            mix.ambience=Clip(new[]{"Plant","Pumps","Numbers","Furnace"}[l-1]);
            mix.bootstep=Clip("Bootstep");
            if(l<3)
            {
                mix.gasp=Clip("Gasp"); mix.skid=Clip("Skid");
                mix.themeGain=l==1?.37f:.42f;
            }
            if(l==3)
            {
                mix.pursuit=Clip("03_Pursuit"); mix.broadcast=Clip("Broadcast"); mix.scanner=Clip("Scanner");
                mix.klaxon=Clip("Klaxon"); mix.contact=Clip("Contact"); mix.stride=Clip("Stride");
                mix.windup=Clip("Windup"); mix.shockBurst=Clip("ShockBurst"); mix.shortCircuit=Clip("ShortCircuit");
                mix.boot=Clip("Boot"); mix.ambientGain=.21f;
            }
            if(l==4)
            {
                mix.drums=Clip("04_Engines"); mix.choir=Clip("04_AshChoir"); mix.victory=Clip("05_Sunrise");
                mix.roar=Clip("Roar"); mix.breath=Clip("Breath"); mix.seethe=Clip("Seethe"); mix.fall=Clip("Fall");
                mix.breach=Clip("Breach"); mix.gather=Clip("Gather"); mix.palm=Clip("Palm"); mix.rupture=Clip("Rupture");
                mix.incoming=Clip("Incoming"); mix.impact=Clip("Impact"); mix.ray=Clip("Ray"); mix.pulse=Clip("Pulse");
                mix.ambientGain=.19f;
            }
            AssetDatabase.CreateAsset(mix,path);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("V3 MIX assets ready");
    }
}
