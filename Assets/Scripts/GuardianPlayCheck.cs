#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using static GuardianRun;
using V = UnityEngine.Vector3;

// Available only to an explicitly requested Editor batch test. No test keys in the player.
public sealed class GuardianPlayCheck : MonoBehaviour
{
    const string Flag="DG.PlayCheck";
    Gamepad pad;
    int errors;
    float deadline;
    bool done;
    public static void Launch()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Batch only");
        EditorSceneManager.OpenScene("Assets/Scenes/Level01_Laboratory.unity");
        SessionState.SetBool(Flag,true);
        EditorApplication.EnterPlaymode();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Application.isBatchMode || !SessionState.GetBool(Flag,false)) return;
        SessionState.EraseBool(Flag);
        var go=new GameObject("Editor play checks");
        DontDestroyOnLoad(go);
        go.AddComponent<GuardianPlayCheck>();
    }

    void Awake()
    {
        deadline=Time.realtimeSinceStartup+360;
        Application.logMessageReceived+=Track;
    }

    void Track(string message,string trace,LogType type)
    {
        if (type==LogType.Error || type==LogType.Exception || type==LogType.Assert) errors++;
    }

    void Update()
    {
        if (!done && (errors>0 || Time.realtimeSinceStartup>deadline)) Finish(false);
    }

    void Finish(bool ok)
    {
        done=true;
        Application.logMessageReceived-=Track;
        Debug.Log("DG CHECK RESULT "+(ok ? "PASS" : "FAIL")+" errors="+errors);
        EditorApplication.Exit(ok ? 0 : 3);
    }

    void Verify(bool good,string label)
    {
        if (!good) throw new InvalidOperationException("DG FAIL "+label);
        Debug.Log("DG PASS "+label);
    }

    void Send(GamepadState state) => InputSystem.QueueStateEvent(pad,state);
    IEnumerator Press(GamepadButton button)
    {
        Send(new GamepadState().WithButton(button));
        yield return null;
        yield return null;
        Send(default);
        yield return null;
        yield return null;
    }

    static void Place(V position)
    {
        var cc=Active.player.GetComponent<CharacterController>();
        cc.enabled=false;
        cc.transform.position=position;
        cc.enabled=true;
        Physics.SyncTransforms();
    }

    static void ShotAt(Collider target)
    {
        // Exercise actual physics and the same dispatch used by the player, with an unobstructed test ray.
        Vector3 aim=target.bounds.center;
        if (!Physics.Raycast(aim+V.back*(target.bounds.extents.z+.19f),V.forward,out var hit,5,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || !Bullet.ApplyHit(hit.collider,25))
            throw new InvalidOperationException("DG FAIL no hit on "+target.name);
    }

    static IEnumerator Until(Func<bool> ready,string label,float timeout=10)
    {
        float expiry=Time.realtimeSinceStartup+timeout;
        while (!ready())
        {
            if (Time.realtimeSinceStartup>expiry) throw new TimeoutException("DG FAIL "+label);
            yield return null;
        }
    }

    static IEnumerator SceneReady(int l)
    {
        yield return Until(()=>Active && Active.Level==l && Active.Playing && FadeTransition.Instance &&
            !FadeTransition.Instance.Busy,"load "+l,25);
        yield return null;
        yield return null;
        Debug.Log("DG PASS loaded "+l);
    }

    static IEnumerator Capture(string id)
    {
        if (SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) yield break;
        yield return null;
        var cam=Active.player.View;
        var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
        var ui=Active.hud.canvas.GetComponent<Canvas>();
        var old=RenderTexture.active;
        cam.targetTexture=target;
        ui.renderMode=RenderMode.ScreenSpaceCamera;
        ui.worldCamera=cam;
        ui.planeDistance=.045f;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active=target;
        var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,1280,720),0,0);
        pixels.Apply();
        System.IO.File.WriteAllBytes("Logs/DG-"+id+".png",pixels.EncodeToPNG());
        Destroy(pixels);
        cam.targetTexture=null;
        ui.renderMode=RenderMode.ScreenSpaceOverlay;
        ui.worldCamera=null;
        RenderTexture.active=old;
        RenderTexture.ReleaseTemporary(target);
    }

    IEnumerator Start()
    {
        Debug.Log("DG PLAY CHECK start "+SystemInfo.graphicsDeviceName);
        // Batch mode has no focused Game View. This copy is never saved to the project.
        var testSettings=Instantiate(InputSystem.settings);
        testSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        testSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings=testSettings;
        pad=InputSystem.AddDevice<Gamepad>();
        var keyboard=InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(keyboard);
        var mouse=InputSystem.AddDevice<Mouse>();
        InputSystem.EnableDevice(mouse);
        yield return new WaitForSecondsRealtime(.95f);
        Verify(Active && Active.State==ScreenState.Title,"title");
        yield return Capture("title");
        yield return Press(GamepadButton.DpadDown);
        yield return Press(GamepadButton.South);
        Verify(Active.State==ScreenState.Controls,"gamepad controls");
        yield return Press(GamepadButton.East);
        yield return Press(GamepadButton.DpadDown);
        yield return Press(GamepadButton.DpadDown);
        yield return Press(GamepadButton.South);
        Verify(Active.State==ScreenState.Settings,"settings navigation");
        float original=Active.Volume;
        var side=original<.8f ? GamepadButton.DpadRight : GamepadButton.DpadLeft;
        yield return Press(side);
        Verify(Mathf.Abs(Active.Volume-original)>.04f,"volume adjustment");
        yield return Press(side==GamepadButton.DpadRight?GamepadButton.DpadLeft:GamepadButton.DpadRight);
        yield return Press(GamepadButton.DpadDown);
        float look=Active.Sensitivity;
        var direction=look<2 ? GamepadButton.DpadRight : GamepadButton.DpadLeft;
        yield return Press(direction);
        Verify(Mathf.Abs(look-Active.Sensitivity)>.08f,"sensitivity adjustment");
        yield return Press(direction==GamepadButton.DpadRight?GamepadButton.DpadLeft:GamepadButton.DpadRight);
        yield return Press(GamepadButton.East);
        yield return Press(GamepadButton.South);
        yield return SceneReady(1);
        yield return Capture("level1");
        var first=Active;
        first.CrossPortal(Scenes[1]);
        Verify(first.Playing,"gate locked");
        yield return Press(GamepadButton.Start);
        Verify(first.State==ScreenState.Pause && Time.timeScale==0,"pause");
        yield return Press(GamepadButton.Start);
        Verify(first.Playing && Time.timeScale==1,"resume");
        var startPos=first.player.transform.position;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));
        yield return new WaitForSeconds(.185f);
        Debug.Log($"DG keyboard move={GuardianInput.Move.ReadValue<Vector2>()} sprint={GuardianInput.Sprint.IsPressed()} W={keyboard.wKey.isPressed} delta={first.player.transform.position-startPos}");
        Verify(GuardianInput.Sprint.IsPressed() && GuardianInput.Move.ReadValue<Vector2>().y>.9f,"W and Shift bindings");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        yield return null;
        Verify((first.player.transform.position-startPos).magnitude>.82f,"keyboard sprint");
        Place(first.spawn.position);
        yield return null;
        var initial=first.player.transform.position;
        Send(new GamepadState { leftStick=Vector2.up,rightStick=Vector2.right*.38f,leftTrigger=1 });
        yield return new WaitForSeconds(.22f);
        Verify(V.Distance(initial,first.player.transform.position)>.1f && first.player.Aiming &&
            Quaternion.Angle(first.spawn.rotation,first.player.transform.rotation)>1,"analog move look ADS");
        Send(default);
        yield return null;
        var rotation=first.player.transform.rotation;
        InputSystem.QueueStateEvent(mouse,new MouseState {delta=new Vector2(35,0)}.WithButton(MouseButton.Right));
        yield return null;
        yield return null;
        Verify(first.player.Aiming && Quaternion.Angle(rotation,first.player.transform.rotation)>1,"mouse turn and aim");
        InputSystem.QueueStateEvent(mouse,new MouseState());
        yield return null;
        var zombie=first.enemies[0];
        var agent=zombie.GetComponent<NavMeshAgent>();
        Verify(agent.enabled && agent.isOnNavMesh,"agent placed");
        Place(zombie.transform.position+V.back*1.25f);
        float hp=first.health.currentHealth;
        // Stop an attack in its wind-up. A temporary physical barrier must block melee and a camera ray.
        yield return new WaitForSeconds(.1f);
        var barrier=new GameObject("Occlusion fixture");
        var wall=barrier.AddComponent<BoxCollider>();
        wall.size=new V(2,2.5f,.08f);
        barrier.transform.position=(zombie.transform.position+first.player.transform.position)*.5f+V.up*1.1f;
        Physics.SyncTransforms();
        first.player.transform.rotation=Quaternion.LookRotation(V.ProjectOnPlane(zombie.transform.position-first.player.transform.position,V.up));
        InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
        yield return new WaitForSeconds(.085f);
        InputSystem.QueueStateEvent(mouse,new MouseState());
        yield return new WaitForSeconds(.52f);
        Verify(first.health.currentHealth==hp && zombie.currentHealth==zombie.maxHealth && first.player.Ammo<12,
            "physical cover blocks melee and left-click ray");
        Destroy(barrier);
        yield return null;
        yield return Until(()=>first.health.currentHealth<hp,"zombie damage",5);
        Verify(!first.health.IsDead,"zombie damage via player health");
        first.player.transform.rotation=Quaternion.LookRotation(V.ProjectOnPlane(zombie.transform.position-first.player.transform.position,V.up));
        Send(new GamepadState { rightTrigger=1 });
        yield return new WaitForSeconds(.28f);
        Send(default);
        yield return null;
        Verify(first.player.Ammo<12 && zombie.currentHealth<zombie.maxHealth,"RT ray hit");
        yield return Press(GamepadButton.West);
        yield return Until(()=>first.player.Ammo==12,"reload",4);
        Verify(first.player.Ammo==12,"X reload");
        if (zombie && !zombie.Dead) zombie.TakeDamage(150);
        Verify(first.mission.IsMissionCompleted && first.gateField.activeInHierarchy,"objective 1");
        Place(new V(1.88f,.05f,-.7f));
        first.player.transform.rotation=Quaternion.Euler(0,180,0);
        yield return Capture("gate");
        Place(first.gate.transform.position-V.up*1.48f);
        yield return SceneReady(2);
        yield return Capture("level2");
        Verify(Active.enemies.Length==5,"five enemies");
        var chaser=Active.enemies[0];
        var pos=chaser.transform.position;
        yield return new WaitForSeconds(.65f);
        Verify((pos-chaser.transform.position).magnitude>.14f,"moving agent");
        foreach (var enemy in Active.enemies)
        {
            for (int i=0;i<5 && !enemy.Dead;i++) ShotAt(enemy.GetComponent<CapsuleCollider>());
            enemy.TakeDamage(10);
        }
        Verify(Active.mission.Progress==5 && Active.mission.IsMissionCompleted,"unique kills");
        Place(Active.gate.transform.position-V.up*1.48f);
        yield return SceneReady(3);
        yield return Capture("level3");
        var r=Active;
        var s=r.siren;
        Place(s.transform.position+V.back*2);
        yield return new WaitForSeconds(.2f);
        ShotAt(s.GetComponent<CapsuleCollider>());
        float at=Time.time;
        V frozen=s.transform.position;
        r.player.transform.rotation=Quaternion.identity;
        Verify(s.Stunned>4.9f && !s.TryStun(),"stun starts, no refresh");
        yield return Capture("pursuer");
        yield return Until(()=>Time.time-at>4.75f,"stun duration");
        Verify(s.Stunned>0 && (frozen-s.transform.position).magnitude<.08f && r.health.currentHealth==100,"no motion or attack while stunned");
        Place(r.stations[0].position-r.stations[0].forward*1.6f);
        yield return Press(GamepadButton.North);
        Verify(r.mission.Progress==0,"wrong order rejected");
        yield return new WaitForSeconds(.8f);
        Verify(Time.time-at>=5 && s.Stunned==0 && !s.TryStun() &&
            (frozen-s.transform.position).magnitude>.1f,"pursuit resumes during immunity");
        Place(r.stations[1].position-r.stations[1].forward*1.6f);
        yield return null;
        yield return Press(GamepadButton.North);
        Verify(r.mission.Progress==1,"Y terminal");
        r.health.TakeDamage(200);
        Verify(r.State==ScreenState.Dead,"death");
        yield return null;
        yield return null;
        yield return Press(GamepadButton.South);
        yield return SceneReady(3);
        Verify(Active!=r && Active.health.currentHealth==100 && Active.mission.Progress==0 &&
            Active.siren.Protected<=0 && !Active.gateField.activeSelf,"puzzle reset");
        foreach (char c in Code)
        {
            var t=Active.stations[c-'A'];
            Place(t.position-t.forward*1.6f);
            yield return null;
            yield return Press(GamepadButton.North);
        }
        Verify(Active.mission.IsMissionCompleted && Active.gateField.activeSelf,"BCA unlock");
        Place(Active.gate.transform.position-V.up*1.48f);
        yield return SceneReady(4);
        var b=Active.boss;
        yield return Capture("level4");
        var origin=Active.player.View.transform.position;
        var toCore=b.weakPoint.bounds.center-origin;
        Verify(Physics.Raycast(origin,toCore.normalized,out var sight,50,Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore) && sight.collider==b.weakPoint,"core exposed to spawn ray");
        yield return Until(()=>b.Mode==CoreWarden.Phase.Mark,"slam");
        Verify(b.Danger && !b.Meteors,"slam warning");
        yield return new WaitForSeconds(.25f);
        yield return Capture("warning");
        yield return Press(GamepadButton.Start);
        float remaining=b.Remaining;
        yield return new WaitForSecondsRealtime(.18f);
        Verify(!Active.Playing && Mathf.Abs(remaining-b.Remaining)<.001f,"pause freezes boss warning");
        yield return Press(GamepadButton.Start);
        yield return Until(()=>b.Mode==CoreWarden.Phase.Exposed,"slam impact");
        Verify(Active.health.currentHealth==65,"slam damage");
        float before = b.HP;
        Verify(Bullet.ApplyHit(sight.collider,25) && Mathf.Approximately(before-b.HP,60),"core damage multiplier");
        int n=0;
        while (b.HP>CoreWarden.MaxHP*.49f && n++<40) ShotAt(b.weakPoint);
        Verify(b.Enraged && b.HP>0,"weak point and phase 2");
        yield return Until(()=>b.Mode==CoreWarden.Phase.Mark && b.Meteors,"meteors");
        Place(new V(-12,.05f,-7));
        yield return Until(()=>b.Mode==CoreWarden.Phase.Exposed,"meteor dodge");
        Verify(Active.health.currentHealth==65,"dodge avoids damage");
        for (int i=0;i<50 && b.HP>0;i++) ShotAt(b.weakPoint);
        yield return Until(()=>Active.State==ScreenState.Victory,"victory");
        Verify(b.HP==0 && !Active.Playing,"victory and combat stop");
        yield return Capture("victory");
        yield return null;
        yield return null;
        yield return Press(GamepadButton.South);
        yield return Until(()=>Active && Active.Level==1 && Active.State==ScreenState.Title,"menu");
        Verify(Deaths==1 && Active.Level==1,"return to title");
        Finish(errors==0);
    }
}
#endif
