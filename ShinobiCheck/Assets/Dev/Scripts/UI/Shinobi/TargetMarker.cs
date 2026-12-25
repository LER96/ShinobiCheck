using TMPro;
using UnityEngine;

/// <summary>The brush circle around the enemy you are about to hit. Follows him on screen.</summary>
public class TargetMarker : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _name;
    [Tooltip("Height of the enemy's middle above his feet, in world units.")]
    [SerializeField] private float _height = 1f;

    private Transform _target;

    private void Awake() => Clear();

    public void Follow(Character target)
    {
        _target    = target.transform;
        _name.text = target.DisplayName;
        Place();
    }

    public void Clear()
    {
        _target = null;
        _root.SetActive(false);
    }

    private void LateUpdate() { if (_target) Place(); }

    // Hidden while he is behind the camera, which happens as it swings round.
    private void Place() => _root.SetActive(WorldAnchor.Place(_root.transform, _target.position + Vector3.up * _height));
}
