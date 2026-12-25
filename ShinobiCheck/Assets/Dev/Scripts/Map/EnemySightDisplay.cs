using System.Collections.Generic;
using UnityEngine;
using static Constants;

/// <summary>
/// Draws the sight of every enemy the brothers' radar reaches, as far as the active brother's Vision
/// skill allows. Shown while you plan, hidden while the enemies move and during fights.
/// </summary>
public class EnemySightDisplay : MonoBehaviour
{
    [SerializeField] private EnemySightView _viewPrefab;
    [SerializeField] private float _fadeTime = 0.25f;

    private readonly List<EnemySightView> _views = new();
    private float _fade;

    private void Awake() => EventBus.Register(MAP_BOARD_SET, Redraw);
    private void OnDestroy()
    {
        EventBus.Unregister(MAP_BOARD_SET, Redraw);
        foreach (EnemySightView view in _views) if (view) Destroy(view.gameObject);
    }

    private static bool Planning =>
        ServiceLocator.Get<IGameStateService>().CurrentGameState == GameState.Play &&
        ServiceLocator.Get<ITurnService>().Phase == TurnPhase.Player;

    private void Redraw()
    {
        if (!Planning) return;                        // keep the old picture while it fades

        int used = 0;
        Player active = ServiceLocator.Get<IPartyService>().Active;
        SightLevel level = active ? active.Sight : SightLevel.None;
        if (level != SightLevel.None)
            foreach (BaseEnemy enemy in ServiceLocator.Get<ICharacterService>().Enemies)
            {
                if (enemy.IsDead || !enemy.CharacterTile || !enemy.CharacterTile.IsRevealed) continue;
                if (used == _views.Count) _views.Add(Instantiate(_viewPrefab));      // not under the map: it is turned round
                _views[used].gameObject.SetActive(true);
                _views[used++].Draw(enemy, active);
            }
        for (int i = used; i < _views.Count; i++) _views[i].gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        _fade = Mathf.MoveTowards(_fade, Planning ? 1f : 0f, Time.deltaTime / _fadeTime);
        foreach (EnemySightView view in _views) view.SetFade(_fade);
    }
}
