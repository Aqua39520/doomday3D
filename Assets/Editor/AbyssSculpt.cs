using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// Cross-sections follow the previous frame, so hooked horns and talons do not twist at a pole.
public static partial class GuardianSetup
{
    static Material basalt,scales,oxblood,ivory,ember,plasma,bone;
    static int sculptId;
    static readonly Dictionary<string,Mesh> vault=new Dictionary<string,Mesh>();
    const string Geometry="Assets/Materials/Guardian/AbyssSculpt.asset";

    static void Pigments()
    {
        sculptId=0;
        vault.Clear();
        foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(Geometry))
            if (sub is Mesh mesh) vault[mesh.name]=mesh;
        basalt=Mat("Abyss hide",new Color(.115f,.061f,.108f),0);
        scales=Mat("Volcanic plate",new Color(.255f,.087f,.131f),0);
        oxblood=Mat("Sinew",new Color(.41f,.065f,.097f),0);
        ivory=Mat("Horn",new Color(.48f,.29f,.26f),0);
        bone=Mat("Fangs",new Color(.86f,.61f,.432f),0);
        ember=Mat("Inferno",new Color(1,.016f,.036f),3.7f);
        plasma=Mat("Corona",new Color(.88f,.028f,.38f),3.1f);
    }

    static Mesh Sweep(string name,V[] path,float[] widths,float depth,int sides,float ridges)
    {
        string key=$"{++sculptId:0000} {name}";
        if (vault.TryGetValue(key,out var existing)) return existing;
        var vertices=new V[path.Length*sides];
        var faces=new List<int>();
        V u=V.zero;
        for (int j=0;j<path.Length;j++)
        {
            var tangent=(path[Mathf.Min(path.Length-1,j+1)]-path[Mathf.Max(0,j-1)]).normalized;
            u=V.ProjectOnPlane(u,tangent);
            if (u.sqrMagnitude<.001f) u=V.Cross(tangent,Mathf.Abs(tangent.z)>.9f?V.right:V.forward);
            u.Normalize();
            V v=V.Cross(tangent,u);
            for(int i=0;i<sides;i++)
            {
                float a=Mathf.PI*2*i/sides;
                float r=widths[j]*(1+ridges*(.55f*Mathf.Cos(a*5)+.28f*Mathf.Sin(a*3+j*1.7f)+.32f*Mathf.Cos(j*Mathf.PI)));
                int k=j*sides+i, n=j*sides+(i+1)%sides;
                vertices[k]=path[j]+(u*Mathf.Cos(a)+v*(Mathf.Sin(a)*depth))*r;
                if(j>0) faces.AddRange(new[]{k-sides,n-sides,k,n-sides,n,k});
            }
        }
        int end=vertices.Length-sides;
        for(int i=1;i<sides-1;i++) faces.AddRange(new[]{0,i+1,i,end,end+i,end+i+1});
        var result=new Mesh { name=key, vertices=vertices, triangles=faces.ToArray() };
        result.RecalculateNormals();
        result.RecalculateBounds();
        if (!AssetDatabase.LoadMainAssetAtPath(Geometry)) AssetDatabase.CreateAsset(result,Geometry);
        else AssetDatabase.AddObjectToAsset(result,Geometry);
        vault[key]=result;
        return result;
    }

    static Transform Carve(Transform parent,string id,Material m,V[] path,float[] widths,float depth=1,
                           bool hit=false,int sides=12,float ridges=.11f)
    {
        var t=Group(id,parent,V.zero);
        var mesh=Sweep(id,path,widths,depth,sides,ridges);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=m;
        r.shadowCastingMode=hit?ShadowCastingMode.On:ShadowCastingMode.Off;
        if (hit) t.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
        return t;
    }

    static Transform Muscle(Transform parent,string name,V center,V radius,Material m,float angle=0,bool hit=false)
    {
        var v=new V[13];
        var widths=new float[13];
        for (int i=0;i<v.Length;i++)
        {
            float a=(i/12f-.5f)*Mathf.PI;
            v[i]=V.up*(Mathf.Sin(a)*radius.y);
            widths[i]=Mathf.Max(.01f,Mathf.Cos(a)*radius.x);
        }
        var t=Carve(parent,name,m,v,widths,radius.z/radius.x,hit,20,.063f);
        t.localPosition=center;
        t.localRotation=Quaternion.Euler(0,0,angle);
        return t;
    }

    static LineRenderer Thread(Transform t,Material m,float width,params V[] path)
    {
        var line=Group("Fissure",t,V.zero).gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial=m;
        line.useWorldSpace=false;
        line.positionCount=path.Length;
        line.startWidth=width;
        line.endWidth=width*.17f;
        line.numCornerVertices=2;
        line.shadowCastingMode=ShadowCastingMode.Off;
        line.SetPositions(path);
        return line;
    }

    static void Sculpt(CoreWarden boss,AbyssRig rig)
    {
        var body=rig.body=Group("Torso",boss.transform,V.zero);
        Carve(body,"Thorax",basalt,new[]{new V(0,-3,12),new V(0,1,12),new V(0,3.5f,12),new V(0,5.7f,12),new V(0,7,12),new V(0,8.75f,12)},
            new[]{2.7f,3.6f,4.3f,6.4f,5.7f,1.9f},.55f,true,26);
        var face=rig.head=Group("Visage",body,new V(0,9.18f,9.78f));
        Carve(face,"Cranium",scales,new[]{new V(0,-2,-.35f),new V(0,-1.35f,-.4f),new V(0,-.4f,0),new V(0,.78f,.13f),new V(0,1.61f,.38f),new V(0,2.17f,.4f)},
            new[]{.71f,1.31f,2.01f,2.24f,1.7f,.5f},.85f,true,24);
        Carve(face,"Nasal ridge",basalt,new[]{new V(0,-.71f,-1.98f),new V(0,-.22f,-1.85f),new V(0,.95f,-1.4f),new V(0,1.95f,-.86f)},
            new[]{.39f,.28f,.47f,.012f},.9f,true);
        var jaw=rig.jaw=Group("Mandible",face,new V(0,-1.04f,-1.35f));
        Muscle(jaw,"Maw",new V(0,-.09f,-.25f),new V(1.13f,.5f,.53f),black);
        Muscle(jaw,"Chin",new V(0,-.54f,-.11f),new V(1.04f,.42f,.67f),basalt,0,true);
        Carve(jaw,"Barb",scales,new[]{new V(0,-.4f,-.68f),new V(0,-.8f,-.65f),new V(0,-1.23f,-.52f)},new[]{.37f,.26f,.002f});
        rig.eyes=new Renderer[2];
        rig.hands=new Transform[2];
        rig.upperArms=new Transform[2];
        rig.forearms=new Transform[2];
        for(int i=0;i<2;i++)
        {
            int side=i==0?-1:1;
            V P(float x,float y,float z)=>new V(side*x,y,z);
            // Ribbed horns with an inward hook, a second swept crown, and paired cheek spurs.
            Carve(face,"Crown horn",ivory,new[]{P(1.38f,1,.31f),P(2.08f,1.56f,.2f),P(2.98f,1.9f,.45f),
                P(3.62f,2.6f,.85f),P(3.85f,3.35f,1),P(3.64f,4.3f,1.1f),P(3.18f,5.1f,.72f),P(2.67f,5.87f,.08f)},
                new[]{.96f,.88f,.76f,.68f,.52f,.32f,.145f,.009f},1,true,17,.23f);
            Carve(face,"Cinder horn",basalt,new[]{P(.73f,1.22f,0),P(1.18f,2.1f,-.24f),P(1.09f,3.16f,.2f),P(.71f,3.99f,.43f)},
                new[]{.65f,.46f,.19f,.005f},1,true);
            Carve(face,"Blade ear",scales,new[]{P(1.5f,.03f,0),P(2.33f,.42f,0),P(3.5f,.7f,.97f)},new[]{.58f,.44f,.01f},.68f,true);
            Muscle(face,"Eye hollow",P(.89f,.18f,-1.58f),new V(.95f,.56f,.37f),black,side*20);
            rig.eyes[i]=Muscle(face,"Ember eye",P(.89f,.12f,-1.905f),new V(.67f,.176f,.12f),ember,side*21).GetComponent<Renderer>();
            Muscle(face,"Pupil",P(.77f,.085f,-2.015f),new V(.12f,.17f,.034f),white,side*20);
            Carve(face,"Brow",basalt,new[]{P(.10f,.2f,-1.95f),P(.64f,.61f,-1.83f),P(1.4f,.91f,-1.45f),P(2.6f,1.8f,-.9f)},
                new[]{.15f,.42f,.53f,.014f},.74f,true);
            Carve(face,"Cheek",oxblood,new[]{P(1.88f,.12f,-.82f),P(1.47f,-.45f,-1.44f),P(1.04f,-1,-1.73f),P(.86f,-1.77f,-1.58f)},
                new[]{.32f,.46f,.27f,.02f},.82f,true);
            Thread(face,ember,.092f,P(.19f,.43f,-2.17f),P(.68f,.89f,-2.08f),P(.98f,.85f,-2.01f),P(1.83f,1.48f,-1.47f),P(2.45f,1.87f,-.61f));
            Thread(face,plasma,.11f,P(1.49f,-.36f,-1.89f),P(1.27f,-.79f,-2.02f),P(1.42f,-.9f,-1.82f),P(1.04f,-1.31f,-1.87f));
            for(int j=0;j<5;j++)
            {
                float x=.1f+j*.19f;
                Carve(face,"Fang",bone,new[]{P(x,-.78f,-2.09f),P(x,-.96f,-2.18f),P(x*.94f,j==4?-1.6f:-1.14f,-2.2f)},new[]{.118f,.082f,.006f},1,false,8);
                Carve(jaw,"Tooth",ivory,new[]{P(x,-.50f,-.77f),P(x,-.31f,-.84f),P(x*.93f,-.18f,-.86f)},new[]{.101f,.07f,.005f},1,false,8);
            }
            Muscle(body,"Pectoral",P(3.12f,5.68f,9.5f),new V(3.2f,1.62f,1.73f),scales,side*11,true);
            Muscle(body,"Shoulder",P(6.53f,6.1f,11.12f),new V(2.45f,2.6f,2.42f),basalt,side*19,true);
            for (int j=0;j<4;j++)
            {
                float x=5.24f+j*1.07f;
                Carve(body,"Mantle spine",j%2==0?ivory:scales,new[]{P(x,7.04f-j*.3f,11.2f),P(x+.65f,8.33f-j*.48f,11.74f),P(x+1.4f,10.54f-j*.8f,12.33f)},
                    new[]{.91f,.58f,.014f},.79f,true);
                Carve(body,"Rib",scales,new[]{P(4.3f,4.4f-j*.85f,11),P(3.1f,3.92f-j*.87f,9.22f),P(1.49f,3.31f-j*.76f,8.71f),P(.42f,2.68f-j*.8f,8.43f)},
                    new[]{.81f,.67f,.46f,.08f},.87f,true);
                Thread(body,j==0?plasma:ember,.125f,P(1.22f,4.2f-j*.85f,7.95f),P(2.1f,4.06f-j*.84f,8.06f),P(2.7f,4.35f-j*.9f,8.27f),P(3.64f,4.52f-j*.89f,8.71f));
            }
            Thread(body,ember,.22f,P(1,5,7.56f),P(2.2f,5.64f,7.68f),P(2.67f,5.45f,7.53f),P(4.16f,6.34f,7.62f),P(4.02f,6.76f,8.02f),P(6.7f,7.34f,8.58f));
            Thread(body,plasma,.13f,P(3.2f,5.82f,7.47f),P(4.3f,5.67f,7.8f),P(4.8f,5.22f,7.99f),P(5.6f,5.3f,8.28f));

            var hand=rig.hands[i]=Group("Claw",boss.transform,P(7,3.1f,5.5f));
            Muscle(hand,"Palm",V.zero,new V(2.11f,1.76f,1.45f),basalt,-side*15,true);
            for(int j=-2;j<=2;j++)
            {
                float x=.78f*j;
                float y=.44f*Mathf.Abs(j);
                Carve(hand,"Finger",scales,new[]{P(x*.78f,.51f,-.75f),P(x,.07f,-1.52f),P(x*1.14f,-.81f+y*.45f,-2.01f),P(x*1.18f,-1.61f+y,-1.86f)},
                    new[]{.55f,.52f,.44f,.29f},1,true);
                Carve(hand,"Talon",ivory,new[]{P(x*1.18f,-1.4f+y,-1.93f),P(x*1.18f,-1.97f+y,-1.73f),P(x*1.09f,-2.46f+y,-1.24f),P(x*.94f,-2.72f+y,-.74f)},
                    new[]{.36f,.29f,.135f,.006f},.75f,true);
                Thread(hand,ember,.084f,P(x,.11f,-2.02f),P(x*1.13f,-.62f+y*.45f,-2.44f),P(x*1.15f,-1.31f+y,-2.27f));
            }
            rig.upperArms[i]=ArmSegment(boss.transform,false);
            rig.forearms[i]=ArmSegment(boss.transform,true);
        }
        Muscle(body,"Sternum",new V(0,4.63f,8.44f),new V(1.93f,2.17f,1),black,0,true);
        boss.iris=Muscle(body,"Hellheart",new V(0,4.55f,7.58f),new V(1.36f,1.65f,.92f),ember,0,true).GetComponent<Renderer>();
        boss.weakPoint=boss.iris.GetComponent<Collider>();
        rig.heart=Group("Soul prison",body,new V(0,4.55f,6.56f));
        for(int j=0;j<10;j++)
        {
            var q=Quaternion.Euler(0,0,j*36);
            Carve(rig.heart,"Thorn",ivory,new[]{q*V.up*1.98f+V.forward*1.45f,q*V.up*1.53f+V.forward*.44f,q*V.up*.99f},
                new[]{.37f,.24f,.005f},.78f);
        }
        Ring(rig.heart,V.zero,.76f,.064f,white,true);
        Muscle(rig.heart,"Flame",V.zero,new V(.27f,.68f,.19f),white);
    }

    static Transform ArmSegment(Transform parent,bool fore)
    {
        var t=Group(fore?"Ulna":"Humerus",parent,V.zero);
        Carve(t,"Tendon",fore?basalt:oxblood,new[]{V.zero,V.up*.24f,V.up*.55f,V.up*.86f,V.up},
            fore?new[]{1.58f,1.92f,1.67f,1.2f,1.18f}:new[]{1.71f,2.14f,1.94f,1.4f,1.62f},.91f,false,16,.16f);
        for(int j=0;j<4;j++)
        {
            var q=Quaternion.Euler(0,90*j,0);
            Thread(t,fore?plasma:ember,.11f,q*new V(0,0,1.66f),q*new V(.3f,.24f,2.03f),q*new V(-.22f,.51f,1.97f),q*new V(.18f,.92f,1.53f));
        }
        return t;
    }
}
