using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public sealed class GuardianRun : MonoBehaviour
{
    public enum ScreenState { Title, Controls, Settings, Playing, Pause, Dead, Victory, Loading }
    public static GuardianRun Active { get; private set; }
    public static readonly string[] Scenes = { "Level01_Laboratory", "Level02_Laboratory", "Level03_Laboratory", "Level04_Core" };
    public static readonly string[] Titles = { "病毒爆發", "感染擴散", "失控實驗區", "最終核心" };
    public MissionManager mission;
    public ShooterController player;
    public PlayerHealth health;
    public GuardianHUD hud;
    public GuardianAudio sound;
    public Transform spawn;
    public EnemyHealth[] enemies;
    public HearingEnemyAI siren;
    public CoreWarden boss;
    public SupplyDepot[] depots;
    public SupplyDepot NearDepot { get; private set; }
    public PlayerSoundEmitter noise;
    public IsolationPuzzle puzzle;
    public bool InputHeld => (puzzle && puzzle.Keypad) || (boss && boss.Cinematic);
    public void SuppressInput() => unlockFrame=Time.frameCount+1;
    public Transform[] stations;
    public Renderer[] stationLights;
    public Material solved;
    public PortalTeleport gate;
    public GameObject gateField;
    public Renderer gateRim;
    public ParticleSystem impacts;
    public Light beacon;
    public int Level => mission.missionNumber;
    public ScreenState State { get; private set; }
    public bool Playing => State == ScreenState.Playing && Time.frameCount > unlockFrame;
    public float Sensitivity { get; private set; }
    public float Volume { get; private set; }
    public float Elapsed { get; private set; }
    public float HitUntil { get; private set; }
    public string Notice { get; private set; }
    public float NoticeUntil { get; private set; }


    public static int Deaths { get; private set; }
    public static float TotalSeconds { get; private set; }
    static bool replay;
    int unlockFrame;
    ScreenState previousMenu;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession()
    {
        Active = null;
        replay = false;
        Deaths = 0;
        TotalSeconds = 0;
    }

    void Awake()
    {
        Active = this;
        GuardianInput.Connect();
        Volume = Mathf.Clamp01(PlayerPrefs.GetFloat("DG.Volume", .72f));
        Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("DG.Look", 1), .3f, 2.5f);
        AudioListener.volume = Volume<=0 ? 0 : 1;
        State = Level == 1 && !replay ? ScreenState.Title : ScreenState.Playing;
        replay = false;
        Time.timeScale = State == ScreenState.Playing ? 1 : 0;
    }

    void Start()
    {
        // Standalone instantiates native agents before the surface's OnEnable.
        // Start runs after all surfaces have registered their baked data.
        foreach (var enemy in enemies)
        {
            var agent=enemy.GetComponent<UnityEngine.AI.NavMeshAgent>();
            agent.enabled=true;
            if (!agent.isOnNavMesh)
                Debug.LogError($"No navigation at {enemy.name} in {gameObject.scene.name}");
        }
        hud.Initialize(this);
        Change(State);
        if (gateField) gateField.SetActive(false);
        if (State == ScreenState.Title)
            foreach (var enemy in enemies)
            {
                var animator = enemy.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Update(.04f);
            }
    }

    void OnDestroy()
    {
        if (Active != this) return;
        Active = null;
        Time.timeScale = 1;
        AudioListener.pause = false;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    void Change(ScreenState next)
    {
        if (next == ScreenState.Playing && State == ScreenState.Title)
            player.playerCamera.localRotation = Quaternion.identity;
        State = next;
        bool play = next == ScreenState.Playing;
        Time.timeScale = play ? 1 : 0;
        unlockFrame = Time.frameCount + 1;
        Cursor.lockState = play ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !play;
        bool title = next==ScreenState.Title || (next==ScreenState.Settings || next==ScreenState.Controls) &&
            previousMenu==ScreenState.Title;
        AudioListener.pause = !play && !title && next!=ScreenState.Loading;
        sound.Screen(next);
        if (player.viewModel) player.viewModel.gameObject.SetActive(play && !(boss && boss.Cinematic));
        hud.Show(next);
    }

    void OnApplicationFocus(bool focus)
    {
        if (!focus && !Application.isBatchMode && Playing && !(puzzle && puzzle.Keypad)) Change(ScreenState.Pause);
    }

    void Update()
    {
        if (State == ScreenState.Loading) return;
        if (State == ScreenState.Title || (State == ScreenState.Settings || State == ScreenState.Controls)
            && previousMenu == ScreenState.Title)
        {
            player.playerCamera.localRotation = Quaternion.Euler(5, 12 + 4 * Mathf.Sin(Time.unscaledTime * .34f), 0);
        }
        if (State != ScreenState.Playing)
        {
            if (Time.frameCount > unlockFrame) hud.ReadMenu();
            return;
        }
        if (puzzle && puzzle.Keypad) {puzzle.ReadCode();return;}
        if (!Playing) return;
        if (GuardianInput.Pause.WasPressedThisFrame())
        {
            Change(ScreenState.Pause);
            return;
        }

        Elapsed += Time.deltaTime;
        TotalSeconds += Time.deltaTime;
        if (!boss && beacon) beacon.intensity = 1 + Mathf.Pow(.5f + .5f * Mathf.Sin(Time.time * 4), 4) * 11;
        if (player.transform.position.y < -3) health.TakeDamage(health.maxHealth);
        if (InputHeld) return;
        if (puzzle) puzzle.Tick();
        if (!InputHeld) Supplies();
        if (gate && mission.IsMissionCompleted && (player.transform.position + Vector3.up*1.5f - gate.transform.position).sqrMagnitude < .8f)
            CrossPortal(gate.nextSceneName);
    }

    public bool CanReach(Transform point,float height)
    {
        var end=point.position + Vector3.up*height;
        return !Physics.Linecast(player.playerCamera.position,end,out var hit,Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(point);
    }

    void Supplies()
    {
        NearDepot=null;
        foreach (var depot in depots)
        {
            depot.Refresh();
            if ((depot.transform.position-player.transform.position).sqrMagnitude<4 &&
                CanReach(depot.transform,.85f)) NearDepot=depot;
        }
        if (NearDepot && GuardianInput.Interact.WasPressedThisFrame() && (!puzzle || puzzle.Nearby<0))
            NearDepot.Collect(this);
    }

    public void ProgressChanged()
    {
        if (Level == 4) return;
        sound.Play(GuardianAudio.Cue.Ready);
        if (!mission.IsMissionCompleted) return;
        gateField.SetActive(true);
        gateRim.sharedMaterial = solved;
        Notify("隔離解除   /   進入黑洞傳送門", 3);
    }

    public void Impact(Vector3 point, Vector3 normal, bool confirmed)
    {
        impacts.transform.SetPositionAndRotation(point + normal * .02f, Quaternion.LookRotation(normal));
        impacts.Emit(confirmed ? 13 : 5);
        if (confirmed)
        {
            HitUntil = Time.time + .12f;
            sound.Play(GuardianAudio.Cue.Hit);
        }
    }

    public void Notify(string text, float seconds = 1.8f)
    {
        Notice = text;
        NoticeUntil = Time.time + seconds;
    }

    public void CrossPortal(string next)
    {
        if (!Playing || InputHeld || !gate || Level >= 4) return;
        if (!mission.IsMissionCompleted) { Notify("隔離中   /   請先完成本區任務"); return; }
        if (next == Scenes[Level]) Load(next, false);
    }

    void Load(string scene, bool retry)
    {
        if (FadeTransition.Instance && FadeTransition.Instance.Busy) return;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError("Missing build scene " + scene);
            return;
        }
        replay = retry;
        Change(ScreenState.Loading);
        if (FadeTransition.Instance) FadeTransition.Instance.LoadNextScene(scene);
        else SceneManager.LoadSceneAsync(scene);
    }

    public void Defeat()
    {
        Deaths++;
        Change(ScreenState.Dead);
    }

    public void Victory()
    {
        mission.RegisterKill();
        Change(ScreenState.Victory);
        sound.Play(GuardianAudio.Cue.Triumph);
    }

    public void Back()
    {
        if (State == ScreenState.Pause) Change(ScreenState.Playing);
        else if (State == ScreenState.Controls || State == ScreenState.Settings) Change(previousMenu);
    }

    public void Select(int index, int direction = 1)
    {
        sound.Play(GuardianAudio.Cue.Hit);
        switch (State)
        {
            case ScreenState.Title:
            case ScreenState.Pause:
                if (index == 0)
                {
                    if (State == ScreenState.Title) { Deaths = 0; TotalSeconds = 0; }
                    Change(ScreenState.Playing);
                }
                else if (index <= 2)
                {
                    previousMenu = State;
                    Change(index == 1 ? ScreenState.Controls : ScreenState.Settings);
                }
                else if (State == ScreenState.Pause && index == 3) Load(Scenes[0], false);
                else Quit();
                break;
            case ScreenState.Controls: Back(); break;
            case ScreenState.Settings:
                if (index == 6) { Back(); break; }
                if (index == 0)
                {
                    Volume = Mathf.Clamp01(Volume + direction * .05f);
                    sound.ApplyLevels();
                }
                else if(index==1) Sensitivity = Mathf.Clamp(Sensitivity + direction * .1f, .3f, 2.5f);
                else sound.Adjust(index-2,direction);
                PlayerPrefs.SetFloat("DG.Volume", Volume);
                PlayerPrefs.SetFloat("DG.Look", Sensitivity);
                PlayerPrefs.Save();
                hud.RefreshSettings();
                break;
            case ScreenState.Dead:
                Load(index == 0 ? Scenes[Level-1] : Scenes[0], index == 0);
                break;
            case ScreenState.Victory:
                if (index == 0) Load(Scenes[0], false);
                else Quit();
                break;
        }
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
