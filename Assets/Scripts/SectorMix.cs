using UnityEngine;
using UnityEngine.Audio;

// One asset per official level, so a reload never pins the other three scores in memory.
[CreateAssetMenu(menuName="Guardian/Sector mix")]
public sealed class SectorMix : ScriptableObject
{
    public AudioMixer mixer;
    public AudioMixerGroup music,sfx,enemy,ambient;
    [Header("Defaults for a new profile")]
    [Range(0,1)] public float musicDefault=.78f, sfxDefault=.84f, enemyDefault=.9f, ambientDefault=.68f;
    [Header("Score and environmental loops")]
    public AudioClip theme, ambience, pursuit, drums, choir, victory;
    [Range(0,1)] public float themeGain=.4f, ambientGain=.24f, pursuitGain=.46f, drumGain=.29f, choirGain=.29f, victoryGain=.51f;
    [Min(.02f)] public float fadeIn=1.4f, pursuitIn=.36f, pursuitOut=2.7f, stageFade=1.25f;
    [Range(0,1)] public float listeningLevel=.21f, searchLevel=.49f, stunLevel=.14f, warningMusic=.43f;
    [Header("Combat and movement")]
    public AudioClip bootstep,gasp,skid;
    [Range(0,1)] public float feedbackGain=.56f, stepGain=.26f, infectedGain=.48f;
    [Header("Siren // 3D")]
    public AudioClip broadcast,scanner,klaxon,contact,stride,windup,shockBurst,shortCircuit,boot;
    [Range(0,1)] public float idleGain=.33f, listenGain=.46f, chaseGain=.32f, contactGain=.87f, strideGain=.63f, abilityGain=.84f;
    [Min(.1f)] public float minDistance=4, maxDistance=48, strideLength=3.5f;
    [Header("Abyss // boss")]
    public AudioClip roar,breath,seethe,fall,breach,gather,palm,rupture,incoming,impact,ray,pulse;
    [Range(0,1)] public float breathGain=.23f, roarGain=.71f, chargeGain=.61f, strikeGain=.82f;

    public float Default(int channel) => channel switch {
        0=>musicDefault,1=>sfxDefault,2=>enemyDefault,_=>ambientDefault };
}
