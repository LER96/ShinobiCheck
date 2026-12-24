// Inside Assets/Dev/Scripts/UI/BattleUIHandler.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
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

    [Header("Target Choice")]
    [SerializeField] private GameObject _targetPanel;
    [SerializeField] private TextMeshProUGUI _targetLabel;
    [SerializeField] private Button _previousTargetButton;
    [SerializeField] private Button _nextTargetButton;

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
    [SerializeField] private DeflectSequenceQTE _deflectSequence;   // arrow sequence, player-chosen
    [Tooltip("Enemy turn only: the single defensive choice during the incoming-attack window. Letting it time out takes full damage.")]
    [SerializeField] private Button _blockButton;

    private List<Button> _activeSubMenuButtons = new();

    private void Awake()
    {
        Instance = this;
        if (_blockButton) _blockButton.onClick.AddListener(SelectPassiveBlock);
        if (_previousTargetButton) _previousTargetButton.onClick.AddListener(PreviousTarget);
        if (_nextTargetButton) _nextTargetButton.onClick.AddListener(NextTarget);
        EventBus.Register<Character>(Constants.COMBAT_TARGET_CHANGED, OnTargetChanged);
        if (_targetPanel) _targetPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_blockButton) _blockButton.onClick.RemoveListener(SelectPassiveBlock);
        if (_previousTargetButton) _previousTargetButton.onClick.RemoveListener(PreviousTarget);
        if (_nextTargetButton) _nextTargetButton.onClick.RemoveListener(NextTarget);
        EventBus.Unregister<Character>(Constants.COMBAT_TARGET_CHANGED, OnTargetChanged);
    }

    // ─── TARGET CHOICE ────────────────────────────────────────────────────────

    // The target can be changed for as long as either menu is open.
    private void Update()
    {
        bool choosing = ServiceLocator.TryGet<ICombatService>(out var combat) && combat.InCombat
                        && (_mainMenuPanel.activeSelf || _attackSubMenuPanel.activeSelf);

        if (_targetPanel && _targetPanel.activeSelf != choosing) _targetPanel.SetActive(choosing);
        if (choosing && Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) NextTarget();
    }

    private void NextTarget()     => ServiceLocator.Get<ICombatService>().CycleTarget(1);
    private void PreviousTarget() => ServiceLocator.Get<ICombatService>().CycleTarget(-1);

    private void OnTargetChanged(Character target)
    {
        if (_targetLabel) _targetLabel.text = $"{target.DisplayName}   HP {target.CurrentHP:0.#}/{target.MaxHP:0.#}";

        bool hasChoice = ServiceLocator.Get<ICombatService>().CombatEnemies.Count > 1;
        if (_previousTargetButton) _previousTargetButton.gameObject.SetActive(hasChoice);
        if (_nextTargetButton) _nextTargetButton.gameObject.SetActive(hasChoice);
    }

    public void SetupPlayerTurnMenu(Player player)
    {
        _attackSubMenuPanel.SetActive(false);
        _defensePanel.SetActive(false);
        _mainMenuPanel.SetActive(true);
        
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

        Player player = ServiceLocator.Get<IPartyService>().Active;
        var combatService = ServiceLocator.Get<ICombatService>();

        foreach (SkillNodeSO skill in player.PlayerData.SkillsCollected)
        {
            if (skill.tree == Constants.SkillType.Attack || skill.id > 0)
            {
                Button newBtn = Instantiate(_actionButtonPrefab, _attackButtonsContainer);
                var labels = newBtn.GetComponentsInChildren<TextMeshProUGUI>();   // name on the left, cost on the right
                labels[0].text = skill.skillName;
                labels[1].text = $"{skill.staminaCost} SP";
                newBtn.interactable = player.CanAfford(skill.staminaCost);

                newBtn.onClick.AddListener(() =>
                {
                    // Close first: the attack can end the fight or start the next turn at once.
                    _attackSubMenuPanel.SetActive(false);
                    combatService.ExecutePlayerCombatAction(skill, combatService.Target);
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

    // Player chooses to deflect -> play the timed arrow sequence. Nail it to counter this round.
    public void OnDeflectPressed()
    {
        _mainMenuPanel.SetActive(false);

        if (_deflectSequence == null)
        {
            ((CombatManager)ServiceLocator.Get<ICombatService>()).ExecutePlayerDeflect(true);
            return;
        }

        // The sequence lives under the defense panel, so that has to come up with it.
        // Block belongs to the enemy phase only — keep it out of the player's deflect.
        _defensePanel.SetActive(true);
        if (_blockButton) _blockButton.gameObject.SetActive(false);
        _deflectSequence.Begin(OnDeflectResolved);
    }

    private void OnDeflectResolved(bool success)
    {
        _deflectSequence.gameObject.SetActive(false);
        _defensePanel.SetActive(false);
        ((CombatManager)ServiceLocator.Get<ICombatService>()).ExecutePlayerDeflect(success);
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
        ServiceLocator.Get<ICombatService>().ExecutePlayerPass();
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

    // Enemy is swinging: offer Block for the length of the defense window.
    // Deflect is not on the table here — the player commits to that on their own turn.
    public void ShowDefensePrompt(BaseEnemy attackingEnemy)
    {
        _mainMenuPanel.SetActive(false);
        _attackSubMenuPanel.SetActive(false);
        if (_deflectSequence) _deflectSequence.gameObject.SetActive(false);

        _defensePanel.SetActive(true);
        if (_blockButton)
        {
            _blockButton.gameObject.SetActive(true);
            _blockButton.interactable = true;
        }
    }

    public void UpdateQTETimer(float ratio)
    {
        if (_qteProgressBar) _qteProgressBar.fillAmount = ratio;
    }

    public void HideDefensePrompt() => _defensePanel.SetActive(false);

    // Wired in Awake; also safe to hook from the Inspector. Locks after one press so the
    // choice can't be spammed for the rest of the window.
    public void SelectPassiveBlock()
    {
        if (_blockButton) _blockButton.interactable = false;
        ((CombatManager)ServiceLocator.Get<ICombatService>()).SetPlayerDefenseChoice(CombatManager.DefenseChoice.Block);
    }
}
