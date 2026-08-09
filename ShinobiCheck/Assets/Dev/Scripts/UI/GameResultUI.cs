using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using static Constants;

/// <summary>
/// End-of-run panel. Shows once the game state lands on Win or GameOver, with a Retry
/// button that reloads the current scene.
///
/// Only run-ending states get a panel — clearing a single fight or slipping away from one
/// leaves the player on the map, and BattleUIHandler reports those with a brief popup.
///
/// Put this component on an object that stays active (the canvas), and point _root at the
/// panel it toggles — not at its own GameObject.
/// </summary>
public class GameResultUI : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private Button _retryButton;

    [Header("Copy")]
    [SerializeField] private string _winText    = "Level Cleared";
    [SerializeField] private string _defeatText = "You Died";

    // Registered in Awake rather than OnEnable so the subscription survives _root being
    // toggled off, and so it is in place before the first SetState of the scene.
    private void Awake()
    {
        if (_root) _root.SetActive(false);
        if (_retryButton) _retryButton.onClick.AddListener(Retry);
        EventBus.Register<GameState>(GAME_STATE_CHANGED, OnGameStateChanged);
    }

    private void OnDestroy()
    {
        if (_retryButton) _retryButton.onClick.RemoveListener(Retry);
        EventBus.Unregister<GameState>(GAME_STATE_CHANGED, OnGameStateChanged);
    }

    private void OnGameStateChanged(GameState state)
    {
        if (state != GameState.Win && state != GameState.GameOver) return;

        if (_titleLabel) _titleLabel.text = state == GameState.Win ? _winText : _defeatText;
        if (_root) _root.SetActive(true);
    }

    public void Retry()
    {
        Scene active = SceneManager.GetActiveScene();
        if (active.buildIndex < 0)
        {
            Debug.LogError($"[GameResultUI] Scene '{active.name}' is not in the build's scene " +
                           "list, so it cannot be reloaded. Add it under File > Build Profiles.");
            return;
        }
        SceneManager.LoadScene(active.buildIndex);
    }
}
