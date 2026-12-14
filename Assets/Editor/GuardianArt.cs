using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using V = UnityEngine.Vector3;
using P = UnityEngine.PrimitiveType;

public static partial class GuardianSetup
{
    static Material Mat(string name,Color c,float glow)
    {
        string path=Art+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m)
        {
            if (glow>0 && !m.IsKeywordEnabled("_EMISSION"))
            {
                m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(m);
            }
            return m;
        }
        m=new Material(Shader.Find("Universal Render Pipeline/Lit")) { name=name, color=c, enableInstancing=true };
        m.SetFloat("_Smoothness",.44f);
        m.SetFloat("_Metallic",glow==0?.36f:.08f);
        if (glow>0)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor",c*glow);
        }
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    static void Palette()
    {
        if (!AssetDatabase.IsValidFolder(Art)) AssetDatabase.CreateFolder("Assets/Materials","Guardian");
        shell=Mat("Gunmetal",new Color32(53,72,83,255),0);
        black=Mat("Obsidian",new Color32(16,27,39,255),0);
        trim=Mat("Enamel",new Color32(113,151,157,255),0);
        pewter=Mat("Pale shell",new Color32(170,186,189,255),0);
        aqua=Mat("Ion",new Color(.05f,.88f,.92f),2.2f);
        red=Mat("Alarm",new Color(1,.055f,.024f),3.6f);
        amber=Mat("Solar",new Color(1,.42f,.035f),2.6f);
        violet=Mat("Ultraviolet",new Color(.45f,.14f,1),2.5f);
        white=Mat("White",new Color(.75f,.96f,1),3.2f);
    }

    static Transform Group(string name, Transform parent,V position)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition=position;
        return t;
    }

    static Transform Shape(Transform parent, string name, V p,V size,Material material,
                           bool solid=false,P type=P.Cube)
    {
        var go=GameObject.CreatePrimitive(type);
        go.name=name;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=p;
        go.transform.localScale=size;
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        var r=go.GetComponent<Renderer>();
        r.sharedMaterial=material;
        if (material.IsKeywordEnabled("_EMISSION") || !solid) r.shadowCastingMode=ShadowCastingMode.Off;
        return go.transform;
    }

    static Transform Ring(Transform parent, V position,float radius,float width,Material m,bool upright=false)
    {
        var t=Group("Orbit",parent,position);
        var line=t.gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial=m;
        line.useWorldSpace=false;
        line.loop=true;
        line.widthMultiplier=width;
        line.shadowCastingMode=ShadowCastingMode.Off;
        line.positionCount=64;
        for (int i=0;i<64;i++)
        {
            float a=i*Mathf.PI/32;
            line.SetPosition(i,(upright ? new V(Mathf.Cos(a),Mathf.Sin(a),0) : new V(Mathf.Cos(a),0,Mathf.Sin(a)))*radius);
        }
        return t;
    }

    static ParticleSystem Particles(string name,Transform parent,Material m,float lifetime,float size,float speed)
    {
        var t=Group(name,parent,V.zero);
        var ps=t.gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;
        main.loop=false;
        main.playOnAwake=false;
        main.startLifetime=new ParticleSystem.MinMaxCurve(lifetime*.5f,lifetime);
        main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.4f,speed);
        main.startSize=new ParticleSystem.MinMaxCurve(size*.35f,size);
        main.maxParticles=240;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.gravityModifier=.56f;
        var emission=ps.emission;
        emission.enabled=false;
        var shape=ps.shape;
        shape.shapeType=ParticleSystemShapeType.Cone;
        shape.radius=size;
        shape.angle=72;
        var renderer=ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=m;
        renderer.renderMode=ParticleSystemRenderMode.Stretch;
        renderer.lengthScale=2.5f;
        renderer.velocityScale=.025f;
        return ps;
    }

    static Light Lamp(V p,Color color,float energy,float range)
    {
        var l=Group("Luminaire",map,p).gameObject.AddComponent<Light>();
        l.type=LightType.Point;
        l.range=range;
        l.intensity=energy;
        l.color=color;
        l.shadows=LightShadows.None;
        return l;
    }

    static void Lighting()
    {
        RenderSettings.skybox=null;
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.39f,.49f,.59f);
        RenderSettings.ambientEquatorColor=new Color(.22f,.29f,.37f);
        RenderSettings.ambientGroundColor=new Color(.115f,.135f,.18f);
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=level==3?.032f:.017f;
        RenderSettings.fogColor=level==3 ? new Color(.095f,.068f,.15f) : new Color(.055f,.106f,.16f);
        var key=Lamp(V.up*4,new Color(.79f,.87f,1),level==3?.64f:1.05f,0);
        key.type=LightType.Directional;
        key.transform.rotation=Quaternion.Euler(48,-32,0);
        key.shadows=LightShadows.Soft;
        key.shadowStrength=.55f;
        foreach (var r in map.GetComponentsInChildren<MeshRenderer>())
            if (r.name.Contains("Ceiling") || r.name=="Roof") r.shadowCastingMode=ShadowCastingMode.Off;
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Art+"/Isolation.asset");
        if (!profile)
        {
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile,Art+"/Isolation.asset");
            var bloom=profile.Add<Bloom>();
            bloom.threshold.Override(1.08f);
            bloom.intensity.Override(.38f);
            bloom.scatter.Override(.63f);
            AssetDatabase.AddObjectToAsset(bloom,profile);
            var vignette=profile.Add<Vignette>();
            vignette.intensity.Override(.26f);
            vignette.smoothness.Override(.42f);
            AssetDatabase.AddObjectToAsset(vignette,profile);
            EditorUtility.SetDirty(profile);
        }
        var volume=map.gameObject.AddComponent<Volume>();
        volume.isGlobal=true;
        volume.priority=10;
        volume.sharedProfile=profile;
        run.beacon=Lamp(level==1 ? new V(2.6f,3.4f,-3) : new V(-3,3.7f,2),Color.red,8,6);
        if (level==1) Lamp(new V(-3.4f,2,1.2f),aqua.color,5,5);
        else
        {
            Lamp(new V(1,3,-6),new Color(.62f,.88f,1),19,11);
            Lamp(new V(-9,3,2),accent.color,20,12);
            Lamp(new V(9,3,4),accent.color,19,12);
            Lamp(new V(0,3,9),level==4?red.color:white.color,18,11);
        }
    }

    static void Environment()
    {
        if (level==1)
        {
            var tank=new V(-3.5f,.06f,1.18f);
            Ring(map,tank,2.12f,.037f,aqua);
            for (int i=0;i<9;i++)
                Shape(map,"Evacuation dash",new V(1.7f,.035f,2.6f-i*.85f),new V(.08f,.018f,.37f),white);
            Shape(map,"Door seal",new V(1.9f,2.9f,-6.14f),new V(7,5.8f,.15f),shell,true);
            return;
        }
        float x=level==2?15:18, z=level==2?12:14.4f;
        float height=level==2?6:level==3?9.2f:15;
        if (level==4)
        {
            Shape(map,"Basalt",new V(0,-.35f,0),new V(37,.7f,30),shell,true);
            Shape(map,"Roof",new V(0,height+.3f,0),new V(37,.6f,30),black,true);
            foreach (int sign in new[]{-1,1})
            {
                Shape(map,"Vault",new V(x*sign,7.5f,0),new V(.5f,15,30),black,true);
                Shape(map,"Vault",new V(0,7.5f,z*sign),new V(37,15,.5f),black,true);
            }
            Shape(map,"Reactor boundary",new V(0,1.25f,7.6f),new V(36,2.5f,.35f),black,true).GetComponent<Renderer>().enabled=false;
            Shape(map,"Safety lip",new V(0,.3f,7.6f),new V(36,.6f,.5f),black);
            Shape(map,"Hot line",new V(0,.62f,7.6f),new V(36,.04f,.46f),amber);
            for (int i=1;i<=4;i++) Ring(map,new V(0,.022f,-2),i*3,.033f,trim);
        }
        for (int sign=-1;sign<=1;sign+=2)
        {
            for (int i=-2;i<=2;i++)
            {
                float depth=i*5;
                var rib=Group("Service rib",map,new V(sign*(x-.32f),0,depth));
                Shape(rib,"Spine",V.up*height*.5f,new V(.64f,height,.7f),shell,true);
                Shape(rib,"Edge",new V(-sign*.35f,2.15f,0),new V(.06f,3.7f,.12f),i==0?red:accent);
                Shape(rib,"Brace",new V(-sign*1.05f,height-1.05f,0),new V(.48f,3,.55f),trim).localRotation=Quaternion.Euler(0,0,-sign*45);
                Shape(map,"Conduit",new V(sign*6,height-.28f,depth),new V(10,.28f,.6f),shell);
                Shape(map,"Luminous strip",new V(sign*6,height-.44f,depth),new V(6,.04f,.15f),white);
            }
            for (int i=-2;i<=2;i++)
            {
                var p=new V(i*6,height*.5f,sign*(z-.2f));
                Shape(map,"Bulkhead panel",p,new V(5.8f,height*.93f,.32f),i%2==0?shell:black,true);
                Shape(map,"Power bus",p+new V(0,-height*.5f+.38f,-sign*.19f),new V(5.7f,.055f,.05f),accent);
                Shape(map,"Vent stack",p+new V(2.46f,0,-sign*.185f),new V(.22f,height*.89f,.12f),trim);
            }
            for (int i=-5;i<=5;i++)
                Shape(map,"Lane",new V(2.1f*sign,.013f,i*2),new V(.065f,.016f,1.6f),i%3==0?accent:trim);
        }
        if (level==4) return;
        foreach (var r in map.GetComponentsInChildren<Renderer>())
        {
            if (r.name.StartsWith("Pillar"))
            {
                r.sharedMaterial=shell;
                var p=r.bounds.center;
                for (int i=0;i<3;i++) Shape(map,"Pillar band",new V(p.x,1+i*.2f,p.z),
                    new V(r.bounds.size.x+.06f,.08f,r.bounds.size.z+.06f),i==0?accent:trim);
            }
            if (r.name=="Ceiling") r.sharedMaterial=black;
        }
        if (level==2)
        {
            Pod(-9,-6); Pod(9,6); Pod(-12,7); Pod(12,-7);
            Bench(-5.1f,-.3f,0); Bench(5.1f,1.6f,0);
            Bench(11,0,90); Bench(-10,-3,90);
        }
        else
        {
            for (int i=-1;i<=1;i+=2)
            {
                Pod(i*5,0); Pod(i*12,4*i); Pod(i*12,-4*i);
                ScreenWall(i*8.4f,-i*4,0);
                ScreenWall(i*3.2f,i*6,90);
                Bench(i*10,0,90);
            }
            run.stations=new Transform[3];
            run.stationLights=new Renderer[3];
            Station(0,-13,9); Station(1,-12,-9); Station(2,13,9);
        }
    }

    static void Pod(float x,float z)
    {
        var t=Group("Cryogenic sample",map,new V(x,0,z));
        Shape(t,"Vessel",V.up*1.7f,new V(1.65f,1.7f,1.65f),black,true,P.Cylinder);
        for (int i=0;i<4;i++)
            Shape(t,"Collar",V.up*new[]{.25f,.6f,2.87f,3.25f}[i],new V(1.96f,.105f,1.96f),i==1?accent:trim,false,P.Cylinder);
        for (int i=0;i<8;i++)
        {
            float a=i*45;
            var rail=Shape(t,"Fluid gauge",Quaternion.Euler(0,a,0)*V.forward*.83f+V.up*1.77f,
                new V(.1f,1.9f,.05f),i%2==0?accent:shell);
            rail.localRotation=Quaternion.Euler(0,a,0);
        }
    }

    static void Bench(float x,float z,float yaw)
    {
        var t=Group("Isolation workbench",map,new V(x,0,z));
        t.localRotation=Quaternion.Euler(0,yaw,0);
        Shape(t,"Counter",V.up*.6f,new V(3.8f,1.2f,1.4f),shell,true);
        Shape(t,"Top",V.up*1.21f,new V(3.9f,.09f,1.48f),pewter);
        foreach (int sign in new[]{-1,1})
        {
            Shape(t,"Equipment",new V(sign*.94f,1.57f,0),new V(1.1f,.7f,.74f),black,true);
            Shape(t,"Readout",new V(sign*.94f,1.62f,sign*.38f),new V(.92f,.34f,.025f),accent);
            Shape(t,"Status",new V(0,.95f,sign*.708f),new V(3.56f,.04f,.035f),amber);
        }
    }

    static void ScreenWall(float x,float z,float yaw)
    {
        var t=Group("Quarantine divider",map,new V(x,0,z));
        t.localRotation=Quaternion.Euler(0,yaw,0);
        Shape(t,"Screen",V.up*1.65f,new V(5.6f,3.3f,.55f),shell,true);
        for (int i=-2;i<=2;i++) Shape(t,"Baffle",new V(i*1.06f,1.7f,0),new V(.92f,2.8f,.62f),black);
        Shape(t,"Warning strip",V.up*2.74f,new V(5.65f,.09f,.65f),red);
    }

    static void Station(int i,float x,float z)
    {
        var t=run.stations[i]=Group("Terminal "+(char)('A'+i),map,new V(x,0,z));
        t.rotation=Quaternion.LookRotation(new V(x,0,z));
        Shape(t,"Housing",V.up*1.1f,new V(1.52f,2.2f,.65f),shell,true);
        Shape(t,"Recess",new V(0,1.4f,-.36f),new V(1.38f,1.08f,.12f),black);
        run.stationLights[i]=Shape(t,"Link",new V(0,1.5f,-.43f),new V(1.16f,.51f,.03f),amber).GetComponent<Renderer>();
        for (int k=0;k<=i;k++)
            Shape(t,"ID",new V((k-i*.5f)*.23f,1.5f,-.454f),new V(.145f,.35f,.023f),black);
        Shape(t,"Pad",new V(0,.97f,-.51f),new V(1.19f,.13f,.38f),trim);
        Ring(t,V.up*.035f,1.8f,.048f,amber);
        run.solved=aqua;
    }

    static void Portal()
    {
        var center=level==1 ? new V(1.88f,1.55f,-5.38f) : new V(0,1.55f,level==2?10.7f:13.05f);
        var t=Prefab("Prefabs/ExitPortal",run.transform).transform;
        t.localScale=V.one*.186f;
        t.rotation=Quaternion.Euler(0,level==1?0:180,0);
        t.position=center-t.TransformVector(new V(-2.11f,-2.79f,0));
        run.gate=t.GetComponentInChildren<PortalTeleport>();
        var trigger=run.gate.GetComponent<BoxCollider>();
        trigger.size=new V(12,17,6);
        trigger.center=V.zero;
        trigger.transform.localPosition=new V(-2.11f,-2.79f,2.2f);
        trigger.transform.localRotation=Quaternion.identity;
        trigger.tag="Untagged";
        run.gate.nextSceneName=GuardianRun.Scenes[level];
        foreach (var c in t.GetComponentsInChildren<Collider>()) if (c!=trigger) c.enabled=false;
        var rb=run.gate.GetComponent<Rigidbody>();
        if (rb) { rb.useGravity=false; rb.isKinematic=true; }
        run.gateField=t.Find("Portal_Vortex").gameObject;
        t.GetComponentInChildren<Light>().range=4.5f;
        var pt=Group("Containment",run.transform,center);
        run.gateRim=Ring(pt,V.zero,1.57f,.085f,red,true).GetComponent<Renderer>();
        Ring(pt,V.zero,1.68f,.032f,violet,true);
        run.solved=aqua;
        for (int i=0;i<12;i++)
        {
            var a=Quaternion.Euler(0,0,i*30);
            Shape(pt,"Phase clamp",a*V.up*1.71f,new V(.42f,.22f,.36f),shell).localRotation=a;
        }
    }
}
