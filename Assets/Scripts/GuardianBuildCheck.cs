#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Opt-in unattended installation check. Never runs when playing interactively.
public sealed class GuardianBuildCheck : MonoBehaviour
{
    int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CheckPackage()
    {
        if (!Application.isBatchMode || Array.IndexOf(Environment.GetCommandLineArgs(),"-guardian-check")<0) return;
        var host=new GameObject("Package verification");
        DontDestroyOnLoad(host);
        host.AddComponent<GuardianBuildCheck>();
    }

    void Awake() => Application.logMessageReceived+=Record;
    void OnDestroy() => Application.logMessageReceived-=Record;

    void Record(string message, string trace, LogType type)
    {
        if (type==LogType.Error || type==LogType.Exception || type==LogType.Assert) errors++;
    }

    IEnumerator Start()
    {
        for (int i=0;i<4;i++)
        {
            if (i>0) yield return SceneManager.LoadSceneAsync(GuardianRun.Scenes[i]);
            yield return null;
            yield return null;
            var run=GuardianRun.Active;
            bool ok=run && run.Level==i+1 && run.player.View && run.health.currentHealth>0 &&
                run.hud.canvas && run.mission.Progress==0 && GuardianInput.Move.enabled && GuardianInput.Attack.enabled &&
                (i==0 ? run.State==GuardianRun.ScreenState.Title : run.Playing);
            if (ok && i<3)
            {
                ok=run.gate && run.gate.nextSceneName==GuardianRun.Scenes[i+1] &&
                   NavMesh.SamplePosition(run.spawn.position,out _,1,NavMesh.AllAreas);
                foreach (var enemy in run.enemies)
                    ok &= enemy.GetComponent<NavMeshAgent>().isOnNavMesh;
            }
            if (ok) ok=run.player.capacity==20 && run.player.Ammo==20 && run.noise && run.depots.Length>0;
            if (ok && i==2) ok=run.puzzle && run.siren.Resolve==500 && run.puzzle.points.Length==8;
            if (ok && i==3) ok=run.boss && run.boss.rig && run.boss.HP==run.boss.maxHP && run.boss.maxHP==3000 &&
                run.boss.rig.cinders.isPlaying && run.boss.rig.smoke.isPlaying &&
                run.boss.rig.rift.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader.isSupported;
            if (!ok) errors++;
            Debug.Log($"DG PACKAGE {GuardianRun.Scenes[i]} ready={ok}");
        }
        yield return new WaitForSecondsRealtime(1f);
        Debug.Log($"DG PACKAGE RESULT errors={errors}");
        Application.Quit(errors==0 ? 0 : 1);
    }
}
#endif
