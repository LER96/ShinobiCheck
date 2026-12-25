using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>
/// An icon over every enemy who has noticed something. Pointing at a tile also shows what a move
/// there would do. An enemy in the dark gets one too: you should lose to a bad choice, not a hidden number.
/// </summary>
public class DetectionHUD : MonoBehaviour
{
    [SerializeField] private ShinobiThemeSO _theme;
    [SerializeField] private DetectionIcon _iconPrefab;
    [Tooltip("Above the enemy's feet, in world units.")]
    [SerializeField] private float _height = 2.5f;

    private readonly List<DetectionIcon> _icons = new();
    private List<DetectionForecast> _preview;
    private GridTile _hovered;

    private void Awake()     => EventBus.Register<GridTile>(MAP_MOVE_HOVERED, OnMoveHovered);
    private void OnDestroy() => EventBus.Unregister<GridTile>(MAP_MOVE_HOVERED, OnMoveHovered);

    private void OnMoveHovered(GridTile tile)
    {
        _hovered = tile;
        _preview = tile ? ServiceLocator.Get<IDetectionService>().Forecast(ServiceLocator.Get<IPartyService>().Active, tile) : null;
    }

    private void LateUpdate()
    {
        int used = 0;
        if (ServiceLocator.Get<IGameStateService>().CurrentGameState == GameState.Play)
            foreach (BaseEnemy enemy in ServiceLocator.Get<ICharacterService>().Enemies)
                if (ShowIcon(enemy, used)) used++;

        for (int i = used; i < _icons.Count; i++) _icons[i].gameObject.SetActive(false);
    }

    private bool ShowIcon(BaseEnemy enemy, int index)
    {
        DetectionForecast? preview = null;
        if (_preview != null)
            foreach (DetectionForecast step in _preview)
                if (step.enemy == enemy) preview = step;

        string label = Label(enemy, preview);
        if (enemy.Awareness.Highest == 0 && !preview.HasValue && label == null) return false;

        if (index == _icons.Count) _icons.Add(Instantiate(_iconPrefab, transform));
        DetectionIcon icon = _icons[index];
        bool inView = WorldAnchor.Place(icon.transform, enemy.transform.position + Vector3.up * _height);
        icon.gameObject.SetActive(inView);
        if (inView) icon.Show(enemy.Awareness, _theme, ServiceLocator.Get<IPartyService>().Active.Brother, preview, label);
        return true;
    }

    private string Label(BaseEnemy enemy, DetectionForecast? preview)
    {
        if (_hovered && _hovered.JumpTarget == enemy)    return "Assassinate";
        if (_hovered && _hovered.CharacterTile == enemy) return "Fight";
        if (preview is not { } step || step.after == step.before) return null;
        return enemy.Awareness.StateAt(step.after) switch
        {
            EnemyState.Patrol    => "Notices you",
            EnemyState.Suspicion => "Comes to look",
            _                    => "Catches you"
        };
    }
}
