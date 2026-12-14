using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using V = UnityEngine.Vector3;

public static partial class GuardianSetup
{
    public static void VerifyPlay()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use batch mode");
        Prepare();
        GuardianPlayCheck.Launch();
    }

    [MenuItem("Guardian/2  Validate four levels")]
    public static void Validate()
    {
        Guard();
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try { CheckAll(); }
        finally
        {
            if (!Application.isBatchMode && setup.Length>0 && setup.All(s=>!string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
    }

    static void Require(bool ok,string message)
    {
        if (!ok) throw new InvalidOperationException("Campaign "+message);
    }

    static void CheckAll()
    {
        var active=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path);
        Require(active.SequenceEqual(Enumerable.Range(1,4).Select(PathFor)),"scene order");
        for (int l=1;l<=4;l++)
        {
            var scene=EditorSceneManager.OpenScene(PathFor(l));
            Physics.SyncTransforms();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                Require(component,scene.name+" missing component under "+root.name);
                if (!(component is MonoBehaviour)) continue;
                var so=new SerializedObject(component);
                var p=so.GetIterator();
                while (p.NextVisible(true))
                    if (p.propertyType==SerializedPropertyType.ObjectReference && p.objectReferenceValue==null &&
                        p.objectReferenceEntityIdValue!=default)
                        throw new InvalidOperationException("Broken link "+component.name+" / "+p.propertyPath);
            }
            var r=Object.FindObjectsByType<GuardianRun>().Single();
            Require(r.mission && r.Level==l && r.player && r.health && r.hud.canvas && r.hud.legacyHealth &&
                r.player.playerCamera && r.player.muzzleFlashPrefab && r.player.shootSound && r.spawn && r.sound && r.impacts,"bindings");
            Require(Object.FindObjectsByType<Camera>().Length==1 &&
                Object.FindObjectsByType<AudioListener>().Length==1 &&
                Object.FindObjectsByType<ShooterController>().Length==1,"duplicate player or view");
            Require(r.health.damageOverlay && r.health.healthSlider && Object.FindAnyObjectByType<FadeTransition>().fadeGroup,"UI");
            Require(r.player.GetComponent<CharacterController>().enabled && !r.player.GetComponent<CapsuleCollider>().enabled,"controller");
            Require(Physics.Raycast(r.spawn.position+V.up*.3f,V.down,.53f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"spawn ground "+l);
            if (l<4)
            {
                Require(Object.FindAnyObjectByType<NavMeshSurface>().navMeshData && r.gate &&
                    r.gate.nextSceneName==GuardianRun.Scenes[l] && r.gate.GetComponent<BoxCollider>().isTrigger,"exit or navigation");
                Require(r.enemies.Length==(l==2?5:1),"actor count");
                void Route(V end,string label)
                {
                    var path=new NavMeshPath();
                    Require(NavMesh.SamplePosition(r.spawn.position,out var start,1,NavMesh.AllAreas) &&
                        NavMesh.SamplePosition(end,out var dest,1.8f,NavMesh.AllAreas) &&
                        NavMesh.CalculatePath(start.position,dest.position,NavMesh.AllAreas,path) &&
                        path.status==NavMeshPathStatus.PathComplete,l+" unreachable "+label+" "+end);
                }
                Route(r.gate.transform.position-V.up*1.5f,"portal");
                foreach (var e in r.enemies)
                {
                    Require(e.GetComponent<NavMeshAgent>() && e.GetComponent<Animator>().runtimeAnimatorController,"enemy rig");
                    Require(!e.GetComponent<NavMeshAgent>().enabled,"agent must start after the surface");
                    Route(e.transform.position,e.name);
                }
                if (l==3)
                {
                    Require(r.siren && r.stations.Length==3 && r.stationLights.All(s=>s),"puzzle");
                    foreach (var t in r.stations) Route(t.position-t.forward*1.5f,t.name);
                }
            }
            else
            {
                Require(r.boss && r.boss.weakPoint && r.boss.debris.Length==5 && r.boss.circles.Length==5,"boss");
                var eye = r.player.playerCamera.position;
                var axis = r.boss.weakPoint.bounds.center-eye;
                Require(Physics.Raycast(eye,axis.normalized,out var hit,50,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && hit.collider==r.boss.weakPoint,
                    "core obstructed by "+hit.collider?.name);
            }
            Debug.Log($"CAMPAIGN PASS {scene.name} actors={r.enemies.Length} goal={r.mission.requiredKills} views=1");
        }
    }

    [MenuItem("Guardian/3  Build Windows x64")]
    public static void Windows()
    {
        Validate();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=Enumerable.Range(1,4).Select(PathFor).ToArray(),
            locationPathName="Builds/Windows/DoomsdayGuardian3D.exe",
            target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.StrictMode
        });
        Require(report.summary.result==BuildResult.Succeeded,report.summary.result.ToString());
        Debug.Log("CAMPAIGN BUILD PASS "+report.summary.totalSize);
    }
}
