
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

    public const int Capacity = 12;
    public int Ammo { get; private set; } = Capacity;
    public float ReloadRemaining => Mathf.Max(0, loadedAt - Time.time);
    public bool Aiming { get; private set; }
    public Camera View => camComponent;
    public Transform viewModel;
    Vector3 restPosition;
    float loadedAt, nextShot, kick, stride;
    GameObject flash;
    ParticleSystem[] sparks;
    float damage = 25f;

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
        if (bulletPrefab && bulletPrefab.TryGetComponent<Bullet>(out var bullet)) damage = bullet.damage;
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
        if (run && !run.Playing) return;
        if (!run && GuardianInput.Pause.WasPressedThisFrame()) Cursor.lockState = CursorLockMode.None;
        if (Cursor.lockState != CursorLockMode.Locked && !run)
        {
            if (GuardianInput.Attack.WasPressedThisFrame()) Cursor.lockState = CursorLockMode.Locked;
            return;
        }

        if (loadedAt > 0 && Time.time >= loadedAt)
        {
            Ammo = Capacity;
            loadedAt = 0;
            if (run) run.sound.Play(GuardianAudio.Cue.Ready);
        }
        if (loadedAt == 0 && Ammo < Capacity &&
            (GuardianInput.Reload.WasPressedThisFrame() || Ammo == 0 && Time.time >= nextShot))
        {
            loadedAt = Time.time + 1.35f;
            if (run) run.sound.Play(GuardianAudio.Cue.Load);
        }
        Aiming = GuardianInput.Aim.IsPressed() && loadedAt == 0;
        var view = GuardianInput.ViewDelta() * (Aiming ? aimSensitivity : mouseSensitivity)
                     * (run ? run.Sensitivity : 1);
        transform.Rotate(0, view.x, 0);
        pitch = Mathf.Clamp(pitch - view.y, minPitch, maxPitch);
        playerCamera.localRotation = Quaternion.Euler(pitch, 0, 0);
        var input = Vector2.ClampMagnitude(GuardianInput.Move.ReadValue<Vector2>(), 1);
        bool running = !Aiming && GuardianInput.Sprint.IsPressed() && input.sqrMagnitude > .01f;
        Vector3 velocity = (transform.right * input.x + transform.forward * input.y)
                           * (running ? runSpeed : walkSpeed) * (Aiming ? .67f : 1);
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
            nextShot = Time.time + .205f;
            Ammo--;
            kick = .045f;
            if (animator && animator.runtimeAnimatorController) animator.SetTrigger("Shoot");
            FireWeapon();
        }

        if (viewModel)
        {
            kick = Mathf.MoveTowards(kick, 0, Time.deltaTime * .4f);
            stride += Time.deltaTime * input.magnitude * (running ? 13 : 8);
            var bob = new Vector3(Mathf.Sin(stride), Mathf.Cos(2*stride), 0) * input.magnitude * .007f;
            var offset = new Vector3(0, -.19f * Mathf.Sin(ReloadRemaining / 1.35f * Mathf.PI), -kick);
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
        var ray = camComponent.ViewportPointToRay(new Vector3(.5f,.5f,0));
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
