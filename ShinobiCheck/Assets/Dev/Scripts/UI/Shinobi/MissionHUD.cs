using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static Constants;

/// <summary>The bonus objectives at the top left of the map. A missed one is struck through.</summary>
public class MissionHUD : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [Tooltip("Copied for every objective.")]
    [SerializeField] private TMP_Text _line;
    [SerializeField] private Color _open   = new(0.95f, 0.93f, 0.89f);
    [SerializeField] private Color _done   = new(1f, 0.78f, 0.2f);
    [SerializeField] private Color _failed = new(0.95f, 0.93f, 0.89f, 0.4f);

    private readonly List<TMP_Text> _lines = new();

    private void Awake()
    {
        _line.gameObject.SetActive(false);
        _root.SetActive(false);
        EventBus.Register(MISSION_CHANGED, Refresh);
        EventBus.Register<GameState>(GAME_STATE_CHANGED, OnStateChanged);
    }

    private void OnDestroy()
    {
        EventBus.Unregister(MISSION_CHANGED, Refresh);
        EventBus.Unregister<GameState>(GAME_STATE_CHANGED, OnStateChanged);
    }

    // A fight has the turn order up there.
    private void OnStateChanged(GameState state) => _root.SetActive(state == GameState.Play);

    private void Refresh()
    {
        var mission = ServiceLocator.Get<IMissionService>();
        if (!mission.Level) return;

        List<MissionObjective> objectives = mission.Level.objectives;
        while (_lines.Count < objectives.Count)
        {
            _lines.Add(Instantiate(_line, _line.transform.parent));
            _lines[^1].gameObject.SetActive(true);
        }
        for (int i = 0; i < objectives.Count; i++)
        {
            ObjectiveState state = mission.Record.StateOf(objectives[i]);
            string text = objectives[i].Text;
            if (objectives[i].type == ObjectiveType.WithinTurns && state == ObjectiveState.Open) text += $"  ({mission.Record.turns})";
            _lines[i].text  = state == ObjectiveState.Failed ? $"<s>{text}</s>" : text;
            _lines[i].color = state switch { ObjectiveState.Done => _done, ObjectiveState.Failed => _failed, _ => _open };
        }
    }
}
