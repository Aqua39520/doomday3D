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
        if (!Active.sound.Routed || FindObjectsByType<GuardianAudio>().Length!=1 || FindObjectsByType<AudioSource>().Length>30)
            throw new InvalidOperationException("DG FAIL audio lifecycle "+l);
        Debug.Log("DG PASS routed, one audio owner, bounded sources "+l);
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
        System.IO.File.WriteAllBytes("Logs/V3-"+id+".png",pixels.EncodeToPNG());
        Destroy(pixels);
        cam.targetTexture=null;
        ui.renderMode=RenderMode.ScreenSpaceOverlay;
        ui.worldCamera=null;
        RenderTexture.active=old;
        RenderTexture.ReleaseTemporary(target);
    }

    IEnumerator UsePoint(int id)
    {
        var t=Active.puzzle.points[id];
        Place(t.position-t.forward*1.45f+V.up*.05f);
        yield return null;
        yield return null;
        Verify(Active.puzzle.Nearby==id,"reachable "+id);
        yield return Press(GamepadButton.North);
    }

    static bool Mixed(string bus,float value) =>
        Active.sound.score.mixer.GetFloat(bus,out float gain) && Mathf.Abs(gain-GuardianAudio.Decibels(value))<.01f;

    IEnumerator Dodge(CoreWarden b,CoreWarden.Pattern expected)
    {
        float hp=Active.health.currentHealth;
        yield return Until(()=>b.Mode==CoreWarden.Phase.Mark,"next warning");
        Verify(b.Attack==expected && b.Danger && Active.sound.Charging,"marked with audio "+expected);
        int count=0;
        do
        {
            count++;
            var player=Active.player.transform;
            float from=player.position.x;
            int side=from>1?-1:1;
            player.rotation=Quaternion.identity;
            Send(new GamepadState {leftStick=Vector2.right*side}.WithButton(GamepadButton.LeftStick));
            while (b.Mode==CoreWarden.Phase.Mark && Mathf.Abs(player.position.x-from)<8.5f) yield return null;
            Send(default);
            yield return null;
            Verify(Mathf.Abs(player.position.x-from)>b.Radius && !b.Danger,"L3 sprint outside "+expected+" "+count);
            // Look back at the telegraph after the actual dodge so the capture includes the hit area.
            player.rotation=Quaternion.LookRotation(V.ProjectOnPlane(b.Targets[0]-player.position,V.up));
            if (expected==CoreWarden.Pattern.Meteors)
            {
                yield return Until(()=>b.Remaining<.25f,"incoming fire");
                yield return Capture("meteorTrail");
            }
            yield return Until(()=>b.Mode==CoreWarden.Phase.Strike,"cast");
            yield return new WaitForSeconds(expected==CoreWarden.Pattern.Shock?.56f:.19f);
            var mix=Active.sound;
            var clips=mix.score;
            var expectedClip=expected switch {
                CoreWarden.Pattern.Meteors=>clips.impact, CoreWarden.Pattern.Beam=>clips.ray,
                CoreWarden.Pattern.Shock=>clips.pulse,_=>clips.rupture };
            Verify(!mix.Charging && mix.LastStrike==expectedClip,"strike audio "+expected);
            if (expected==CoreWarden.Pattern.Beam) Verify(b.rig.beam.gameObject.activeInHierarchy,"beam VFX");
            if (expected==CoreWarden.Pattern.Shock) Verify(b.rig.shock.gameObject.activeInHierarchy,"wave VFX");
            if (expected==CoreWarden.Pattern.Spines) Verify(b.rig.spikes[0].gameObject.activeInHierarchy,"spike VFX");
            yield return Capture(expected.ToString()+count);
            player.rotation=Quaternion.identity;
            yield return Until(()=>b.Mode!=CoreWarden.Phase.Strike,"post strike");
        } while (b.Mode==CoreWarden.Phase.Mark && count<4);
        Verify(b.Mode==CoreWarden.Phase.Exposed && Active.health.currentHealth==hp &&
            (expected!=CoreWarden.Pattern.Chain || count==2),"evade "+expected);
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
        GuardianMixProbe.Attach("01");
        yield return new WaitForSecondsRealtime(.95f);
        Verify(Active && Active.State==ScreenState.Title,"title");
        Verify(Active.sound.VerifyWaveforms() && Active.player.shootSound.length>Active.player.soundStartTime,"cue waveform samples and source clip");
        yield return Capture("title");
        yield return Press(GamepadButton.DpadDown);
        yield return Press(GamepadButton.South);
        Verify(Active.State==ScreenState.Controls,"gamepad controls");
        yield return Press(GamepadButton.East);
        yield return Press(GamepadButton.DpadDown);
        yield return Press(GamepadButton.DpadDown);
        yield return Press(GamepadButton.South);
        Verify(Active.State==ScreenState.Settings,"settings navigation");
        yield return Capture("mix");
        float original=Active.Volume;
        var side=original<.8f ? GamepadButton.DpadRight : GamepadButton.DpadLeft;
        yield return Press(side);
        Verify(Mathf.Abs(Active.Volume-original)>.04f && Mixed("Master",Active.Volume),"master mixer adjustment");
        yield return Press(side==GamepadButton.DpadRight?GamepadButton.DpadLeft:GamepadButton.DpadRight);
        yield return Press(GamepadButton.DpadDown);
        float look=Active.Sensitivity;
        var direction=look<2 ? GamepadButton.DpadRight : GamepadButton.DpadLeft;
        yield return Press(direction);
        Verify(Mathf.Abs(look-Active.Sensitivity)>.08f,"sensitivity adjustment");
        yield return Press(direction==GamepadButton.DpadRight?GamepadButton.DpadLeft:GamepadButton.DpadRight);
        int bus=0;
        foreach(string label in new[]{"Music","SFX","Enemy","Ambient"})
        {
            yield return Press(GamepadButton.DpadDown);
            float oldValue=Active.sound.Gain(bus);
            bool up=oldValue<.8f;
            yield return Press(up?GamepadButton.DpadRight:GamepadButton.DpadLeft);
            float value=Active.sound.Gain(bus);
            Verify(Mathf.Abs(value-oldValue)>.04f && Mixed(label,value) &&
                Mathf.Approximately(PlayerPrefs.GetFloat("DG."+label),value),"independent mixer "+label);
            yield return Press(up?GamepadButton.DpadLeft:GamepadButton.DpadRight);
            Verify(Mixed(label,oldValue),"restored mixer "+label);
            bus++;
        }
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
        Verify(first.health.currentHealth==hp && zombie.currentHealth==zombie.maxHealth && first.player.Ammo<20,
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
        Verify(first.player.Ammo<20 && zombie.currentHealth<zombie.maxHealth,"RT ray hit");
        int missing=20-first.player.Ammo;
        Verify(missing>=2 && missing<=3 && first.player.Dispersion>0,"rate and spread");
        float reloadAt=Time.time;
        yield return Press(GamepadButton.West);
        yield return Until(()=>first.player.Ammo==20,"reload",4);
        Verify(first.player.Ammo==20 && first.player.Reserve==first.player.startingReserve-missing && Time.time>=reloadAt+1.78f,"X reload time and reserve");
        if (zombie && !zombie.Dead) zombie.TakeDamage(150);
        Verify(first.mission.IsMissionCompleted && first.gateField.activeInHierarchy,"objective 1");
        var depot=first.depots[0];
        Place(depot.transform.position-depot.transform.forward*1.3f+V.up*.05f);
        yield return null;
        yield return Press(GamepadButton.North);
        Verify(first.player.Reserve>first.player.startingReserve && depot.Remaining>0 && !depot.Collect(first),"Y supply and cooldown");
        Place(new V(1.88f,.05f,-.7f));
        first.player.transform.rotation=Quaternion.Euler(0,180,0);
        yield return Capture("gate");
        Place(first.gate.transform.position-V.up*1.48f);
        yield return SceneReady(2);
        GuardianMixProbe.Attach("02");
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
        GuardianMixProbe.Attach("03-contact");
        yield return Capture("level3");
        var r=Active;
        var s=r.siren;
        yield return Until(()=>s.Listening,"listening",9);
        Send(new GamepadState().WithButton(GamepadButton.East));
        yield return null;
        yield return null;
        Verify(r.player.Quiet && !s.Tracking,"B quiet, silent outside proximity");
        Send(default);
        yield return new WaitForSeconds(.65f);
        Verify(r.sound.Current==GuardianAudio.Mood.Listening && r.sound.MusicLevel<r.sound.score.themeGain*.35f,
            "soundtrack drops while listening");
        var signal=r.spawn.position;
        r.noise.EmitSound(signal,55);
        Verify(s.Tracking && (signal-s.LastSignal).sqrMagnitude<.01f,"sound investigation");
        Place(s.transform.position+V.back*2);
        yield return Until(()=>r.sound.Charging,"siren telegraph",3);
        Verify(r.sound.Contacts==1 && s.alertAudioSource.outputAudioMixerGroup==r.sound.score.enemy,"one spatial contact siren");
        yield return Until(()=>r.sound.ShockReleases==1,"shockwave cue",3);
        float afterWave=r.health.currentHealth;
        Verify(afterWave==100-s.attackDamage && !r.sound.Charging && r.sound.PursuitWeight>.97f,"shock audio coincides with damage");
        yield return Until(()=>r.sound.Charging,"second windup",4);
        ShotAt(s.GetComponent<CapsuleCollider>());
        Verify(s.alertAudioSource && s.alertAudioSource.spatialBlend>.5f,"siren spatial audio source");
        Verify(s.Stunned<=0 && s.Resolve==475 && s.Tracking,"single hit leaves 475");
        for (int i=0;i<18;i++) ShotAt(s.GetComponent<CapsuleCollider>());
        Verify(s.Resolve==25 && s.Stunned<=0,"19 hits still active");
        ShotAt(s.GetComponent<CapsuleCollider>());
        float at=Time.time;
        V frozen=s.transform.position;
        r.player.transform.rotation=Quaternion.identity;
        Verify(s.Resolve==0 && s.Stunned>4.9f && !s.ApplyStrain(25),"20 hits stun without refresh");
        yield return new WaitForSeconds(.45f);
        Verify(r.sound.Current==GuardianAudio.Mood.Stunned && !r.sound.Charging && r.sound.PursuitWeight<.2f,"stun cancels telegraph and pursuit");
        Verify(s.halo.gameObject.activeInHierarchy && s.disruption.isPlaying,"disruption visuals");
        Place(frozen+V.back*4);
        yield return Capture("pursuer");
        Place(frozen+V.back*2);
        yield return Until(()=>Time.time-at>4.65f,"stun duration");
        Verify(s.Stunned>0 && (frozen-s.transform.position).magnitude<.08f && r.health.currentHealth==afterWave && r.sound.ShockReleases==1,"no motion or attack while stunned");
        Place(r.spawn.position);
        yield return new WaitForSeconds(.95f);
        Verify(Time.time-at>=5 && s.Stunned==0 && s.Resolve==500 && s.Protected>0 && !s.ApplyStrain(25),"resolve recovery and immunity");
        r.noise.EmitSound(signal,55);
        yield return new WaitForSeconds(.6f);
        Verify(!s.Tracking && r.sound.Current==GuardianAudio.Mood.Exploration && r.sound.PursuitWeight==0,
            "V2.1 recovery and wandering ignore distant sound");
        yield return UsePoint(2);
        Verify(r.mission.Progress==0,"breaker locked");
        yield return UsePoint(0);
        Verify(r.mission.Progress==1,"Y fuse");
        r.health.TakeDamage(200);
        Verify(r.State==ScreenState.Dead,"death");
        yield return null;
        yield return null;
        yield return Press(GamepadButton.South);
        yield return SceneReady(3);
        GuardianMixProbe.Attach("03-search");
        var p=Active.puzzle;
        Verify(Active!=r && Active.health.currentHealth==100 && Active.mission.Progress==0 && p.Fuses==0 &&
            Active.siren.Protected<=0 && !Active.gateField.activeSelf,"puzzle reset");
        var mix=Active.sound;
        yield return Until(()=>Active.siren.Listening,"second listening");
        Active.noise.EmitSound(new V(0,0,-6),55);
        yield return Until(()=>mix.PursuitWeight>.95f,"music reaches pursuit");
        Verify(mix.Current==GuardianAudio.Mood.Pursuit,"chase cue from a distant signal");
        yield return Until(()=>Active.siren.Searching,"investigate last position");
        yield return new WaitForSeconds(1.05f);
        Verify(mix.Current==GuardianAudio.Mood.Search && mix.PursuitWeight>.35f && mix.PursuitWeight<.63f &&
            mix.Footfalls>0,"search retains reduced chase layer and spatial strides");
        yield return Until(()=>!Active.siren.Tracking,"end chase");
        yield return new WaitForSeconds(2.1f);
        Verify(mix.Current==GuardianAudio.Mood.Exploration && mix.PursuitWeight<.01f,"return to exploration after real disengagement");
        for (int i=0;i<6;i++)
        {
            yield return UsePoint(i);
            Verify(Active.mission.Progress==i+1,"puzzle node "+i);
        }
        yield return UsePoint(6);
        Verify(p.Keypad && Time.timeScale==0 && p.Powered && p.Records==3,"archive decoder");
        yield return Capture("keypad");
        yield return Press(GamepadButton.East);
        Verify(!p.Keypad && Time.timeScale>0 && !p.Authorized,"cancel decoder");
        yield return UsePoint(6);
        yield return Press(GamepadButton.South);
        Verify(!p.Keypad && !p.Authorized && Active.noise.LastRadius>=50,"invalid combination alarm");
        yield return UsePoint(6);
        string[] notes=p.Journal.Trim().Split('\n');
        foreach (int j in new[]{2,0,1})
        {
            int digit=notes[j][notes[j].Length-1]-'0';
            for (int k=0;k<digit;k++) yield return Press(GamepadButton.DpadUp);
            yield return Press(GamepadButton.DpadRight);
        }
        yield return Press(GamepadButton.South);
        Verify(p.Authorized && !p.Keypad && Time.timeScale==1,"reverse chronology via gamepad");
        yield return UsePoint(7);
        Verify(p.ChargingGate && !Active.gateField.activeSelf,"synchronization");
        Place(Active.spawn.position);
        yield return Until(()=>Active.mission.IsMissionCompleted,"escape",16);
        Verify(p.Left>40 && Active.gateField.activeSelf && Active.mission.Progress==8,"escape countdown and portal");
        Place(Active.gate.transform.position-V.up*1.48f);
        yield return SceneReady(4);
        GuardianMixProbe.Attach("04");
        var b=Active.boss;
        Verify(b.Cinematic && !b.Hit(25,b.weakPoint),"arrival protected");
        yield return new WaitForSeconds(1.65f);
        yield return Capture("arrival");
        yield return Until(()=>!b.Cinematic,"arrival");
        yield return new WaitForSeconds(.24f);
        Verify(b.rig.smoke.isPlaying && b.rig.cinders.isPlaying && b.HP==3000,"ash and firestorm");
        yield return Capture("level4");
        var origin=Active.player.View.transform.position;
        var toCore=b.weakPoint.bounds.center-origin;
        Verify(Physics.Raycast(origin,toCore.normalized,out var sight,50,Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore) && sight.collider==b.weakPoint,"core exposed to spawn ray");
        yield return Until(()=>b.Mode==CoreWarden.Phase.Mark,"slam");
        Verify(b.Danger && b.Attack==CoreWarden.Pattern.Palm,"slam warning");
        yield return new WaitForSeconds(.25f);
        Verify(b.rig.marks[0].gameObject.activeSelf && b.rig.convergence.isPlaying,"mark and charging VFX");
        yield return Capture("warning");
        yield return Press(GamepadButton.Start);
        float remaining=b.Remaining;
        yield return new WaitForSecondsRealtime(.18f);
        Verify(!Active.Playing && AudioListener.pause && Active.sound.Charging && Mathf.Abs(remaining-b.Remaining)<.001f,"pause freezes boss warning");
        yield return Press(GamepadButton.Start);
        yield return Until(()=>b.Mode==CoreWarden.Phase.Exposed,"slam impact");
        Verify(Active.health.currentHealth==100-b.palmDamage && Active.sound.LastStrike==Active.sound.score.palm,"slam damage and cue");
        float before = b.HP;
        Verify(Bullet.ApplyHit(sight.collider,25) && Mathf.Abs(before-b.HP-25*b.coreScale*b.exposedScale)<.01f,"core damage multiplier");
        var pc=Active.player;
        var directionToCore=b.weakPoint.bounds.center-pc.View.transform.position;
        float aimAngle=Mathf.Atan2(directionToCore.y,V.ProjectOnPlane(directionToCore,V.up).magnitude)*Mathf.Rad2Deg;
        InputSystem.QueueStateEvent(mouse,new MouseState {delta=new Vector2(0,aimAngle/(pc.mouseSensitivity*Active.Sensitivity*.062f))});
        yield return null;
        yield return null;
        before=b.HP;
        Send(new GamepadState {rightTrigger=1});
        yield return null;
        yield return null;
        Send(default);
        yield return null;
        Verify(pc.Ammo==19 && Mathf.Abs(before-b.HP-25*b.coreScale*b.exposedScale)<.01f,"RT from player through exposed weak point");
        InputSystem.QueueStateEvent(mouse,new MouseState {delta=new Vector2(0,-aimAngle/(pc.mouseSensitivity*Active.Sensitivity*.062f))});
        yield return null;
        yield return Dodge(b,CoreWarden.Pattern.Spines);
        for(int i=0;b.Stage==1 && i<40;i++) Bullet.ApplyHit(b.weakPoint,25);
        Verify(b.Stage==2 && b.HP>0,"phase 2");
        yield return Dodge(b,CoreWarden.Pattern.Meteors);
        Verify(Active.sound.DrumWeight>.98f && Active.sound.ChoirWeight==0,"second stage percussion");
        yield return Dodge(b,CoreWarden.Pattern.Beam);
        yield return Dodge(b,CoreWarden.Pattern.Chain);
        for(int i=0;b.Stage==2 && i<40;i++) Bullet.ApplyHit(b.weakPoint,25);
        Verify(b.Stage==3 && b.HP>0,"phase 3");
        yield return Dodge(b,CoreWarden.Pattern.Shock);
        Verify(Active.sound.ChoirWeight>.98f,"third stage choir");
        for (int i=0;i<50 && b.HP>0;i++) Bullet.ApplyHit(b.weakPoint,25);
        Verify(b.Cinematic && b.HP==0 && Active.Playing,"collapse before victory");
        yield return new WaitForSeconds(1.35f);
        yield return Capture("collapse");
        yield return Until(()=>Active.State==ScreenState.Victory,"victory");
        Verify(b.HP==0 && !Active.Playing && Active.sound.VictoryStarted,"victory score and combat stop");
        yield return Capture("victory");
        yield return new WaitForSecondsRealtime(2.5f);
        yield return null;
        yield return null;
        yield return Press(GamepadButton.South);
        yield return Until(()=>Active && Active.Level==1 && Active.State==ScreenState.Title,"menu");
        Verify(Deaths==1 && Active.Level==1,"return to title");
        Finish(errors==0);
    }
}
#endif
