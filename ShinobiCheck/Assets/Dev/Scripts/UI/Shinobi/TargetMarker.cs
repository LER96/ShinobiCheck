using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>Marks the enemy you are about to hit: he glows, and his name follows him on screen.</summary>
public class TargetMarker : MonoBehaviour
{
    [SerializeField] private ShinobiThemeSO _theme;
    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _name;
    [Tooltip("Height of the enemy's middle above his feet, in world units.")]
    [SerializeField] private float _height = 1f;

    [Header("Glow")]
    [SerializeField] private float _fadeTime = 0.2f;
    [Tooltip("How much the glow dims as it breathes. 0 = steady.")]
    [Range(0f, 1f)] [SerializeField] private float _breath = 0.3f;
    [SerializeField] private float _breathTime = 1.6f;

    private Transform _target;
    private float     _strength;
    private Tween     _fade;

    private void Awake() => Clear();

    private void OnDestroy()
    {
        _fade?.Kill();
        FightFocus.Aiming = false;
        Extinguish();
    }

    public void Follow(Character target)
    {
        if (_target != target.transform)
        {
            _target = target.transform;
            FightFocus.Glowing.Clear();
            foreach (Renderer part in target.GetComponentsInChildren<Renderer>())
                if (part is MeshRenderer or SkinnedMeshRenderer) FightFocus.Glowing.Add(part);

            _strength = 0f;
            FadeTo(1f);
        }
        FightFocus.Aiming = true;
        _name.text = target.DisplayName;
        Place();
    }

    public void Clear()
    {
        _target = null;
        FightFocus.Aiming = false;
        _root.SetActive(false);
        FadeTo(0f).OnComplete(Extinguish);
    }

    private static void Extinguish()
    {
        FightFocus.Glowing.Clear();
        FightFocus.Glow = Color.black;
    }

    private Tween FadeTo(float strength)
    {
        _fade?.Kill();
        return _fade = DOTween.To(() => _strength, x => _strength = x, strength, _fadeTime);
    }

    private void LateUpdate()
    {
        float wave = 0.5f + 0.5f * Mathf.Cos(Time.time * 2f * Mathf.PI / _breathTime);
        FightFocus.Glow = _theme.glow * (_strength * (1f - _breath * wave));
        if (_target) Place();
    }

    // The name is hidden while he is behind the camera, which happens as it swings round.
    private void Place() => _root.SetActive(WorldAnchor.Place(_root.transform, _target.position + Vector3.up * _height));
}
