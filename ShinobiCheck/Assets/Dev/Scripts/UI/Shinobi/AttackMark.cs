using TMPro;
using UnityEngine;
using static Constants;

/// <summary>
/// Shows who is attacking during the enemies' turn: a red mark over him and a ring at his feet. While
/// you can block, a second ring closes on the mark. A small diamond shows who comes after him.
/// </summary>
public class AttackMark : MonoBehaviour
{
    [SerializeField] private GameObject _mark;
    [SerializeField] private RectTransform _timeRing;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private GameObject _next;
    [Tooltip("Size of the ring when the time to block starts. It ends at 1, the size of the mark.")]
    [SerializeField] private float _openRing = 2.2f;
    [Tooltip("Above his feet, in world units.")]
    [SerializeField] private float _height = 2.7f;

    [Header("Ring at his feet")]
    [SerializeField] private Material _floorMaterial;
    [SerializeField] private Color _floorColour = new(1f, 0.82f, 0.72f, 0.9f);

    private Character  _attacker, _following;
    private GameObject _floorRing;
    private Mesh       _floorShape;

    private void Awake()
    {
        EventBus.Register<Character>(COMBAT_ACTIVE_COMBATANT, OnActiveChanged);
        EventBus.Register(COMBAT_ENDED, Hide);
        MakeFloorRing();
        Hide();
    }

    private void OnDestroy()
    {
        EventBus.Unregister<Character>(COMBAT_ACTIVE_COMBATANT, OnActiveChanged);
        EventBus.Unregister(COMBAT_ENDED, Hide);
        Destroy(_floorRing);
        Destroy(_floorShape);
    }

    private void OnActiveChanged(Character character)
    {
        if (character is not BaseEnemy enemy) { Hide(); return; }

        _attacker   = enemy;
        _following  = After(enemy);
        _label.text = $"{enemy.DisplayName} attacks";
        _timeRing.gameObject.SetActive(false);
        _floorRing.SetActive(true);
        Place();
    }

    /// <summary>How much of the time to block is left. 1 = all of it, 0 or less = no longer possible.</summary>
    public void SetTime(float left)
    {
        _timeRing.gameObject.SetActive(left > 0f);
        _timeRing.localScale = Vector3.one * Mathf.Lerp(1f, _openRing, left);
    }

    private void Hide()
    {
        _attacker = _following = null;
        _mark.SetActive(false);
        _next.SetActive(false);
        _floorRing.SetActive(false);
    }

    private static Character After(BaseEnemy enemy)
    {
        var fighters = ServiceLocator.Get<ICombatService>().CombatEnemies;
        int index = fighters.IndexOf(enemy);
        return index >= 0 && index + 1 < fighters.Count ? fighters[index + 1] : null;
    }

    private void LateUpdate()
    {
        if (_attacker) Place();
    }

    private void Place()
    {
        if (_attacker.IsDead) { Hide(); return; }
        _mark.SetActive(Follow(_mark, _attacker));
        _next.SetActive(_following && !_following.IsDead && Follow(_next, _following));

        _floorRing.transform.position = _attacker.transform.position + Vector3.up * 0.15f;
        _floorRing.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * 5f));
    }

    private bool Follow(GameObject element, Character character) =>
        WorldAnchor.Place(element.transform, character.transform.position + Vector3.up * _height);

    private void MakeFloorRing()
    {
        _floorRing = new GameObject("Attacker Ring");
        var floor = new FloorMesh(1f);
        floor.Ring(Vector2.zero, 0.95f, 0.1f, 0, _floorColour);
        floor.ApplyTo(_floorShape = new Mesh { name = "Attacker Ring" });
        _floorRing.AddComponent<MeshFilter>().sharedMesh = _floorShape;
        var drawn = _floorRing.AddComponent<MeshRenderer>();
        drawn.sharedMaterial = _floorMaterial;
        drawn.sortingOrder   = 1;
    }
}
