using UnityEngine;

/// <summary>The numbers behind detection. Every enemy uses the same ones.</summary>
[CreateAssetMenu(fileName = "Detection Rules", menuName = "ScriptableObject/Enemy/Detection Rules")]
public class DetectionRulesSO : ScriptableObject
{
    /// <summary>A full meter: he knows exactly who and where you are.</summary>
    public const int Caught = 100;

    [Tooltip("Added for one step seen from 1 tile away, 2 tiles, and so on. Anything further uses the last number.")]
    [SerializeField] private int[] _gainByDistance = { 100, 50, 35, 20 };
    [Tooltip("Share of that for a brother who did not move this round.")]
    [Range(0f, 1f)] [SerializeField] private float _standingStill = 0.5f;
    [Tooltip("Lost for each round an enemy does not see him. A suspicious enemy searches until nothing is left.")]
    [SerializeField] private int _lossPerRound = 20;
    [Tooltip("From here on he comes to look.")]
    [Range(1, 99)] [SerializeField] private int _suspiciousAt = 40;

    [Header("Fights")]
    [Tooltip("How many tiles away a fight is heard in its first round.")]
    [SerializeField] private int _fightNoise = 4;
    [Tooltip("Tiles added for every round it goes on.")]
    [SerializeField] private int _fightNoiseGrowth = 3;
    [Tooltip("Tiles an enemy runs towards a fight each round.")]
    [Min(1)] [SerializeField] private int _runToFight = 2;

    [Header("Assassination")]
    [Tooltip("Added for an enemy who sees one happen.")]
    [SerializeField] private int _witnessGain = 50;
    [Tooltip("Damage to an enemy who is too strong to die at once.")]
    [SerializeField] private float _damageToStrong = 2f;

    public int   LossPerRound   => _lossPerRound;
    public int   SuspiciousAt   => _suspiciousAt;
    public int   WitnessGain    => _witnessGain;
    public float DamageToStrong => _damageToStrong;

    public int   RunToFight     => _runToFight;

    /// <summary>How far away a fight can be heard. The first round is 1.</summary>
    public int FightNoise(int round) => _fightNoise + _fightNoiseGrowth * (round - 1);

    public int Gain(int distance, bool moved)
    {
        int gain = _gainByDistance[Mathf.Clamp(distance, 1, _gainByDistance.Length) - 1];
        return moved ? gain : Mathf.CeilToInt(gain * _standingStill);
    }
}
