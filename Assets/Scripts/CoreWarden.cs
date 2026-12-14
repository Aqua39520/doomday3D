using UnityEngine;

public sealed class CoreWarden : MonoBehaviour
{
    public const float MaxHP = 2100;
    public Transform halo, body, fist, tether;
    public Collider weakPoint;
    public Renderer iris;
    public Material hot, exposed, struck;
    public Transform[] circles, timers, debris;
    public ParticleSystem burst;
    public float HP { get; private set; } = MaxHP;
    public enum Phase { Rest, Mark, Strike, Exposed, Collapse }
    public Phase Mode { get; private set; }
    public bool Enraged => HP <= MaxHP * .5f;
    public bool Meteors { get; private set; }
    public float Remaining => Mathf.Max(0, duration - clock);
    public float Radius { get; private set; }
    public bool Danger { get; private set; }
    GuardianRun run;
    Vector3 home, shoulder;
    int cycle, count;
    float duration = 2.6f, clock, flashUntil;
    Vector3 Target => circles[0].position;

    void Start()
    {
        run = GuardianRun.Active;
        home = fist.position;
        shoulder = home + new Vector3(1.3f, 2.1f, 2);
        Clear();
    }

    public bool Hit(float damage, Collider target)
    {
        if (!run || !run.Playing || HP <= 0) return false;
        float factor = (target == weakPoint ? 1.5f : 1) * (Mode == Phase.Exposed ? 1.6f : 1);
        HP = Mathf.Max(0, HP - damage * factor);
        flashUntil = Time.time + .1f;
        if (HP == 0)
        {
            Clear();
            Enter(Phase.Collapse, 1.75f);
            burst.transform.position = weakPoint.transform.position;
            burst.Emit(120);
            run.sound.Play(GuardianAudio.Cue.Crash);
        }
        return true;
    }

    void Enter(Phase next, float seconds)
    {
        Mode = next;
        clock = 0;
        duration = seconds;
    }

    void Clear()
    {
        Danger = false;
        foreach (var mark in circles) mark.gameObject.SetActive(false);
        foreach (var rock in debris) rock.gameObject.SetActive(false);
    }

    void Mark()
    {
        Meteors = ++cycle % 2 == 0;
        Radius = Meteors ? 2.35f : Enraged ? 3.4f : 3;
        count = Meteors ? Enraged ? 5 : 3 : 1;
        Vector3 center = run.player.transform.position;
        center.y = .04f;
        for (int i=0; i<count; i++)
        {
            Vector3 offset = i == 0 ? Vector3.zero :
                Quaternion.Euler(0, cycle*23 + (i-1)*360f/(count-1), 0) * Vector3.forward * 5.7f;
            circles[i].position = center + offset;
            circles[i].localScale = new Vector3(Radius, 1, Radius);
            circles[i].gameObject.SetActive(true);
            if (Meteors)
            {
                debris[i].gameObject.SetActive(true);
                debris[i].position = circles[i].position + Vector3.up * 11;
            }
        }
        Danger = Overlaps();
        run.sound.Play(GuardianAudio.Cue.Warning);
        Enter(Phase.Mark, Enraged ? 1.42f : 1.92f);
    }

    bool Overlaps()
    {
        Vector3 p = run.player.transform.position;
        p.y = .04f;
        for (int i=0; i<count; i++)
            if ((circles[i].position-p).sqrMagnitude <= Radius*Radius) return true;
        return false;
    }

    void Strike()
    {
        Enter(Phase.Strike, .48f);
        run.sound.Play(GuardianAudio.Cue.Crash);
        for (int i=0;i<count;i++)
        {
            burst.transform.position = circles[i].position + Vector3.up*.16f;
            burst.Emit(42);
        }
        if (Overlaps()) run.health.TakeDamage(Meteors ? 28 : 35);
    }

    void Update()
    {
        if (!run.Playing) return;
        clock += Time.deltaTime;
        float u = Mathf.Clamp01(clock/duration);
        halo.Rotate(0, 0, (Enraged ? 48 : 19) * Time.deltaTime);
        iris.sharedMaterial = Time.time < flashUntil ? struck : Mode == Phase.Exposed ? exposed : hot;
        if (Mode == Phase.Collapse)
        {
            body.localPosition = Vector3.down * (u*u * 13);
            fist.position += Vector3.down * (9 * Time.deltaTime);
            tether.position += Vector3.down * (9 * Time.deltaTime);
            if (u >= 1) run.Victory();
            return;
        }
        body.localPosition = Vector3.up * (.17f * Mathf.Sin(Time.time * 1.6f));
        switch (Mode)
        {
            case Phase.Rest:
                if (u>=1) Mark();
                break;
            case Phase.Mark:
                Danger = Overlaps();
                float fall = Mathf.InverseLerp(.73f, 1, u);
                for (int i=0;i<count;i++)
                {
                    timers[i].localScale = Vector3.one * Mathf.Max(.04f, 1-u);
                    if (Meteors)
                    {
                        debris[i].position = circles[i].position + Vector3.up * (11 - 10.5f*fall*fall);
                        debris[i].Rotate(95*Time.deltaTime, 70*Time.deltaTime, 0);
                    }
                }
                if (!Meteors)
                    fist.position = Vector3.Lerp(home, Target + Vector3.up*(8 - 7.1f*fall*fall),
                        Mathf.SmoothStep(0,1,u*2));
                if (u>=1) Strike();
                break;
            case Phase.Strike:
                if (!Meteors) fist.position = Vector3.Lerp(Target + Vector3.up*.9f, home, u*u);
                else for (int i=0;i<count;i++) debris[i].position = circles[i].position + Vector3.up*(.5f-u*2);
                if (u>=1) { Clear(); Enter(Phase.Exposed, Enraged ? 1.35f : 2); }
                break;
            case Phase.Exposed:
                if (u>=1) Enter(Phase.Rest, Enraged ? .55f : 1.1f);
                break;
        }
        Vector3 axis = fist.position-shoulder;
        tether.position = shoulder + axis*.5f;
        tether.up = axis;
        tether.localScale = new Vector3(.55f,axis.magnitude*.5f,.55f);
    }
}
