using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// What one enemy has noticed, over his head: an eye while he patrols, "?" when he comes to look
/// and "!" when he has caught somebody. The ring is the higher meter; the bars are one per brother.
/// </summary>
public class DetectionIcon : MonoBehaviour
{
    [System.Serializable]
    private struct BrotherBar
    {
        public GameObject root;
        public TMP_Text glyph;
        public Image fill, ghost;
    }

    [SerializeField] private Image _ring;
    [Tooltip("Shows behind the ring how full it would get.")]
    [SerializeField] private Image _ghost;
    [SerializeField] private Image _eye;
    [SerializeField] private TMP_Text _mark;
    [SerializeField] private TMP_Text _label;
    [Tooltip("Hikaru, then Kage.")]
    [SerializeField] private BrotherBar[] _bars;

    [Header("Look")]
    [SerializeField] private Color _patrol    = new(0.95f, 0.93f, 0.89f);
    [SerializeField] private Color _suspicion = new(1f, 0.78f, 0.2f);
    [SerializeField] private Color _caught    = new(1f, 0.27f, 0.2f);
    [Tooltip("Meter points per second.")]
    [SerializeField] private float _fillSpeed = 150f;

    private readonly float[] _shown = new float[2];       // follows the real meters smoothly

    /// <param name="preview">What the hovered move would do to him, or null.</param>
    public void Show(EnemyAwareness awareness, ShinobiThemeSO theme, BrotherId active, DetectionForecast? preview, string label)
    {
        float highest = 0f, highestAfter = 0f;
        for (int i = 0; i < _bars.Length; i++)
        {
            var brother = (BrotherId)i;
            int now     = awareness.Of(brother);
            int after   = preview.HasValue && brother == active ? preview.Value.after : now;
            _shown[i]   = Mathf.MoveTowards(_shown[i], now, _fillSpeed * Time.deltaTime);

            Color colour = ColourAt(awareness, after);
            _bars[i].root.SetActive(now > 0 || after > 0);
            _bars[i].glyph.text       = theme.For(brother).glyph;
            _bars[i].fill.fillAmount  = Fraction(_shown[i]);
            _bars[i].fill.color       = colour;
            _bars[i].ghost.fillAmount = Fraction(after);
            _bars[i].ghost.color      = Faded(colour);

            highest      = Mathf.Max(highest, _shown[i]);
            highestAfter = Mathf.Max(highestAfter, after);
        }

        Color main = ColourAt(awareness, highestAfter);
        EnemyState state = awareness.StateAt(Mathf.RoundToInt(highestAfter));
        _ring.fillAmount  = Fraction(highest);
        _ghost.fillAmount = Fraction(highestAfter);
        _ring.color = _eye.color = _mark.color = main;
        _ghost.color = Faded(main);

        _eye.enabled = state == EnemyState.Patrol;
        _mark.text   = state == EnemyState.Patrol ? string.Empty : state == EnemyState.Suspicion ? "?" : "!";

        _label.text  = label;
        _label.color = main;
    }

    private void OnDisable() => System.Array.Clear(_shown, 0, _shown.Length);

    private static float Fraction(float meter) => meter / DetectionRulesSO.Caught;

    private Color ColourAt(EnemyAwareness awareness, float meter) => awareness.StateAt(Mathf.RoundToInt(meter)) switch
    {
        EnemyState.Patrol    => _patrol,
        EnemyState.Suspicion => _suspicion,
        _                    => _caught
    };

    // Breathes, so what would happen never looks like what already has.
    private static Color Faded(Color colour)
    {
        colour.a = 0.45f + 0.2f * Mathf.Sin(Time.time * 6f);
        return colour;
    }
}
