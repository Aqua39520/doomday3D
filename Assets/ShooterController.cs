
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ShooterController : MonoBehaviour
{
    [Header("第一人稱移動設定")]
    public float walkSpeed = 22.5f;
    public float runSpeed = 54f;
    public Transform playerCamera;

    [Header("滑鼠視角設定")]
    public float mouseSensitivity = 2f;
    public float aimSensitivity = 1f;
    public float minPitch = -80f;
    public float maxPitch = 80f;

    [Header("瞄準設定")]
    public float normalFOV = 70f;
    public float aimFOV = 45f;
    public float aimZoomSpeed = 10f;

    [Header("射擊、特效與音效設定")]
    public Transform muzzlePoint;
    public GameObject bulletPrefab;
    public GameObject muzzleFlashPrefab;
    public AudioSource audioSource;
    public AudioClip shootSound;
    public float soundStartTime = 1.0f;
    public float soundEndTime = 1.5f;

    [Header("重力設定")]
    public float gravity = -9.81f;

    private Animator animator;
    private CharacterController controller;
    private Camera camComponent;

    private float verticalVelocity;
    private float pitch;

    private Coroutine soundCoroutine;

    [Header("V2 | 射擊平衡")]
    [Min(1)] public float damage = 25;
    [Min(.08f)] public float shotInterval = .25f;
    [Min(1)] public int capacity = 20;
    [Min(.25f)] public float reloadDuration = 1.8f;
    [Min(0)] public int startingReserve = 40;
    [Min(1)] public int maxReserve = 80;
    [Range(.1f,4)] public float recoil = .94f;
    [Range(.1f,5)] public float maxSpread = 2.1f;
    [Min(.05f)] public float spreadRecovery = 1.25f;
    [Range(.1f,1)] public float aimSpreadFactor = .34f;
    [Min(1)] public float shotNoise = 42;
    public int Ammo { get; private set; }
    public int Reserve { get; private set; }
    public float Dispersion { get; private set; }
    public bool Quiet { get; private set; }
    public float Spread => (.085f + Dispersion) * (Aiming ? aimSpreadFactor : 1);
    public int Supply(int amount)
    {
        int added=Mathf.Clamp(amount,0,Mathf.Max(0,maxReserve-Reserve));
        Reserve+=added;
        return added;
    }
    float climb, shake, shakePower;
    PlayerSoundEmitter emitter;
    public void Shake(float magnitude, float seconds)
    {
        shake=Mathf.Max(shake,seconds);
        shakePower=Mathf.Max(shakePower,magnitude);
    }
    public float ReloadRemaining => Mathf.Max(0, loadedAt - Time.time);
    public bool Aiming { get; private set; }
    public Camera View => camComponent;
    public Transform viewModel;
    Vector3 restPosition;
    float loadedAt, nextShot, kick, stride;
    GameObject flash;
    ParticleSystem[] sparks;


    void Start()
    {
        GuardianInput.Connect();
        animator = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();
        gameObject.tag = "Player";
        if (!playerCamera && Camera.main) playerCamera = Camera.main.transform;
        if (!playerCamera) { enabled = false; return; }
        camComponent = playerCamera.GetComponent<Camera>();
        pitch = Mathf.DeltaAngle(0, playerCamera.localEulerAngles.x);
        if (!audioSource) audioSource = GetComponent<AudioSource>();
        if (animator) animator.applyRootMotion = false;
        camComponent.fieldOfView = normalFOV;
        if (viewModel) restPosition = viewModel.localPosition;
        Ammo=capacity;
        Reserve=Mathf.Clamp(startingReserve,0,maxReserve);
        emitter=GetComponent<PlayerSoundEmitter>();
        if (muzzleFlashPrefab && muzzlePoint)
        {
            flash = Instantiate(muzzleFlashPrefab, muzzlePoint);
            flash.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            flash.transform.localScale = Vector3.one * .13f;
            sparks = flash.GetComponentsInChildren<ParticleSystem>();
            foreach (var p in sparks)
            {
                p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = p.main;
                main.playOnAwake = false;
                main.loop = false;
                main.stopAction = ParticleSystemStopAction.None;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
        }
        if (!GuardianRun.Active) Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        var run = GuardianRun.Active;
        if (run && (!run.Playing || run.InputHeld)) return;
        if (!run && GuardianInput.Pause.WasPressedThisFrame()) Cursor.lockState = CursorLockMode.None;
        if (Cursor.lockState != CursorLockMode.Locked && !run)
        {
            if (GuardianInput.Attack.WasPressedThisFrame()) Cursor.lockState = CursorLockMode.Locked;
            return;
        }

        if (loadedAt > 0 && Time.time >= loadedAt)
        {
            int transferred = Mathf.Min(capacity - Ammo, Reserve);
            Ammo += transferred;
            Reserve -= transferred;
            loadedAt = 0;
            if (run) run.sound.Play(GuardianAudio.Cue.Ready);
        }
        if (loadedAt == 0 && Ammo < capacity && Reserve > 0 &&
            (GuardianInput.Reload.WasPressedThisFrame() || Ammo == 0 && Time.time >= nextShot))
        {
            loadedAt = Time.time + reloadDuration;
            if (emitter) emitter.EmitSound(transform.position,6);
            if (run) run.sound.Play(GuardianAudio.Cue.Load);
        }
        Aiming = GuardianInput.Aim.IsPressed() && loadedAt == 0;
        var view = GuardianInput.ViewDelta() * (Aiming ? aimSensitivity : mouseSensitivity)
                     * (run ? run.Sensitivity : 1);
        transform.Rotate(0, view.x, 0);
        pitch = Mathf.Clamp(pitch - view.y, minPitch, maxPitch);
        climb=Mathf.MoveTowards(climb,0,Time.deltaTime*recoil*3.4f);
        float tremor=0;
        if (shake>0)
        {
            shake-=Time.deltaTime;
            tremor=shakePower*Mathf.Clamp01(shake*5);
            if (shake<=0) shakePower=0;
        }
        playerCamera.localRotation = Quaternion.Euler(pitch-climb + Mathf.Sin(Time.time*91)*tremor,
            Mathf.Cos(Time.time*71)*tremor*.45f,Mathf.Sin(Time.time*57)*tremor*.62f);
        var input = Vector2.ClampMagnitude(GuardianInput.Move.ReadValue<Vector2>(), 1);
        Quiet = GuardianInput.Quiet.IsPressed();
        bool running = !Quiet && !Aiming && GuardianInput.Sprint.IsPressed() && input.sqrMagnitude > .01f;
        Dispersion = Mathf.MoveTowards(Dispersion, running ? maxSpread*.8f : input.magnitude*.29f,
            Time.deltaTime * (running ? 5 : spreadRecovery));
        Vector3 velocity = (transform.right * input.x + transform.forward * input.y)
                           * (running ? runSpeed : walkSpeed) * (Quiet ? .42f : Aiming ? .67f : 1);
        if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2;
        verticalVelocity = Mathf.Max(-28, verticalVelocity + gravity * Time.deltaTime);
        velocity.y = verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
        if (animator && animator.runtimeAnimatorController)
        {
            animator.SetFloat("Speed", running ? 1 : input.magnitude * .5f, .1f, Time.deltaTime);
            animator.SetBool("IsAiming", Aiming);
        }
        camComponent.fieldOfView = Mathf.Lerp(camComponent.fieldOfView,
            Aiming ? aimFOV : normalFOV, aimZoomSpeed * Time.deltaTime);

        if (GuardianInput.Attack.IsPressed() && Time.time >= nextShot && Ammo > 0 && loadedAt == 0)
        {
            nextShot = Time.time + shotInterval;
            Ammo--;
            kick = .045f;
            if (animator && animator.runtimeAnimatorController) animator.SetTrigger("Shoot");
            FireWeapon();
            climb=Mathf.Min(climb+recoil*(Aiming?.57f:1),recoil*2.15f);
            Dispersion=Mathf.Min(maxSpread,Dispersion+maxSpread*.33f);
            if (emitter) emitter.EmitSound(transform.position,shotNoise);
            if (Ammo+Reserve==0 && run) run.Notify("彈藥耗盡   /   靠近青色補給站按 Y 或 E",3);
        }

        if (viewModel)
        {
            kick = Mathf.MoveTowards(kick, 0, Time.deltaTime * .4f);
            stride += Time.deltaTime * input.magnitude * (running ? 13 : 8);
            var bob = new Vector3(Mathf.Sin(stride), Mathf.Cos(2*stride), 0) * input.magnitude * .007f;
            var offset = new Vector3(0, -.19f * Mathf.Sin(ReloadRemaining / reloadDuration * Mathf.PI), -kick);
            var pose = Aiming ? new Vector3(.022f, -.161f, restPosition.z + .045f) : restPosition + bob;
            viewModel.localPosition = Vector3.Lerp(viewModel.localPosition, pose + offset, Time.deltaTime * 22);
        }
    }

    void FireWeapon()
    {
        if (audioSource && shootSound)
        {
            if (soundCoroutine != null) StopCoroutine(soundCoroutine);
            soundCoroutine = StartCoroutine(PlaySoundSegmentRoutine());
        }
        if (flash) foreach (var p in sparks) p.Play(false);
        Vector2 offset = Random.insideUnitCircle * Mathf.Tan(Spread*Mathf.Deg2Rad);
        var ray = new Ray(playerCamera.position,playerCamera.TransformDirection(new Vector3(offset.x,offset.y,1).normalized));
        // The camera starts inside the controller. Ignore the player's layer as well.
        if (Physics.Raycast(ray, out var hit, 110f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            bool confirmed = Bullet.ApplyHit(hit.collider, damage);
            if (GuardianRun.Active) GuardianRun.Active.Impact(hit.point, hit.normal, confirmed);
        }
    }

    IEnumerator PlaySoundSegmentRoutine()
    {
        float maxTime =
            Mathf.Max(0f, shootSound.length - 0.01f);

        float safeStart =
            Mathf.Clamp(soundStartTime, 0f, maxTime);

        float safeEnd = Mathf.Clamp(
            soundEndTime, safeStart, shootSound.length);

        float playDuration = safeEnd - safeStart;

        audioSource.clip = shootSound;
        audioSource.time = safeStart;
        audioSource.Play();

        yield return new WaitForSeconds(playDuration);

        audioSource.Stop();
        soundCoroutine = null;
    }
}
