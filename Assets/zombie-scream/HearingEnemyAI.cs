using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class HearingEnemyAI : MonoBehaviour
{
    public static event Action<string> OnMonsterMessage;

    [Header("發送訊息與開始聽力設定")]
    [TextArea]
    public string preListenMessage = "警告：喇叭頭怪物已進入區域，移動或開槍會暴露你的位置！";
    public string startListenMessage = "怪物已開始透過聽力偵測聲音！";
    [TextArea]
    public string cycleListenWarningMessage = "警示：喇叭頭停下來側耳聆聽了！";
    public float listenDelay = 1.5f;
    public Text optionalMessageText;
    public float messageDisplayTime = 3.0f;

    [Header("定時聆聽動作與聽力設定")]
    public bool unlimitedHearingRange = false;     // 聆聽時段內是否無限聽力範圍
    public float wanderDuration = 10.0f;         // 遊蕩幾秒後，停下來做聆聽動作
    public float listenActionDuration = 3.0f;    // 每次停下來做聆聽動作的秒數（只有這段時間會聽聲音）
    public float investigateDuration = 2.0f;       // 抵達聲源點後停留幾秒再繼續遊蕩
    public float directSenseRange = 2.5f;         // 靠近玩家此範圍內，直接感知並加速衝過去攻擊
    public string listenTriggerName = "";          // 可選：若 Animator 有專屬聆聽 Trigger 可填名稱，留空則以 Speed = 0 停下聆聽

    [Header("持續遊蕩設定")]
    public bool enableWander = true;
    public float wanderRadius = 10f;
    public float wanderInterval = 3.5f;

    [Header("移動與加速設定")]
    public float normalMoveSpeed = 10.0f;
    public float heardMoveSpeed = 30.0f;
    public float alertTurnSpeed = 8f;
    public float arriveThreshold = 1.2f;

    [Header("衝擊波攻擊設定（扁圓球擴散）")]
    public Transform playerTransform;
    public Transform shockwaveOrigin;
    public GameObject shockwavePrefab;
    public float attackRange = 12f;
    public float shockwaveMaxRadius = 35f;
    public float shockwaveExpandSpeed = 75f;
    public float shockwaveDuration = 0.6f;
    [Range(0.05f, 1f)]
    public float shockwaveHeightRatio = 0.30f;
    public float shockwaveSpawnHeight = 1.5f;
    public float shockwaveSpawnDelay = 0.6f;
    public bool useAnimationEvent = false;
    public float attackCooldown = 2.0f;
    public int attackDamage = 20;
    public string attackTriggerName = "Attack";
    public AudioClip attackClip;

    [Header("測試快捷鍵")]
    public bool enableTestKeyT = true;

    [Header("可選音效與動畫")]
    public AudioSource alertAudioSource;
    public AudioClip alertScreamClip;
    public float screamCooldown = 4f;

    [Header("V2 | 韌性及聲音追蹤")]
    [Min(1)] public float maxResolve=500;
    [Min(.1f)] public float stunDuration=5, immunity=4, memory=4;
    [Min(1)] public float listenBoost=2;
    public ParticleSystem disruption;
    public Transform halo;
    public Light overload;
    public float Resolve { get; private set; }
    public float Stunned => Mathf.Max(0,resumeAt-Time.time);
    public float Protected => Mathf.Max(0,shieldUntil-Time.time);
    public bool Listening => Stunned<=0 && !chasing && Time.time<listenUntil;
    public bool Tracking => chasing && Stunned<=0;
    public Vector3 LastSignal { get; private set; }
    NavMeshAgent agent;
    Animator animator;
    GuardianRun run;
    float resumeAt,shieldUntil,listenUntil,listenNext,rememberUntil,nextPath,windup,nextAttack,flash,nextHowl;
    bool chasing;
    float searchUntil;
    public bool Searching => chasing && searchUntil > 0 && Stunned <= 0;
    Transform spine;
    Quaternion slump = Quaternion.identity;
    GameObject wave;
    float waveTime,resetFx;

    void Awake()
    {
        agent=GetComponent<NavMeshAgent>();
        animator=GetComponent<Animator>();
        Resolve=maxResolve;
        if (animator && animator.isHuman) spine=animator.GetBoneTransform(HumanBodyBones.Chest);
        if (!spine && animator && animator.isHuman) spine=animator.GetBoneTransform(HumanBodyBones.Spine);
    }

    void OnEnable() => PlayerSoundEmitter.OnSoundEmitted+=Hear;
    void OnDisable() => PlayerSoundEmitter.OnSoundEmitted-=Hear;

    void Start()
    {
        run=GuardianRun.Active;
        if (!playerTransform && run) playerTransform=run.player.transform;
        if (!alertAudioSource) alertAudioSource=gameObject.AddComponent<AudioSource>();
        alertAudioSource.spatialBlend=.83f;
        alertAudioSource.minDistance=5;
        alertAudioSource.maxDistance=45;
        alertAudioSource.rolloffMode=AudioRolloffMode.Linear;
        listenNext=Time.time+listenDelay;
        if (halo) halo.gameObject.SetActive(false);
        if (shockwavePrefab)
        {
            wave=Instantiate(shockwavePrefab);
            wave.SetActive(false);
        }
    }

    void OnDestroy() { if (wave) Destroy(wave); }
    void Cue(GuardianAudio.Cue cue)
    {
        if (run && alertAudioSource) run.sound.Spatial(cue,alertAudioSource);
    }

    void Track(Vector3 point)
    {
        // Both proximity and an audible signal enter a chase here.
        if (!chasing && Time.time>=nextHowl)
        {
            nextHowl=Time.time+screamCooldown;
            Cue(GuardianAudio.Cue.Hunt);
        }
        LastSignal=point;
        searchUntil=0;
        if (!chasing) nextPath=0;
        chasing=true;
        rememberUntil=Time.time+memory;
        listenUntil=0;
    }

    void Hear(Vector3 point,float radius)
    {
        if (!run || !run.Playing || Stunned>0 || radius<=0) return;
        float distance=Vector3.Distance(point,transform.position);
        if (!Listening && !chasing) return;
        if (!(Listening && unlimitedHearingRange) && distance > radius*(Listening ? listenBoost : 1)) return;
        Track(point);
    }

    public bool ApplyStrain(float amount)
    {
        if (!run || !run.Playing || amount<=0 || Stunned>0 || Protected>0) return false;
        Resolve=Mathf.Max(0,Resolve-amount);
        flash=.13f;
        if (Resolve>0) return true;
        resumeAt=Time.time+stunDuration;
        shieldUntil=resumeAt+immunity;
        chasing=false;
        searchUntil=0;
        listenUntil=0;
        windup=0;
        if (wave) wave.SetActive(false);
        Stop();
        if (animator)
        {
            animator.ResetTrigger(attackTriggerName);
            animator.CrossFadeInFixedTime("Base Layer.Angry",.08f,0,.08f);
            animator.speed=.25f;
        }
        if (spine) slump=spine.localRotation;
        if (halo) halo.gameObject.SetActive(true);
        if (disruption) disruption.Play();
        Cue(GuardianAudio.Cue.Stun);
        return true;
    }

    void Stop()
    {
        if (agent && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped=true;
            agent.velocity=Vector3.zero;
        }
        if (animator) animator.SetFloat("Speed",0);
    }

    void Move(Vector3 point,float speed)
    {
        if (!agent || !agent.isOnNavMesh) return;
        agent.isStopped=false;
        agent.speed=speed;
        if (Time.time>=nextPath)
        {
            nextPath=Time.time+.21f;
            if (NavMesh.SamplePosition(point,out var dest,2f,NavMesh.AllAreas))
                agent.SetDestination(dest.position);
        }
        if (animator) animator.SetFloat("Speed",agent.velocity.magnitude*(chasing?3.1f:1),.09f,Time.deltaTime);
    }

    bool Clear() => !Physics.Linecast(transform.position+Vector3.up*1.25f,
        playerTransform.position+Vector3.up*1.15f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);

    void Update()
    {
        if (!run || !run.Playing || run.InputHeld || !playerTransform) return;
        flash=Mathf.Max(0,flash-Time.deltaTime);
        if (overload) overload.intensity=flash*110+(Stunned>0?5+3*Mathf.Sin(27*Time.time):Protected>0?2:0);
        if (Stunned>0)
        {
            if (halo) halo.Rotate(0,155*Time.deltaTime,0);
            if (animator && Stunned<stunDuration-.35f) animator.speed=0;
            return;
        }
        if (resumeAt>0)
        {
            resumeAt=0;
            resetFx=Time.time+.55f;
            flash=.23f;
            if (disruption) { disruption.Stop(); disruption.Emit(38); }
            if (animator) { animator.speed=1; animator.CrossFadeInFixedTime("Base Layer.run",.29f); }
            Resolve=maxResolve;
            nextAttack=Time.time+.65f;
            Cue(GuardianAudio.Cue.Reboot);
            // Resume wandering; new sound or proximity can trigger a new chase.
            EndChase();
        }
        if (halo && halo.gameObject.activeSelf && resetFx>0)
        {
            float t=Mathf.Clamp01((resetFx-Time.time)/.55f);
            halo.localScale=Vector3.one*(1+1.1f*(1-t));
            if (t<=0)
            {
                resetFx=0;
                halo.localScale=Vector3.one;
                halo.gameObject.SetActive(false);
            }
        }
        if (wave && wave.activeSelf)
        {
            float f=(Time.time-waveTime)/shockwaveDuration;
            float d=shockwaveMaxRadius*2*f;
            wave.transform.localScale=new Vector3(d,d*shockwaveHeightRatio,d);
            if (f>=1) wave.SetActive(false);
        }
        float dist=Vector3.Distance(transform.position,playerTransform.position);
        bool near=dist<=directSenseRange && Clear();
        if (near) Track(playerTransform.position);
        if (windup>0)
        {
            if (Time.time>=windup)
            {
                windup=0;
                if (wave)
                {
                    waveTime=Time.time;
                    wave.transform.position=transform.position+Vector3.up*shockwaveSpawnHeight;
                    wave.transform.localScale=Vector3.one*.1f;
                    wave.SetActive(true);
                }
                if (dist<=shockwaveMaxRadius && Clear()) run.health.TakeDamage(attackDamage);
                Cue(GuardianAudio.Cue.Crash);
            }
            return;
        }
        if (near && dist<=attackRange && Time.time>=nextAttack)
        {
            Stop();
            var dir=Vector3.ProjectOnPlane(playerTransform.position-transform.position,Vector3.up);
            if (dir.sqrMagnitude>.001f) transform.rotation=Quaternion.LookRotation(dir);
            if (animator) animator.SetTrigger(attackTriggerName);
            nextAttack=Time.time+attackCooldown;
            windup=Time.time+shockwaveSpawnDelay;
            Cue(GuardianAudio.Cue.Windup);
            return;
        }
        if (chasing)
        {
            // A fresh sound or close-range contact resets the search timer.
            bool arrived = Vector3.ProjectOnPlane(transform.position - LastSignal, Vector3.up).magnitude <= arriveThreshold;

            if (!near && ((arrived && Time.time >= rememberUntil - memory + 0.35f) || Time.time >= rememberUntil))
            {
                if (searchUntil <= 0)
                {
                    Stop();
                    searchUntil = Time.time + investigateDuration;
                    OnMonsterMessage?.Invoke("警笛頭正在搜索最後的聲音位置……");
                }
                if (Time.time >= searchUntil) EndChase();
                else return;
            }
            if (chasing) { Move(LastSignal,heardMoveSpeed); return; }
        }
        if (Time.time>=listenNext)
        {
            Stop();
            listenUntil=Time.time+listenActionDuration;
            listenNext=listenUntil+wanderDuration;
            Cue(GuardianAudio.Cue.Listen);
            OnMonsterMessage?.Invoke(cycleListenWarningMessage);
            return;
        }
        if (Listening || !enableWander || !agent || !agent.isOnNavMesh) return;
        if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance<1.1f) && Time.time>=nextPath)
        {
            var v=UnityEngine.Random.insideUnitCircle*wanderRadius;
            Move(transform.position+new Vector3(v.x,0,v.y),normalMoveSpeed);
        }
        else if (animator) animator.SetFloat("Speed",agent.velocity.magnitude);
    }

    void EndChase()
    {
        chasing=false;
        searchUntil=0;
        rememberUntil=0;
        listenUntil=0;
        listenNext=Time.time+Mathf.Max(0.1f,wanderDuration);
        nextPath=0;
        Stop();
        OnMonsterMessage?.Invoke("警笛頭已失去聲音來源。");
    }

    void LateUpdate()
    {
        if (!spine || !run || !run.Playing || Stunned<=0) return;
        if (animator.speed>0) slump=spine.localRotation;
        spine.localRotation=slump*Quaternion.Euler(18f+2*Mathf.Sin(Time.time*6),0,8);
    }

    public void SpawnShockwaveFromAnimationEvent()
    {
        if (windup>0 && Stunned<=0 && overload) flash=.13f;
    }
}
