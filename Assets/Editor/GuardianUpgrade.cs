using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using V=UnityEngine.Vector3;
using P=UnityEngine.PrimitiveType;

public static partial class GuardianSetup
{
    static void UpgradeV2()
    {
        var upgrade=Group("V2 | Containment",run.transform,V.zero);
        accent=level==3?violet:aqua;
        var p=run.player;
        p.damage=25;
        p.shotInterval=.25f;
        p.reloadDuration=1.8f;
        p.capacity=20;
        p.startingReserve=level==1?20:level==2?32:level==3?20:50;
        p.maxReserve=level==4?100:60;
        run.noise=p.GetComponent<PlayerSoundEmitter>();
        run.noise.walkSoundRadius=5.5f;
        run.noise.runSoundRadius=16;
        run.noise.runSpeedThreshold=5.1f;
        run.noise.stepInterval=.46f;
        PrefabUtility.RecordPrefabInstancePropertyModifications(p);
        PrefabUtility.RecordPrefabInstancePropertyModifications(run.noise);
        V[] positions=level switch
        {
            1=>new[]{new V(-.1f,0,4.14f)},
            2=>new[]{new V(-9,0,-9),new V(11,0,6.8f)},
            3=>new[]{new V(6,0,-11),new V(-8,0,10)},
            _=>new[]{new V(-12,0,-6),new V(12,0,-6),new V(0,0,4.4f)}
        };
        run.depots=new SupplyDepot[positions.Length];
        for (int i=0;i<positions.Length;i++) run.depots[i]=Depot(positions[i]);
        if (level==3) LaboratoryPuzzle(upgrade);
        if (level==4)
        {
            if (run.boss)
            {
                if (run.boss.name!="WARDEN 04") throw new System.InvalidOperationException("Unexpected existing boss");
                Object.DestroyImmediate(run.boss.gameObject);
            }
            Warden();
        }
        else Bake(map.GetComponent<NavMeshSurface>());
    }

    static SupplyDepot Depot(V position)
    {
        const string file="Assets/Prefabs/GuardianSupply.prefab";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(file);
        if (!prefab)
        {
            var t=Group("GuardianSupply",null,V.zero);
            var d=t.gameObject.AddComponent<SupplyDepot>();
            Shape(t,"Housing",V.up*.56f,new V(1.24f,1.12f,.8f),black,true);
            Shape(t,"Rim",V.up*1.12f,new V(1.32f,.1f,.88f),trim);
            d.indicator=Shape(t,"Charge",V.up*1.03f,new V(1.254f,.075f,.818f),aqua).GetComponent<Renderer>();
            for (int i=-1;i<=1;i++) Shape(t,"Cell",new V(i*.25f,.58f,0),new V(.125f,.56f,.825f),aqua);
            Ring(t,V.up*.026f,1.25f,.045f,aqua);
            d.ready=aqua;
            d.depleted=red;
            prefab=PrefabUtility.SaveAsPrefabAsset(t.gameObject,file);
            Object.DestroyImmediate(t.gameObject);
        }
        var root=(GameObject)PrefabUtility.InstantiatePrefab(prefab,map);
        root.transform.position=position;
        root.transform.rotation=Quaternion.LookRotation(position);
        var depot=root.GetComponent<SupplyDepot>();
        depot.recharge=level==4 ? 22:level==3?38:24;
        depot.amount=level==4?40:20;
        PrefabUtility.RecordPrefabInstancePropertyModifications(depot);
        PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
        return depot;
    }

