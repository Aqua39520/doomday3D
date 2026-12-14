using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using V=UnityEngine.Vector3;
using P=UnityEngine.PrimitiveType;

public static partial class GuardianSetup
{
    static bool FinishV2()
    {
        if (level!=4) return false;
        bool changed=StormPass();
        var rig=run.boss.rig;
        var beam=rig.beam.GetComponentInChildren<MeshRenderer>(true);
        if (beam.sharedMaterial.shader.name=="Guardian/Discharge") return changed;
        var discharge=Special("Discharge");
        var exhaust=Special("Exhaust");
        beam.sharedMaterial=discharge;
        rig.beamFlare.GetComponentInChildren<MeshRenderer>(true).sharedMaterial=discharge;
        foreach (var t in rig.tails)
        {
            t.sharedMaterial=exhaust;
            t.startWidth=2.2f;
            t.endWidth=.36f;
            t.textureMode=LineTextureMode.Stretch;
        }
        return true;
    }

    static bool StormPass()
    {
        if (level!=4 || run.transform.Find("V2 | Storm")) return false;
        var sky=Group("V2 | Storm",run.transform,V.zero);
        var rig=run.boss.rig;
        var cloud=Special("Storm");
        Shape(sky,"Caldera",V.up*3,V.one*105,cloud,false,P.Sphere);
        foreach (Transform t in map)
        {
            if (t.name=="Void" || t.name=="Vault") t.GetComponent<Renderer>().enabled=false;
            if (t.name=="Lane" || t.name=="Hot line") t.GetComponent<Renderer>().sharedMaterial=violet;
        }
        var skin=Special("Carapace");
        skin.SetColor("_BaseColor",new Color(.225f,.071f,.134f));
        skin.SetFloat("_Fire",.32f);
        EditorUtility.SetDirty(skin);
        const string path=Art+"/Scoria.mat";
        var plate=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!plate)
        {
            plate=new Material(skin);
            plate.SetColor("_BaseColor",new Color(.358f,.088f,.091f));
            plate.SetFloat("_Fire",.57f);
            AssetDatabase.CreateAsset(plate,path);
        }
        foreach (var r in run.boss.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.sharedMaterial.name=="Abyss hide") r.sharedMaterial=skin;
            else if (r.sharedMaterial.name=="Volcanic plate") r.sharedMaterial=plate;
        }
        var glow=Special("Corona Glow");
        foreach (var eye in rig.eyes)
            Shape(eye.transform,"Flare",V.back*.13f,new V(2.14f,1.25f,1),glow,false,P.Quad);
        Shape(rig.heart,"Radiance",V.back*.26f,new V(5.5f,5.5f,1),glow,false,P.Quad);
        rig.sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial=glow;
        foreach (var t in rig.stones)
        {
            Shape(t,"Heat bloom",V.zero,V.one*4.5f,glow,false,P.Quad);
            Shape(t,"Heat bloom",V.zero,V.one*4.5f,glow,false,P.Quad).localRotation=Quaternion.Euler(0,90,0);
        }
        var ash=rig.cinders=Particles("Firestorm",sky,glow,6,.26f,2);
        ash.transform.position=new V(0,.43f,7);
        var shape=ash.shape;
        shape.shapeType=ParticleSystemShapeType.Box;
        shape.scale=new V(32,1,2);
        var main=ash.main;
        main.gravityModifier=0;
        main.loop=true;
        main.maxParticles=330;
        main.startSpeed=0;
        main.startSize=new ParticleSystem.MinMaxCurve(.09f,.3f);
        var em=ash.emission;
        em.enabled=true;
        em.rateOverTime=34;
        var drift=ash.velocityOverLifetime;
        drift.enabled=true;
        drift.y=1.72f;
        drift.x=.23f;
        ash.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.Billboard;
        const string volumePath=Art+"/Caldera.asset";
        if (!AssetDatabase.LoadAssetAtPath<VolumeProfile>(volumePath))
        {
            var lens=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(lens,volumePath);
            var bloom=lens.Add<Bloom>();
            bloom.intensity.Override(.53f);
            bloom.threshold.Override(.9f);
            bloom.scatter.Override(.72f);
            AssetDatabase.AddObjectToAsset(bloom,lens);
            var vignette=lens.Add<Vignette>();
            vignette.intensity.Override(.34f);
            vignette.smoothness.Override(.43f);
            AssetDatabase.AddObjectToAsset(vignette,lens);
            EditorUtility.SetDirty(lens);
        }
        map.GetComponent<Volume>().sharedProfile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(volumePath);
        return true;
    }
}
