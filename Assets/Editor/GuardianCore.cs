using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
using P=UnityEngine.PrimitiveType;

public static partial class GuardianSetup
{
    static Material Special(string name)
    {
        string file=Art+"/"+name+".mat";
        var result=AssetDatabase.LoadAssetAtPath<Material>(file);
        if (result) return result;
        var shader=Shader.Find("Guardian/"+name);
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new System.Exception("Shader failed "+name);
        result=new Material(shader);
        AssetDatabase.CreateAsset(result,file);
        return result;
    }

    static void Warden()
    {
        Pigments();
        // Open the ceiling and rear bulkhead of the existing core chamber.
        foreach (Transform t in map.Cast<Transform>().ToArray())
        {
            if (t.name=="Roof" || t.name=="Conduit" || t.name=="Luminous strip" ||
                t.name=="Bulkhead panel" || t.name=="Power bus" || t.name=="Vent stack" ||
                t.name=="Service rib" || t.name=="Vault" && t.position.z>14)
                Object.DestroyImmediate(t.gameObject);
            else if (t.name=="Reactor boundary") t.gameObject.layer=2;
        }
        var details=run.transform.Find("Sector details");
        foreach (Transform t in details.Cast<Transform>().ToArray())
            if (t.name!="Floor chevron") Object.DestroyImmediate(t.gameObject);
        Shape(map,"Void",new V(0,10,22),new V(48,33,.6f),black,true);
        Shape(map,"Abyss floor",new V(0,-2,17),new V(42,.6f,14),basalt,true);
        var b=run.boss=Group("MOROS | 04",run.transform,V.zero).gameObject.AddComponent<CoreWarden>();
        var rig=b.rig=b.gameObject.AddComponent<AbyssRig>();
        b.hot=ember;
        b.exposed=aqua;
        b.struck=white;
        b.maxHP=3000;
        rig.purple=violet;
        rig.scarlet=plasma;
        run.mission.objective="擊破深淵魔神";
        RenderSettings.fogColor=new Color(.083f,.016f,.078f);
        RenderSettings.fogDensity=.017f;
        RenderSettings.ambientSkyColor=new Color(.48f,.26f,.35f);
        RenderSettings.ambientEquatorColor=new Color(.28f,.13f,.23f);
        var cam=run.player.playerCamera.GetComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=new Color(.057f,.016f,.088f);
        run.player.normalFOV=78;
        PrefabUtility.RecordPrefabInstancePropertyModifications(cam);
        PrefabUtility.RecordPrefabInstancePropertyModifications(run.player);
        foreach (var l in map.GetComponentsInChildren<Light>())
            if (l.type==LightType.Directional)
            {
                l.transform.rotation=Quaternion.Euler(36,-26,0);
                l.intensity=1.32f;
                l.color=new Color(1,.71f,.68f);
            }
            else l.intensity=4;
        Sculpt(b,rig);
        rig.heartLight=Lamp(new V(0,5.18f,6.05f),plasma.color,25,6);
        rig.lights=new[]{Lamp(new V(-6,7,5),violet.color,28,13),Lamp(new V(6,8,5),plasma.color,35,14),
            Lamp(new V(-10,1,-6),violet.color,12,9),Lamp(new V(10,1,-6),plasma.color,12,9),run.beacon};
        Lamp(new V(0,12,5),new Color(1,.59f,.32f),61,11);
        rig.rift=Group("Event horizon",map,new V(0,8,20));
        Shape(rig.rift,"Accretion",V.zero,V.one*27,Special("Abyss Rift"),false,P.Quad);
        rig.bands=new Transform[2];
        for(int i=0;i<2;i++)
        {
            var band=rig.bands[i]=Group("Sigils",rig.rift,V.back*(.15f+i*.1f));
            float rad=10.3f+i*1.1f;
            Ring(band,V.zero,rad,.043f,i==0?plasma:violet,true);
            for(int j=0;j<24;j++)
            {
                var q=Quaternion.Euler(0,0,j*15);
                Shape(band,"Seal",q*V.up*rad,new V(j%3==0?.27f:.105f,j%3==0?1.03f:.42f,.08f),j%3==0?plasma:violet).localRotation=q;
            }
        }
        rig.fragments=new Transform[28];
        rig.arcs=new LineRenderer[6];
        for (int i=0;i<6;i++) rig.arcs[i]=Thread(b.transform,plasma,.095f,new V[15]);
        for (int i=0;i<rig.fragments.Length;i++)
        {
            float x=(i%2==0?-1:1)*(7.4f+Mathf.Repeat(i*4.211f,10));
            var t=rig.fragments[i]=Group("Levitation",map,new V(x,1.54f+Mathf.Repeat(i*5.613f,12),7.33f+Mathf.Repeat(i*3.735f,9)));
            Carve(t,"Obsidian",i%3==0?scales:basalt,new[]{V.down,V.zero,new V(.11f,.8f,.17f)},new[]{.61f,1,.29f},.73f,false,6,.38f);
            t.localScale=V.one*(.21f+.13f*(i%5));
        }
        foreach (int sign in new[]{-1,1})
        {
            for(int i=0;i<9;i++)
            {
                float x=sign*(17.65f-(i%3)*.27f);
                float h=7+Mathf.Repeat(i*4.7f,9);
                var basePos=new V(x,0,-13+i*3.8f);
                Carve(map,"Rupture",basalt,new[]{basePos-V.up,basePos+V.up*h*.39f,
                    basePos+new V(-sign,h*.83f,0),basePos+new V(-3*sign,h,1)},new[]{1.53f,1.42f,.85f,.02f},.8f,false,9,.31f);
                Thread(map,plasma,.14f,basePos+V.left*sign*1.61f,basePos+new V(-sign*1.72f,h*.31f,.43f),
                    basePos+new V(-sign*1.62f,h*.51f,-.3f),basePos+new V(-sign*2,h*.81f,0));
            }
            Shape(map,"Arena edge",new V(sign*16.05f,4,-3),new V(.33f,8,24),black,true).GetComponent<Renderer>().enabled=false;
            for(int i=0;i<7;i++)
                Thread(map,ember,.067f,new V(sign*(i+1)*2,.027f,7),new V(sign*(i+1)*2.08f,.027f,6.2f),
                    new V(sign*(i+1)*1.96f,.027f,5.34f),new V(sign*(i+1)*2.01f,.027f,3.34f));
        }
        Effects(rig);
        AssetDatabase.SaveAssets();
    }

