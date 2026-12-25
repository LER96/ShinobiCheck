using UnityEngine;
using static Constants;

/// <summary>
/// The look of the fight and map screens. Each brother has his own: Kage is black ink,
/// Hikaru is white paper, and every panel he owns takes its colours from here.
/// </summary>
[CreateAssetMenu(fileName = "Shinobi Theme", menuName = "ScriptableObject/UI/Shinobi Theme")]
public class ShinobiThemeSO : ScriptableObject
{
    [System.Serializable]
    public class BrotherLook
    {
        public string displayName;
        [Tooltip("The character painted in his circle until he has a portrait.")]
        public string glyph;
        public Color panel = Color.black;
        public Color text  = Color.white;
        public Color muted = Color.gray;
        public Color rule  = Color.gray;
    }

    [SerializeField] private BrotherLook _light;
    [SerializeField] private BrotherLook _shadow;

    [Header("Shared")]
    public Color seal = new(0.784f, 0.157f, 0.118f);
    public Sprite pawn;
    [Tooltip("The light around the enemy you are aiming at.")]
    [ColorUsage(false, true)] public Color glow = new(2.4f, 0.62f, 0.14f);

    public BrotherLook For(BrotherId brother) => brother == BrotherId.Light ? _light : _shadow;
    public BrotherLook For(Player player)     => For(player ? player.Brother : BrotherId.Shadow);
}
