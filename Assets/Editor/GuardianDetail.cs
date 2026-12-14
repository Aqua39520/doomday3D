using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

public static partial class GuardianSetup
{
    // Versioned, additive art pass. Never recreate an existing sector or its gameplay objects.
    static void DetailPass()
    {
        var group=Group("Sector details",run.transform,V.zero);
        var arm=run.player.viewModel;
        arm.localPosition=new V(.167f,-.194f,.365f);
        var model=arm.GetChild(0);
        model.name="Sidearm";
        var parts=model.GetComponentsInChildren<MeshFilter>();
        var bounds=parts[0].sharedMesh.bounds;
        foreach (var part in parts) bounds.Encapsulate(part.sharedMesh.bounds);
        model.localRotation=Quaternion.Euler(0,-90,180);
        model.localScale=V.one*(.405f/bounds.size.x);
        model.localPosition=-(model.localRotation*bounds.center)*model.localScale.x;
        run.player.muzzlePoint.localPosition=new V(0,.062f,.212f);
        var lightColor=level==3 ? violet : level==4 ? amber : aqua;
        foreach (var lamp in map.GetComponentsInChildren<Light>())
        {
            if (lamp.type==LightType.Directional)
            {
                lamp.intensity=level==3?.42f:.76f;
                lamp.shadowBias=.025f;
                lamp.shadowNormalBias=.24f;
                lamp.shadowStrength=.74f;
            }
        }
        RenderSettings.ambientSkyColor=new Color(.28f,.38f,.48f);
        RenderSettings.ambientEquatorColor=new Color(.15f,.2f,.28f);
        if (level==1)
        {
            // Break up the previously blank wall opposite the shattered tank.
            for (int i=-2;i<=3;i++)
            {
                var p=new V(i*1.9f,2.06f,5.07f);
                Shape(group,"Containment lining",p,new V(1.82f,4.08f,.11f),shell);
                Shape(group,"Casing",p+V.back*.06f,new V(1.52f,3.5f,.065f),black);
                Shape(group,"Emergency circuit",p+new V(-.64f,.83f,-.11f),new V(.043f,1.6f,.045f),i%2==0?red:aqua);
                for (int j=0;j<3;j++)
                    Shape(group,"Vent",p+new V(.2f,-1.1f+j*.14f,-.1f),new V(1,.065f,.09f),trim);
            }
            Lamp(new V(-1.45f,2,4.45f),new Color(1,.12f,.06f),5,4);
        }
        else
        {
            var floor=map.GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="Floor" || r.name=="Basalt");
            floor.sharedMaterial=Deck();
            foreach (var r in map.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name=="Pillar band" || r.name=="Housing" || r.name=="Counter")
                    r.shadowCastingMode=ShadowCastingMode.On;
                if (!r.name.StartsWith("Pillar_")) continue;
                for (int i=0;i<4;i++)
                {
                    var q=Quaternion.Euler(0,i*90,0);
                    var face=r.bounds.center+q*V.forward*(r.bounds.extents.x+.02f);
                    face.y=2.98f;
                    Shape(group,"ID plate",face,new V(.87f,1.48f,.04f),black).rotation=q;
                    for (int bar=0;bar<level;bar++)
                        Shape(group,"Sector bars",face+q*new V((bar-(level-1)*.5f)*.23f,0,.04f),
                            new V(.115f,.96f,.03f),lightColor).rotation=q;
                }
            }
            for (int side=-1;side<=1;side+=2)
            for (int i=-2;i<=2;i++)
            {
                var p=new V(side*2.42f,.018f,i*4);
                for (int k=-2;k<=2;k++)
                    Shape(group,"Floor chevron",p+V.forward*(k*.215f),new V(.36f,.014f,.075f),pewter)
                        .localRotation=Quaternion.Euler(0,side*34,0);
            }
            if (level==4)
            {
                for (int i=0;i<3;i++)
                    Ring(group,new V(0,5,13.18f),6.4f+i*.46f,.05f,i==1?red:amber,true);
                for (int side=-1;side<=1;side+=2)
                for (int k=0;k<5;k++)
                {
                    float x=side*(8.5f+k*1.7f);
                    Shape(group,"Emitter",new V(x,6,12.55f),new V(.88f,12,.9f),shell);
                    Shape(group,"Radiation tube",new V(x,5.85f,12.05f),new V(.13f,10-k,.1f),k%2==0?red:amber);
                }
            }
        }
        if (level<4)
        {
            var particles=run.gate.transform.parent.Find("Portal_Particles").GetComponent<ParticleSystem>();
            var main=particles.main;
            main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            main.maxParticles=100;
            PrefabUtility.RecordPrefabInstancePropertyModifications(particles);
        }
    }

    static Material Deck()
    {
        const int n=256;
        string path=Art+"/Deck.asset";
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (!texture)
        {
            texture=new Texture2D(n,n,TextureFormat.RGBA32,true);
            texture.wrapMode=TextureWrapMode.Repeat;
            texture.anisoLevel=6;
            var pixels=new Color32[n*n];
            var rng=new System.Random(2042);
            for (int y=0;y<n;y++)
            for (int x=0;x<n;x++)
            {
                int u=Mathf.Min(x,n-1-x), v=Mathf.Min(y,n-1-y);
                int d=Mathf.Min(u,v);
                float tone=.42f+Mathf.PerlinNoise(.03f*x,.03f*y)*.07f + (float)rng.NextDouble()*.055f;
                if (d<=1 || u+v<15) tone=.12f;
                else if (d==2 || u+v==15) tone=.64f;
                else if ((u-16)*(u-16)+(v-16)*(v-16)<11) tone=.16f;
                else if (d==9 && u+v<104) tone=.32f;
                else if (v>25 && v<31 && u>88 && x%6<3) tone=.2f;
                pixels[y*n+x]=new Color(tone*.74f,tone*.89f,tone,1);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            AssetDatabase.CreateAsset(texture,path);
        }
        var m=Mat("Anti-slip "+level,Color.white,0);
        m.mainTexture=texture;
        m.mainTextureScale=level==2?new Vector2(12,10):new Vector2(15,12);
        m.SetFloat("_Smoothness",.6f);
        m.SetFloat("_Metallic",.22f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