    static void Effects(AbyssRig rig)
    {
        var root=Group("Cataclysm",rig.transform,V.zero);
        rig.sparks=Particles("Eruption",root,amber,.78f,.18f,8);
        rig.sparks.transform.rotation=Quaternion.Euler(-90,0,0);
        var main=rig.sparks.main;
        main.maxParticles=380;
        rig.convergence=Particles("Infall",root,plasma,.63f,.13f,4.6f);
        var shape=rig.convergence.shape;
        shape.shapeType=ParticleSystemShapeType.Sphere;
        shape.radius=2.84f;
        shape.radiusThickness=.03f;
        main=rig.convergence.main;
        main.startSpeed=-4.47f;
        main.startLifetime=.63f;
        main.gravityModifier=0;
        main.loop=true;
        var em=rig.convergence.emission;
        em.enabled=true;
        em.rateOverTime=95;
        rig.smoke=Particles("Black ash",root,Special("Soft Ash"),6,6,.65f);
        rig.smoke.transform.position=new V(0,-.6f,10);
        main=rig.smoke.main;
        main.gravityModifier=0;
        main.loop=true;
        main.maxParticles=68;
        main.startSize=new ParticleSystem.MinMaxCurve(3.4f,7.9f);
        main.startSpeed=0;
        shape=rig.smoke.shape;
        shape.shapeType=ParticleSystemShapeType.Box;
        shape.scale=new V(30,1,5);
        em=rig.smoke.emission;
        em.enabled=true;
        em.rateOverTime=12;
        var motion=rig.smoke.velocityOverLifetime;
        motion.enabled=true;
        motion.y=.74f;
        var smokeR=rig.smoke.GetComponent<ParticleSystemRenderer>();
        smokeR.renderMode=ParticleSystemRenderMode.Billboard;
        var fade=rig.smoke.colorOverLifetime;
        fade.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.27f),new GradientAlphaKey(0,1)});
        fade.color=gradient;

        rig.marks=new Transform[7];
        rig.timers=new Transform[7];
        rig.stones=new Transform[7];
        rig.tails=new TrailRenderer[7];
        rig.spikes=new Transform[7];
        for(int i=0;i<7;i++)
        {
            var t=rig.marks[i]=Group("Danger",root,V.zero);
            Ring(t,V.zero,1,.105f,ember);
            rig.timers[i]=Ring(t,V.up*.009f,1,.062f,amber);
            var stone=rig.stones[i]=Group("Meteor",root,V.zero);
            var rock=Carve(stone,"Crust",scales,new[]{V.down*.92f,V.down*.46f,V.up*.32f,V.up*.96f},new[]{.21f,.82f,.91f,.37f},1,false,9,.44f);
            Muscle(rock,"Lava",V.zero,V.one*.734f,amber);
            var tail=rig.tails[i]=stone.gameObject.AddComponent<TrailRenderer>();
            tail.time=.43f;
            tail.startWidth=1.62f;
            tail.endWidth=.03f;
            tail.sharedMaterial=ember;
            tail.shadowCastingMode=ShadowCastingMode.Off;
            var cluster=rig.spikes[i]=Group("Thorns",root,V.zero);
            for (int j=0;j<5;j++)
            {
                var q=Quaternion.Euler(0,j*72,0);
                Carve(cluster,"Spire",j==0?ember:scales,new[]{q*V.forward*.33f-V.up*.15f,q*V.forward*.77f+V.up*.8f,
                    q*V.forward*1.34f+V.up*(2.45f+j*.48f)},new[]{.6f,.47f,.008f},.93f,false,7);
                Thread(cluster,amber,.126f,V.up*.08f,q*V.forward*.85f+V.up*.12f,q*new V(.3f,.09f,1.4f),q*V.forward*2+V.up*.09f);
            }
            t.gameObject.SetActive(false);
            stone.gameObject.SetActive(false);
            cluster.gameObject.SetActive(false);
        }
        var lane=rig.beamLane=Group("Exclusion",root,V.zero);
        for (int i=-1;i<=1;i++)
            Shape(lane,"Limit",new V(i,0,0),new V(i==0?.055f:.12f,.055f,22),i==0?amber:ember);
        for(int k=-5;k<=5;k++)
            Shape(lane,"Band",new V(0,0,k*2),new V(2,.04f,.19f),ember);
        rig.beam=Group("Beam",root,V.zero);
        rig.beamFlare=Group("Projection",root,V.zero);
        foreach (var beam in new[]{rig.beam,rig.beamFlare})
        {
            Carve(beam,"Ion jet",plasma,new[]{V.zero,V.up*.5f,V.up},new[]{.86f,1,.86f},1,false,22);
            for(int a=0;a<5;a++)
            {
                var n=Quaternion.Euler(0,72*a,0)*V.forward;
                Thread(beam,white,.09f,n,n+V.up*.45f,n+V.up);
            }
            beam.gameObject.SetActive(false);
        }
        lane.gameObject.SetActive(false);
        rig.shock=Group("Shock front",root,V.zero);
        Ring(rig.shock,V.up*.21f,1,.31f,plasma);
        Ring(rig.shock,V.up*.51f,.94f,.17f,white);
        Ring(rig.shock,V.up*.84f,.84f,.105f,ember);
        rig.shock.gameObject.SetActive(false);
    }
}
