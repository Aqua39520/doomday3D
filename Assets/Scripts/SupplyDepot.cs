using UnityEngine;

public sealed class SupplyDepot : MonoBehaviour
{
    public Renderer indicator;
    public Material ready, depleted;
    [Min(1)] public int amount=30;
    [Min(5)] public float recharge=24;
    float until;
    public int Remaining => Mathf.CeilToInt(Mathf.Max(0,until-Time.time));

    public void Refresh()
    {
        if (until>0 && Remaining==0)
        {
            until=0;
            indicator.sharedMaterial=ready;
        }
    }

    public bool Collect(GuardianRun run)
    {
        if (Remaining>0) return false;
        int added=run.player.Supply(amount);
        if (added<=0) {run.Notify("備彈已滿");return false;}
        until=Time.time+recharge;
        indicator.sharedMaterial=depleted;
        run.sound.Play(GuardianAudio.Cue.Load);
        run.Notify($"取得備彈  +{added}");
        run.noise.EmitSound(transform.position,12);
        return true;
    }
}
