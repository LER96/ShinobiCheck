using DG.Tweening;
using UnityEngine;
using static Constants;

/// <summary>
/// Keeps the brother and the enemy the camera is framing sharp during a fight, and blurs what is
/// in front of and behind them. While you choose a target the focus tightens: everything past the
/// brother goes soft except the enemy who glows. The blur itself is set up in FightFocusFeature.
/// </summary>
public class FightBlur : MonoBehaviour
{
    [Range(0f, 1f)] [SerializeField] private float _strength = 1f;
    [SerializeField] private float _fadeTime = 0.6f;
    [Tooltip("Seconds for the focus to tighten while you choose a target.")]
    [SerializeField] private float _tightenTime = 0.25f;
    [Tooltip("Seconds for it to open again. Short, so the enemy is sharp when the blow lands.")]
    [SerializeField] private float _openTime = 0.06f;
    [Tooltip("Sharp units in front of the brother and behind the enemy.")]
    [SerializeField] private float _margin = 1.5f;

    private Transform _enemy;
    private float     _farSpeed;
    private Tween     _fade;

    private void Awake()
    {
        EventBus.Register<Transform>(COMBAT_FRAME_TARGET, OnFrameTarget);
        EventBus.Register<GameState>(GAME_STATE_CHANGED, OnGameStateChanged);
    }

    private void OnDestroy()
    {
        EventBus.Unregister<Transform>(COMBAT_FRAME_TARGET, OnFrameTarget);
        EventBus.Unregister<GameState>(GAME_STATE_CHANGED, OnGameStateChanged);
        _fade?.Kill();
        FightFocus.Blur = 0f;
    }

    private void OnFrameTarget(Transform enemy)
    {
        bool first = !_enemy;
        _enemy = enemy;
        if (first && enemy) FightFocus.Far = DistanceTo(enemy) + _margin;     // nothing to glide from yet
        FadeTo(_strength);
    }

    private void OnGameStateChanged(GameState state)
    {
        if (state == GameState.Battle) return;
        _enemy = null;
        FadeTo(0f);
    }

    private void FadeTo(float strength)
    {
        _fade?.Kill();
        _fade = DOTween.To(() => FightFocus.Blur, x => FightFocus.Blur = x, strength, _fadeTime);
    }

    private void LateUpdate()
    {
        if (!_enemy) return;
        Player brother = ServiceLocator.Get<IPartyService>().Active;
        if (!brother) return;

        float a = DistanceTo(brother.transform), b = DistanceTo(_enemy);
        FightFocus.Near = Mathf.Min(a, b) - _margin;

        float far = (FightFocus.Aiming ? a : Mathf.Max(a, b)) + _margin;
        FightFocus.Far = Mathf.SmoothDamp(FightFocus.Far, far, ref _farSpeed, far > FightFocus.Far ? _openTime : _tightenTime);
    }

    private static float DistanceTo(Transform target)
    {
        Transform view = Camera.main.transform;
        return Vector3.Dot(target.position - view.position, view.forward);
    }
}
