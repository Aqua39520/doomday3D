using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using V = UnityEngine.Vector3;

public static partial class GuardianSetup
{
    const string Art = "Assets/Materials/Guardian";
    const string Rig = "Guardian | Campaign";
    static GuardianRun run;
    static Transform map;
    static Material shell, trim, aqua, red, amber, white, black, violet, accent, pewter;
    static int level;
    static string PathFor(int l) => $"Assets/Scenes/{GuardianRun.Scenes[l-1]}.unity";

    static void Guard()
    {
        if (File.ReadAllText(".git/HEAD").Trim() != "ref: refs/heads/final")
            throw new InvalidOperationException("Only final is authorized.");
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit play mode first.");
        for (int i=0;i<SceneManager.sceneCount;i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
    }

    [MenuItem("Guardian/1  Initialize or repair campaign")]
    public static void Prepare()
    {
        Guard();
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            Palette();
            for (level=1;level<=4;level++)
            {
                string path = PathFor(level);
                bool exists = File.Exists(path);
                if (!exists && level<4) throw new FileNotFoundException(path);
                var scene = exists ? EditorSceneManager.OpenScene(path) :
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var current = Object.FindAnyObjectByType<GuardianRun>();
                if (current)
                {
                    // Never regenerate over an edited level. Repair a missing bake or link only.
                    bool changed = false;
                    var surface = Object.FindAnyObjectByType<NavMeshSurface>();
                    if (level<4 && surface && !surface.navMeshData) { Bake(surface); changed=true; }
                    if (level<4 && current.gate && current.gate.nextSceneName!=GuardianRun.Scenes[level])
                    {
                        current.gate.nextSceneName=GuardianRun.Scenes[level];
                        PrefabUtility.RecordPrefabInstancePropertyModifications(current.gate);
                        changed=true;
                    }
                    if (!current.transform.Find("Sector details"))
                    {
                        run=current;
                        map=current.transform.Find("Laboratory | navigation");
                        DetailPass();
                        changed=true;
                    }
                    foreach (var enemy in current.enemies)
                    {
                        var agent=enemy.GetComponent<NavMeshAgent>();
                        if (!agent.enabled) continue;
                        agent.enabled=false;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
                        changed=true;
                    }
                    run=current;
                    map=current.transform.Find("Laboratory | navigation");
                    if (!current.transform.Find("V2 | Containment"))
                    {
                        UpgradeV2();
                        changed=true;
                    }
                    changed |= FinishV2();
                    if (changed && !EditorSceneManager.SaveScene(scene)) throw new IOException(path);
                    continue;
                }
                if (exists && level==4) throw new InvalidOperationException("Unrecognized Core scene. Preserving it.");
                var roots = scene.GetRootGameObjects();
                var lab = roots.SingleOrDefault(g=>g.name=="Laboratory_Environment");
                if (level<4 && !lab) throw new InvalidOperationException("Missing laboratory in "+path);
                foreach (var g in roots)
                {
                    if (g==lab) continue;
                    // Retire only the old prototype scene instances. Asset files and GUIDs are retained.
                    if (g.GetComponent<Camera>() || g.GetComponent<Volume>() || g.GetComponent<Light>() ||
                        g.GetComponent<Canvas>() || g.GetComponent<ShooterController>() || g.GetComponent<PortalPulse>() ||
                        g.GetComponent<EnemyHealth>() || g.GetComponent<NavMeshSurface>() || g.GetComponent<MissionManager>() ||
                        g.name=="Enemy" || g.name=="TestDamageZone" || g.name=="Furina2@Jogging" || g.name=="EventSystem")
                        Object.DestroyImmediate(g);
                }
                run = new GameObject(Rig).AddComponent<GuardianRun>();
                run.sound = run.gameObject.AddComponent<GuardianAudio>();
                run.hud = run.gameObject.AddComponent<GuardianHUD>();
                run.mission = run.gameObject.AddComponent<MissionManager>();
                run.mission.missionNumber=level;
                run.mission.missionTitle=GuardianRun.Titles[level-1];
                run.mission.requiredKills=level==2 ? 5 : level==3 ? 3 : 1;
                run.mission.objective=new[]{"清除感染者","清除五名感染者","依序恢復終端供電","摧毀核心守衛"}[level-1];
                map = Group("Laboratory | navigation",run.transform,V.zero);
                accent = level==3 ? violet : level==4 ? amber : aqua;
                if (lab)
                {
                    lab.transform.SetParent(map,false);
                    lab.transform.localScale = level==3 ? new V(1.2f,1.15f,1.2f) : V.one;
                    lab.transform.localPosition = level==1 ? new V(7.72f,-2.66f,13.77f)/5.2f : V.zero;
                    lab.transform.localRotation=Quaternion.identity;
                    if (level!=1) lab.transform.Find("Lighting")?.gameObject.SetActive(false);
                    else foreach (var light in lab.GetComponentsInChildren<Light>())
                    {
                        light.range=Mathf.Clamp(light.range/5.2f,2.5f,6);
                        light.intensity=Mathf.Clamp(light.intensity/5,1,6);
                        light.shadows=LightShadows.None;
                    }
                }
                Environment();
                if (level<4)
                {
                    var surface=map.gameObject.AddComponent<NavMeshSurface>();
                    surface.collectObjects=CollectObjects.Children;
                    surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
                    surface.overrideVoxelSize=true;
                    surface.voxelSize=.09f;
                    Bake(surface);
                }
                Player();
                Actors();
                if (level<4) Portal();
                Lighting();
                DetailPass();
                UpgradeV2();
                FinishV2();
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var c in root.GetComponentsInChildren<Component>(true))
                        if (c && PrefabUtility.IsPartOfPrefabInstance(c))
                        {
                            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
                            if (c is Transform) PrefabUtility.RecordPrefabInstancePropertyModifications(c.gameObject);
                        }
                if (!EditorSceneManager.SaveScene(scene,path)) throw new IOException(path);
                Debug.Log("CAMPAIGN saved "+path);
            }
            var paths = Enumerable.Range(1,4).Select(PathFor).ToArray();
            var retained = EditorBuildSettings.scenes.Where(s=>!paths.Contains(s.path))
                .Select(s=>new EditorBuildSettingsScene(s.path,false));
            EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).Concat(retained).ToArray();
            if (PlayerSettings.productName=="GAY BAR") PlayerSettings.productName="DoomsdayGuardian3D";
            AssetDatabase.SaveAssets();
            CheckAll();
        }
        finally
        {
            if (!Application.isBatchMode && setup.Length>0 && setup.All(s=>!string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
    }

    static void Bake(NavMeshSurface surface)
    {
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        if (!surface.navMeshData) throw new InvalidOperationException("NavMesh bake failed.");
        string path=$"Assets/Scenes/GuardianNav{level}.asset";
        var existing=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        if (!existing) AssetDatabase.CreateAsset(surface.navMeshData,path);
        else
        {
            surface.RemoveData();
            EditorUtility.CopySerialized(surface.navMeshData,existing);
            surface.navMeshData=existing;
            surface.AddData();
            EditorUtility.SetDirty(existing);
        }
    }

    static GameObject Prefab(string path,Transform parent)
    {
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/"+path+".prefab");
        if (!asset) throw new FileNotFoundException(path);
        return (GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
    }

    static void Player()
    {
        var point = level==1 ? new V(-4.6f,.06f,4.15f) : level==2 ? new V(0,.06f,-10) :
                    level==3 ? new V(0,.06f,-12) : new V(0,.06f,-8);
        run.spawn=Group("Arrival",run.transform,point);
        run.spawn.rotation=Quaternion.Euler(0,level==1 ? 117 : 0,0);
        var root=Prefab("Prefabs/Nevillette_Ready 3",run.transform);
        root.transform.SetPositionAndRotation(point,run.spawn.rotation);
        root.transform.localScale=V.one;
        root.layer=2;
        var player=run.player=root.GetComponent<ShooterController>();
        var cc=root.GetComponent<CharacterController>();
        cc.radius=.32f;
        cc.height=1.8f;
        cc.center=V.up*.9f;
        cc.stepOffset=.23f;
        cc.skinWidth=.035f;
        cc.minMoveDistance=0;
        root.GetComponent<CapsuleCollider>().enabled=false;
        Object.DestroyImmediate(root.GetComponent<Rigidbody>());
        root.GetComponent<PlayerSoundEmitter>().enableTestKeys=false;
        player.walkSpeed=level==1 ? 3.4f : 4.25f;
        player.runSpeed=6.85f;
        player.gravity=-20;
        player.maxPitch=78;
        player.minPitch=-78;
        player.normalFOV=72;
        player.aimFOV=51;
        player.audioSource.volume=.51f;
        player.audioSource.playOnAwake=false;
        var cam=player.playerCamera.GetComponent<Camera>();
        cam.transform.localPosition=new V(0,1.58f,.025f);
        cam.transform.localRotation=Quaternion.identity;
        cam.nearClipPlane=.035f;
        cam.farClipPlane=100;
        cam.allowHDR=true;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
        var model=player.viewModel=Group("First person",cam.transform,new V(.19f,-.162f,.385f));
        var mesh=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ZZZ/wingman-apex-legends/source/gun/gun/wingman.obj");
        var item=Object.Instantiate(mesh,model);
        item.name="Sidearm";
        var weaponMat=Mat("Carbon",Color.white,0);
        weaponMat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ZZZ/wingman-apex-legends/textures/wingman_DefaultMaterial_BaseColor.png");
        EditorUtility.SetDirty(weaponMat);
        var renderers=item.GetComponentsInChildren<MeshRenderer>();
        foreach (var r in renderers) { r.sharedMaterials=Enumerable.Repeat(weaponMat,r.sharedMaterials.Length).ToArray(); r.shadowCastingMode=ShadowCastingMode.Off; }
        player.muzzlePoint=Group("Flash",model,new V(0,.066f,.18f));
        run.health=root.GetComponent<PlayerHealth>();
        run.health.maxHealth=100;
        var ui=Prefab("ShooterCharacter/Canvas",run.transform);
        var scaler=ui.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1280,720);
        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        run.hud.canvas=(RectTransform)ui.transform;
        var slider=run.health.healthSlider=ui.GetComponentInChildren<Slider>();
        slider.interactable=false;
        slider.transition=Selectable.Transition.None;
        slider.fillRect.GetComponent<Image>().color=new Color(.18f,.91f,.75f);
        run.hud.legacyHealth=(RectTransform)slider.transform;
        run.health.damageOverlay=ui.transform.Find("DamageOverlay").GetComponent<Image>();
        run.health.damageOverlay.color=new Color(.94f,.045f,.08f,0);
        ui.transform.Find("HealthText").gameObject.SetActive(false);
        ui.transform.Find("Crosshair").gameObject.SetActive(false);
        run.health.healthText=null;
        var fade=Prefab("Prefabs/UI/TransitionCanvas",null).GetComponent<FadeTransition>();
        fade.openingDelay=0;
        fade.openingFadeDuration=.55f;
        fade.fadeDuration=.42f;
        run.impacts=Particles("Contact",run.transform,amber,.25f,.045f,3.6f);
    }

    static void Actors()
    {
        V[] spawns = level==1 ? new[]{new V(2.45f,0,.65f)} : level==2 ?
            new[]{new V(-3,0,-3),new V(8,0,-3),new V(-10,0,2),new V(-3,0,7),new V(10,0,8)} :
            level==3 ? new[]{new V(4,0,8)} : Array.Empty<V>();
        run.enemies=new EnemyHealth[spawns.Length];
        for (int i=0;i<spawns.Length;i++)
        {
            if (!NavMesh.SamplePosition(spawns[i],out var hit,1.1f,NavMesh.AllAreas))
                throw new InvalidOperationException("Blocked spawn "+spawns[i]);
            bool pursuer=level==3;
            var unit=Prefab(pursuer?"Prefabs/Zombie Scream":"Prefabs/skinless zombie",run.transform);
            unit.transform.localScale=V.one*(pursuer?8:1);
            unit.transform.position=hit.position;
            unit.transform.rotation=Quaternion.LookRotation((run.spawn.position-hit.position).normalized);
            foreach (var c in unit.GetComponentsInChildren<Collider>()) c.enabled=false;
            var capsule=unit.GetComponent<CapsuleCollider>();
            capsule.enabled=true;
            capsule.isTrigger=false;
            capsule.radius=pursuer?.081f:.41f;
            capsule.height=pursuer?.49f:1.98f;
            capsule.center=V.up*capsule.height*.5f;
            var a=unit.GetComponent<NavMeshAgent>();
            if (!a) a=unit.AddComponent<NavMeshAgent>();
            a.enabled=false;
            a.radius=pursuer?.55f:.41f;
            a.height=pursuer?3.85f:1.9f;
            a.baseOffset=0;
            a.angularSpeed=480;
            a.acceleration=20;
            a.stoppingDistance=.84f;
            a.avoidancePriority=32+i*6;
            a.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            unit.GetComponent<Animator>().applyRootMotion=false;
            var health=run.enemies[i]=unit.GetComponent<EnemyHealth>();
            if (pursuer)
            {
                var s=run.siren=unit.GetComponent<HearingEnemyAI>();
                s.playerTransform=run.player.transform;
                s.normalMoveSpeed=1.8f;
                s.heardMoveSpeed=4.9f;
                s.directSenseRange=60;
                s.attackRange=2.65f;
                s.attackDamage=25;
                s.attackCooldown=2.25f;
                s.shockwaveMaxRadius=3.6f;
                s.shockwaveExpandSpeed=12;
                s.shockwaveDuration=.32f;
                s.shockwaveSpawnDelay=.66f;
                s.shockwaveOrigin=Group("Resonance",unit.transform,V.up*.11f);
                s.shockwavePrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/zombie-scream/ShockwaveSphere.prefab");
                s.enableTestKeyT=false;
                s.listenTriggerName=s.preListenMessage=s.startListenMessage=s.cycleListenWarningMessage="";
                s.useAnimationEvent=false;
                health.enabled=false;
            }
            else
            {
                unit.GetComponent<DamageZone>().enabled=false;
                unit.GetComponent<TargetHealth>().enabled=false;
                health.maxHealth=level==1 ? 75 : i==4 ? 125 : 100;
                var ai=unit.GetComponent<ZombieWalkWander>();
                ai.player=run.player.transform;
                ai.detectRange=level==1?4.25f:12+i;
                ai.loseTargetRange=35;
                ai.attackRange=1.62f;
                ai.attackCooldown=1.6f;
                ai.attackDamage=level==1 ? 9 : 14;
                ai.wanderSpeed=.82f;
                ai.chaseSpeed=level==1 ? 1.42f : 2.05f+i*.24f;
                ai.turnSpeed=9;
                ai.minWanderDistance=.6f;
                ai.wanderRadius=level==1?1.8f:4;
            }
        }
    }
}
