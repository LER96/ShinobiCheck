// Inside Assets/Dev/Scripts/UI/BattleUIHandler.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class BattleUIHandler : MonoBehaviour
{
    public static BattleUIHandler Instance { get; private set; }

    [Header("Root Menu Panels")]
    [SerializeField] private GameObject _mainMenuPanel;
    [SerializeField] private GameObject _attackSubMenuPanel;
    [SerializeField] private GameObject _defensePanel;
    [SerializeField] private Transform _attackButtonsContainer;

    [Header("Main Menu Buttons")]
    [SerializeField] private Button _dodgeButton;
    [SerializeField] private Button _deflectButton;
    [SerializeField] private Button _smokeBombButton;
    [SerializeField] private TextMeshProUGUI _smokeBombCountLabel;

    [Header("Result Feedback")]
    [SerializeField] private GameObject _dodgeResultPanel;
    [SerializeField] private GameObject _deflectResultPanel;
    [SerializeField] private GameObject _feedbackPanel;        // generic popup (Stunned!, Missed!, ...)
    [SerializeField] private TextMeshProUGUI _feedbackLabel;
    [SerializeField] private float _resultDisplayDuration = 0.6f;

    [Header("Prefab References")]
    [SerializeField] private Button _actionButtonPrefab;

    [Header("QTE / Deflect Elements")]
    [SerializeField] private Image _qteProgressBar;
    [SerializeField] private GameObject _quickButtonObj;
    [SerializeField] private GameObject _dragGameObj;
    [SerializeField] private RectTransform _dragPointA;
    [SerializeField] private RectTransform _dragPointB;
    [SerializeField] private RectTransform _playerDragHandle;
    [SerializeField] private DeflectSequenceQTE _deflectSequence;   // button-sequence deflect

    private List<Button> _activeSubMenuButtons = new();
    private bool _isDraggingHandle;

    private void Awake() => Instance = this;

    public void SetupPlayerTurnMenu(Player player)
    {
        _attackSubMenuPanel.SetActive(false);
        _defensePanel.SetActive(false);
        _mainMenuPanel.SetActive(true);

        // Update smoke bomb button state
        int bombs = player.PlayerData.SmokeBombs;
        if (_smokeBombButton) _smokeBombButton.interactable = bombs > 0;
        if (_smokeBombCountLabel) _smokeBombCountLabel.text = $"x{bombs}";
    }

    // ─── MAIN MENU BUTTON HANDLERS ────────────────────────────────────────────

    public void OnAttackMenuPressed()
    {
        _mainMenuPanel.SetActive(false);
        _attackSubMenuPanel.SetActive(true);

        foreach (var btn in _activeSubMenuButtons) Destroy(btn.gameObject);
        _activeSubMenuButtons.Clear();

        Player player = ServiceLocator.Get<IPlayerService>().PlayerCharacter;
        var combatService = ServiceLocator.Get<ICombatService>();

        foreach (SkillNodeSO skill in player.PlayerData.SkillsCollected)
        {
            if (skill.tree == Constants.SkillType.Attack || skill.id > 0)
            {
                Button newBtn = Instantiate(_actionButtonPrefab, _attackButtonsContainer);
                newBtn.GetComponentInChildren<TextMeshProUGUI>().text = $"{skill.skillName} ({skill.staminaCost} SP)";
                newBtn.interactable = player.Data.Energy >= skill.staminaCost;

                newBtn.onClick.AddListener(() =>
                {
                    if (combatService.CombatEnemies.Count > 0)
                    {
                        BaseEnemy targetEnemy = combatService.CombatEnemies[0];
                        player.UseEnergy(-skill.staminaCost);
                        combatService.ExecutePlayerCombatAction(skill, targetEnemy);
                    }
                    _attackSubMenuPanel.SetActive(false);
                });

                _activeSubMenuButtons.Add(newBtn);
            }
        }
    }

    // Player spends turn in full dodge stance — next enemy phase all attacks miss.
    public void OnDodgePressed()
    {
        _mainMenuPanel.SetActive(false);
        ServiceLocator.Get<ICombatService>().ExecutePlayerDodge();
    }

    // Player braces for a deflect — auto-counters each incoming attack this round.
    public void OnDeflectPressed()
    {
        _mainMenuPanel.SetActive(false);
        ServiceLocator.Get<ICombatService>().ExecutePlayerDeflectStance();
    }

    // Chance-based escape.
    public void OnEscapePressed()
    {
        _mainMenuPanel.SetActive(false);
        ServiceLocator.Get<ICombatService>().ExecutePlayerRun();
    }

    // Guaranteed escape using a smoke bomb item.
    public void OnSmokeBombPressed()
    {
        _mainMenuPanel.SetActive(false);
        ServiceLocator.Get<ICombatService>().ExecutePlayerSmokeBomb();
    }

    public void OnPassPressed()
    {
        _mainMenuPanel.SetActive(false);
        ((CombatManager)ServiceLocator.Get<ICombatService>()).SetPlayerDefenseChoice(CombatManager.DefenseChoice.None);
    }

    public void OnBackToMainMenu()
    {
        _attackSubMenuPanel.SetActive(false);
        _mainMenuPanel.SetActive(true);
    }

    // ─── RESULT FEEDBACK ──────────────────────────────────────────────────────

    public void ShowDodgeResult()
    {
        if (!_dodgeResultPanel) return;
        _dodgeResultPanel.SetActive(true);
        DOVirtual.DelayedCall(_resultDisplayDuration, () =>
        {
            if (_dodgeResultPanel) _dodgeResultPanel.SetActive(false);
        });
    }

    public void ShowDeflectResult()
    {
        if (!_deflectResultPanel) return;
        _deflectResultPanel.SetActive(true);
        DOVirtual.DelayedCall(_resultDisplayDuration, () =>
        {
            if (_deflectResultPanel) _deflectResultPanel.SetActive(false);
        });
    }

    // Generic floating popup used for status feedback (Stunned!, Blinded — missed!, ...).
    public void ShowFeedback(string message)
    {
        if (!_feedbackPanel) return;
        if (_feedbackLabel) _feedbackLabel.text = message;
        _feedbackPanel.SetActive(true);
        DOVirtual.DelayedCall(_resultDisplayDuration, () =>
        {
            if (_feedbackPanel) _feedbackPanel.SetActive(false);
        });
    }

    // ─── DEFENSE / QTE TIMED ACTIONS ──────────────────────────────────────────

    public void ShowDefensePrompt(BaseEnemy attackingEnemy)
    {
        _mainMenuPanel.SetActive(false);
        _attackSubMenuPanel.SetActive(false);
        _defensePanel.SetActive(true);

        if (Random.value > 0.5f) SetupQuickButtonGame();
        else SetupSequenceGame();
    }

    public void UpdateQTETimer(float ratio) => _qteProgressBar.fillAmount = ratio;

    public void HideDefensePrompt()
    {
        if (_deflectSequence != null) _deflectSequence.Cancel();
        _defensePanel.SetActive(false);
    }

    public void SelectPassiveBlock() =>
        ((CombatManager)ServiceLocator.Get<ICombatService>()).SetPlayerDefenseChoice(CombatManager.DefenseChoice.Block);

    private void SetupQuickButtonGame()
    {
        _dragGameObj.SetActive(false);
        _quickButtonObj.SetActive(true);
        _quickButtonObj.transform.localScale = Vector3.zero;
        _quickButtonObj.transform.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutBack);
    }

    public void OnQuickButtonClickSuccess() =>
        ((CombatManager)ServiceLocator.Get<ICombatService>()).SetPlayerDefenseChoice(CombatManager.DefenseChoice.DeflectSuccess);

    // Button-sequence deflect: show a random input sequence; completing it deflects.
    private void SetupSequenceGame()
    {
        _quickButtonObj.SetActive(false);
        _dragGameObj.SetActive(false);
        if (_deflectSequence != null) _deflectSequence.Begin(OnSequenceComplete);
    }

    private void OnSequenceComplete(bool success)
    {
        if (_deflectSequence != null) _deflectSequence.gameObject.SetActive(false);
        ((CombatManager)ServiceLocator.Get<ICombatService>()).SetPlayerDefenseChoice(
            success ? CombatManager.DefenseChoice.DeflectSuccess : CombatManager.DefenseChoice.DeflectFailure);
    }

    private void SetupDragPointsGame()
    {
        _quickButtonObj.SetActive(false);
        _dragGameObj.SetActive(true);
        _playerDragHandle.anchoredPosition = _dragPointA.anchoredPosition;
        _isDraggingHandle = false;
    }

    public void UpdateDragPosition(Vector2 screenMousePos)
    {
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)_dragGameObj.transform, screenMousePos, null, out Vector2 localPoint))
        {
            float clampedX = Mathf.Clamp(localPoint.x, _dragPointA.anchoredPosition.x, _dragPointB.anchoredPosition.x);
            _playerDragHandle.anchoredPosition = new Vector2(clampedX, _dragPointA.anchoredPosition.y);

            if (Mathf.Abs(_playerDragHandle.anchoredPosition.x - _dragPointB.anchoredPosition.x) < 25f)
            {
                _dragGameObj.SetActive(false);
                ((CombatManager)ServiceLocator.Get<ICombatService>()).SetPlayerDefenseChoice(CombatManager.DefenseChoice.DeflectSuccess);
            }
        }
    }
}
