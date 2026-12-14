using UnityEngine;
using V = UnityEngine.Vector3;
using P = UnityEngine.PrimitiveType;

public static partial class GuardianSetup
{
    // A SphereCollider takes the largest scale axis. That made the shallow
    // socket extend in front of the exposed iris and steal its central hit.
    static bool FitCore(CoreWarden b)
    {
        bool changed=false;
        foreach (var name in new[]{"Hull","Iris socket","Exposed core"})
        {
            var part=b.body.Find("Reactor/"+name);
            if (!part.TryGetComponent<SphereCollider>(out var sphere)) continue;
            Object.DestroyImmediate(sphere);
            var mesh=part.gameObject.AddComponent<MeshCollider>();
            mesh.sharedMesh=part.GetComponent<MeshFilter>().sharedMesh;
            if (part==b.iris.transform) b.weakPoint=mesh;
            changed=true;
        }
        var lip=b.transform.parent.Find("Laboratory | navigation/Reactor boundary");
        if (lip && lip.gameObject.layer!=2) { lip.gameObject.layer=2; changed=true; }
        return changed;
    }

    static void Warden()
    {
        var b=run.boss=Group("WARDEN 04",run.transform,V.zero).gameObject.AddComponent<CoreWarden>();
        b.body=Group("Chassis",b.transform,V.zero);
        var head=Group("Reactor",b.body,new V(0,4.55f,10.8f));
        Shape(head,"Hull",V.zero,new V(7.5f,8.4f,5.7f),black,true,P.Sphere);
        Shape(head,"Iris socket",V.back*2.2f,new V(4.6f,4.6f,2.1f),trim,true,P.Sphere);
        b.iris=Shape(head,"Exposed core",V.back*3,new V(2.84f,2.84f,1.85f),red,true,P.Sphere).GetComponent<Renderer>();
        b.weakPoint=b.iris.GetComponent<Collider>();
        FitCore(b);
        b.hot=red;
        b.exposed=aqua;
        b.struck=white;
        b.halo=Group("Crown",head,V.back*2.55f);
        Ring(b.halo,V.zero,3.7f,.08f,amber,true);
        Ring(b.halo,V.back*.62f,1.64f,.09f,white,true);
        for (int i=0;i<16;i++)
        {
            var q=Quaternion.Euler(0,0,i*22.5f);
            Shape(b.halo,"Fin",q*V.up*3.14f,new V(.66f,1.82f,.8f),i%2==0?pewter:shell,true).localRotation=q;
            Shape(b.halo,"Slit",q*V.up*3.14f+V.back*.42f,new V(.14f,1.34f,.1f),i%2==0?amber:red).localRotation=q;
        }
        for (int sign=-1;sign<=1;sign+=2)
        {
            var arm=Group("Shoulder",head,new V(sign*4.9f,1.8f,.22f));
            Shape(arm,"Joint",V.zero,V.one*3.2f,trim,true,P.Sphere);
            for (int i=0;i<3;i++)
                Shape(arm,"Armor",new V(sign*i*.42f,.8f+i*.62f,0),new V(3,.5f,3.4f),i==1?amber:shell,true)
                    .localRotation=Quaternion.Euler(0,0,sign*19);
            var hand=Group("Hammer",sign==1?b.body:b.transform,new V(sign*6.3f,3,7.35f));
            Shape(hand,"Palm",V.zero,new V(3.8f,2.15f,2.85f),shell,false,P.Sphere);
            for (int i=0;i<4;i++)
            {
                var finger=Group("Knuckle",hand,new V((i-1.5f)*.81f,0,-1.04f));
                Shape(finger,"Cap",V.zero,new V(.74f,1.78f,1.32f),trim);
                Shape(finger,"Digit",new V(0,-.63f,-.44f),new V(.65f,1.14f,.75f),black);
                Shape(finger,"Seam",new V(0,-.15f,-.82f),new V(.52f,.15f,.08f),amber);
            }
            if (sign<0)
            {
                b.fist=hand;
                b.tether=Shape(b.transform,"Piston",new V(-5.6f,4.85f,8.4f),new V(.55f,1.8f,.55f),amber,false,P.Cylinder);
            }
            else Shape(arm,"Forearm",new V(.8f,-1.64f,-1.83f),new V(1.35f,2.6f,1.35f),trim,true,P.Cylinder)
                    .localRotation=Quaternion.Euler(45,0,20);
        }
        b.circles=new Transform[5];
        b.timers=new Transform[5];
        b.debris=new Transform[5];
        for (int i=0;i<5;i++)
        {
            var t=b.circles[i]=Group("Impact zone",b.transform,V.zero);
            Ring(t,V.zero,1,.11f,red);
            b.timers[i]=Ring(t,V.up*.015f,1,.078f,amber);
            for (int k=0;k<12;k++)
            {
                var q=Quaternion.Euler(0,k*30,0);
                Shape(t,"Limit",q*V.forward*.84f,new V(.024f,.02f,.19f),red).localRotation=q;
            }
            b.debris[i]=Group("Shard",b.transform,V.zero);
            Shape(b.debris[i],"Magma",V.zero,V.one*1.64f,amber,false,P.Sphere);
            Shape(b.debris[i],"Crust",V.zero,V.one*1.39f,black);
            t.gameObject.SetActive(false);
            b.debris[i].gameObject.SetActive(false);
        }
        b.burst=Particles("Ejecta",b.transform,amber,.79f,.18f,9);
        b.burst.transform.rotation=Quaternion.Euler(-90,0,0);
    }
}