    static void LaboratoryPuzzle(Transform upgrade)
    {
        var puzzle=run.puzzle=run.gameObject.AddComponent<IsolationPuzzle>();
        run.mission.requiredKills=8;
        run.mission.objective="重啟供電、重建事件時間線並逃離隔離區";
        var s=run.siren;
        s.directSenseRange=3.4f;
        s.attackRange=2.65f;
        s.shockwaveMaxRadius=3.32f;
        s.shockwaveSpawnDelay=.78f;
        s.heardMoveSpeed=4.55f;
        s.normalMoveSpeed=1.85f;
        s.wanderDuration=5.2f;
        s.wanderRadius=15;
        s.listenActionDuration=3.35f;
        s.listenDelay=1.8f;
        s.cycleListenWarningMessage="警笛頭正在聆聽";
        s.maxResolve=500;
        s.immunity=4;
        s.stunDuration=5;
        s.unlimitedHearingRange=false;
        s.halo=Group("Disrupted",s.transform,new V(0,.49f,0));
        for(int i=0;i<3;i++)
        {
            var band=Ring(s.halo,V.zero,.12f+i*.018f,.043f,i==0?white:aqua);
            band.localRotation=Quaternion.Euler(i*22,0,11-i*13);
        }
        s.disruption=Particles("Short circuit",s.halo,white,.55f,.065f,2.4f);
        var shape=s.disruption.shape;
        shape.shapeType=ParticleSystemShapeType.Sphere;
        shape.radius=.13f;
        var main=s.disruption.main;
        main.loop=true;
        main.scalingMode=ParticleSystemScalingMode.Local;
        var em=s.disruption.emission;
        em.enabled=true;
        em.rateOverTime=52;
        s.overload=Group("Resonator",s.transform,new V(0,.36f,.09f)).gameObject.AddComponent<Light>();
        s.overload.range=4;
        s.overload.color=aqua.color;
        s.overload.intensity=0;
        PrefabUtility.RecordPrefabInstancePropertyModifications(s);
        puzzle.points=new Transform[8];
        puzzle.lamps=new Renderer[8];
        puzzle.fuseModels=new GameObject[2];
        puzzle.lit=aqua;
        int[] ids={2,6,7};
        for (int i=0;i<3;i++)
        {
            puzzle.points[ids[i]]=run.stations[i];
            puzzle.lamps[ids[i]]=run.stationLights[i];
        }
        V[] spots={new V(-14.6f,0,-1.4f),new V(13.7f,0,-10),V.zero,
            new V(1.3f,0,10.3f),new V(14.6f,0,1),new V(-6.8f,0,-1.3f)};
        foreach (int i in new[]{0,1,3,4,5})
        {
            bool fuse=i<2;
            var t=puzzle.points[i]=Group(IsolationPuzzle.Labels[i],map,spots[i]);
            t.rotation=Quaternion.LookRotation(spots[i]);
            Shape(t,"Data rack",V.up*.39f,new V(1.18f,.78f,.84f),shell,true);
            Shape(t,"Service tray",V.up*.79f,new V(1.29f,.1f,.94f),trim);
            puzzle.lamps[i]=Shape(t,"Link",new V(0,.63f,-.435f),new V(.95f,.085f,.04f),fuse?amber:violet).GetComponent<Renderer>();
            Ring(t,V.up*.03f,1.25f,.033f,fuse?amber:violet);
            if (fuse)
            {
                var model=Group("Fuse",t,V.up*1.03f);
                puzzle.fuseModels[i]=model.gameObject;
                model.localRotation=Quaternion.Euler(0,0,90);
                Shape(model,"Flux",V.zero,new V(.25f,.32f,.25f),amber,false,P.Cylinder);
                for (int sign=-1;sign<=1;sign+=2)
                    Shape(model,"Terminal",V.up*sign*.34f,new V(.33f,.08f,.33f),pewter,false,P.Cylinder);
            }
            else
            {
                var r=Group("Archive",t,V.up*1.26f);
                r.localRotation=Quaternion.Euler(-10,0,0);
                Shape(r,"Panel",V.zero,new V(1.06f,.83f,.16f),black,true);
                for (int j=0;j<4;j++)
                    Shape(r,"Tape",new V(-.055f*j,.225f-j*.14f,-.09f),new V(.82f-.11f*j,.04f,.02f),j==0?white:violet);
            }
        }
        // Four corner wards, each with a side entrance and a lit lintel.
        foreach (int x in new[]{-1,1})
        foreach (int z in new[]{-1,1})
        {
            var door=Group("Containment wing",map,new V(9.25f*x,0,9.5f*z));
            foreach (int side in new[]{-1,1})
            {
                Shape(door,"Bulkhead",new V(0,2.5f,side*3.35f),new V(.45f,5,2.85f),shell,true);
                Shape(door,"Seam",new V(0,2.6f,side*1.95f),new V(.49f,4.96f,.065f),violet);
            }
            Shape(door,"Header",V.up*4.83f,new V(.5f,.65f,4.2f),trim,true);
            Shape(door,"Scanner",V.up*4.46f,new V(.55f,.09f,3.9f),white);
        }
        puzzle.workLights=new[]{Lamp(new V(-12,3,9),aqua.color,18,8),Lamp(new V(12,3,-9),violet.color,16,9),Lamp(new V(0,4,7),white.color,18,10)};
        foreach (var l in puzzle.workLights) l.enabled=false;
        RenderSettings.fogDensity=.045f;
    }
}
