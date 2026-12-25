using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Constants;

/// <summary>
/// Fills the command window during a fight: command, then technique, then target.
/// CombatManager says when it is the player's turn; this only turns choices into calls on it.
/// </summary>
public class BattleUIHandler : MonoBehaviour
{
    public static BattleUIHandler Instance { get; private set; }

    [SerializeField] private CommandWindow _window;
    [SerializeField] private TargetMarker _marker;
    [SerializeField] private AttackMark _attackMark;

    [Header("Deflect")]
    [SerializeField] private GameObject _deflectPanel;
    [SerializeField] private Image _deflectBackground;
    [SerializeField] private TMP_Text _deflectTitle;
    [SerializeField] private DeflectSequenceQTE _deflectSequence;

    [Header("Messages")]
    [SerializeField] private TMP_Text _message;
    [SerializeField] private float _messageTime = 0.9f;
    [SerializeField] private Image _slash;
    [SerializeField] private TMP_Text _damage;

    // Positions in the lists below, so going back lands on the row you came from.
    private const int AttackRow = 0, DefendRow = 1, ToolsRow = 2;

    private Player _player;
    private Tween  _messageTween, _hitTween;

    private ICombatService Combat => ServiceLocator.Get<ICombatService>();

    private void Awake()
    {
        Instance = this;
        _deflectPanel.SetActive(false);
        _message.gameObject.SetActive(false);
        _slash.gameObject.SetActive(false);
        _damage.gameObject.SetActive(false);
        EventBus.Register(COMBAT_ENDED, OnCombatEnded);
    }

    private void OnDestroy()
    {
        EventBus.Unregister(COMBAT_ENDED, OnCombatEnded);
        _messageTween?.Kill();
        _hitTween?.Kill();
    }

    private void OnCombatEnded()
    {
        _window.Hide();
        _marker.Clear();
        _deflectPanel.SetActive(false);
    }

    private void Show(CommandMenu menu, int startAt = 0) => _window.Show(menu, _window.Theme.For(_player), startAt);

    // Every choice that uses up the turn closes the window first: the call can end the
    // fight or bring up the next prompt straight away.
    private void Close()
    {
        _window.Hide();
        _marker.Clear();
    }

    // ─── PLAYER TURN ──────────────────────────────────────────────────────────

    public void SetupPlayerTurnMenu(Player player)
    {
        _player = player;
        ShowCommands();
    }

    private void ShowCommands(int startAt = AttackRow)
    {
        var menu = new CommandMenu { glyph = "戦", title = "Command", subtitle = Situation() };

        menu.options.Add(new CommandOption { glyph = "攻", label = "Attack", opensMenu = true,
            help = "Choose a technique, then who it hits.", choose = () => ShowTechniques() });
        menu.options.Add(new CommandOption { glyph = "守", label = "Defend", opensMenu = true,
            help = "Dodge everything this round, or deflect and strike back.", choose = ShowDefend });
        menu.options.Add(new CommandOption { glyph = "具", label = "Tools", opensMenu = true,
            help = "The things you carry.", choose = ShowTools });
        menu.options.Add(new CommandOption { glyph = "逃", label = "Escape",
            help = $"{Combat.EscapeChance(false):P0} chance to slip away. If it fails you lose the turn.",
            choose = () => { Close(); Combat.ExecutePlayerRun(); } });
        menu.options.Add(new CommandOption { glyph = "待", label = "Wait",
            help = "Do nothing this turn and save your energy.",
            choose = () => { Close(); Combat.ExecutePlayerPass(); } });

        Show(menu, startAt);
    }

    // Help on its way matters more than whose turn it is: it is the reason to finish this or get out.
    private string Situation()
    {
        if (Combat.NextArrival() is not { } next) return $"{_window.Theme.For(_player).displayName}'s turn";
        return next.rounds == 1 ? $"{next.enemy.DisplayName} arrives this round" : $"{next.enemy.DisplayName} arrives in {next.rounds} rounds";
    }

    private void ShowTechniques(int startAt = 0)
    {
        _marker.Clear();
        var menu = new CommandMenu { glyph = "攻", title = "Attack", subtitle = "Choose a technique",
                                     back = () => ShowCommands(AttackRow) };

        foreach (SkillNodeSO skill in _player.Progress.skills)
        {
            if (skill.tree != SkillType.Attack) continue;
            int row = menu.options.Count;
            menu.options.Add(new CommandOption
            {
                glyph = skill.glyph, label = skill.skillName, cost = skill.staminaCost, help = skill.description,
                disabledReason = _player.CanAfford(skill.staminaCost) ? null : "Not enough energy.",
                choose = () => { if (skill.HitsEveryone) Attack(skill); else ShowTargets(skill, row); }
            });
        }
        Show(menu, startAt);
    }

    private void ShowTargets(SkillNodeSO skill, int skillRow)
    {
        var menu = new CommandMenu { glyph = "敵", title = skill.skillName, subtitle = "Choose a target",
                                     back = () => ShowTechniques(skillRow) };

        foreach (BaseEnemy enemy in Combat.CombatEnemies)
            menu.options.Add(new CommandOption
            {
                icon = _window.Theme.pawn, label = enemy.DisplayName, health = enemy,
                highlight = () => { Combat.AimAt(enemy); _marker.Follow(enemy); },
                choose    = () => Attack(skill)
            });

        Show(menu, Combat.CombatEnemies.IndexOf(Combat.Target));
    }

    private void Attack(SkillNodeSO skill)
    {
        Close();
        Combat.ExecutePlayerCombatAction(skill, Combat.Target);
    }

    private void ShowDefend()
    {
        var menu = new CommandMenu { glyph = "守", title = "Defend", subtitle = "Choose a stance",
                                     back = () => ShowCommands(DefendRow) };
        menu.options.Add(new CommandOption { glyph = "避", label = "Dodge", help = "Every attack this round misses you.",
            choose = () => { Close(); Combat.ExecutePlayerDodge(); } });
        menu.options.Add(new CommandOption { glyph = "弾", label = "Deflect",
            help = "Press the arrows in order and every attack is countered.", choose = StartDeflect });
        Show(menu);
    }

    private void ShowTools()
    {
        int bombs = _player.Progress.smokeBombs;
        var menu = new CommandMenu { glyph = "具", title = "Tools", subtitle = "Choose a tool",
                                     back = () => ShowCommands(ToolsRow) };
        menu.options.Add(new CommandOption { glyph = "煙", label = "Smoke bomb", count = bombs,
            help = $"{Combat.EscapeChance(true):P0} chance to escape.",
            disabledReason = bombs > 0 ? null : "You have none left.",
            choose = () => { Close(); Combat.ExecutePlayerSmokeBomb(); } });
        Show(menu);
    }

    private void StartDeflect()
    {
        Close();
        ShinobiThemeSO.BrotherLook look = _window.Theme.For(_player);
        _deflectBackground.color = look.panel;
        _deflectTitle.color      = look.text;
        _deflectPanel.SetActive(true);
        _deflectSequence.Begin(success =>
        {
            _deflectPanel.SetActive(false);
            Combat.ExecutePlayerDeflect(success);
        });
    }

    // ─── ENEMY TURN ───────────────────────────────────────────────────────────

    // Block is the only answer here: dodging and deflecting are chosen on the player's own turn.
    public void ShowDefensePrompt(BaseEnemy attacker)
    {
        var menu = new CommandMenu { glyph = "守", title = $"{attacker.DisplayName} attacks",
                                     subtitle = "Block before the line burns out" };
        menu.options.Add(new CommandOption { glyph = "守", label = "Block", key = "Enter", choose = Combat.BlockAttack });
        Show(menu);
        _window.SetFuse(1f);
    }

    public void UpdateQTETimer(float ratio)
    {
        _window.SetFuse(ratio);
        _attackMark.SetTime(ratio);
    }

    public void HideDefensePrompt()
    {
        _window.Hide();
        _attackMark.SetTime(0f);
    }

    // ─── MESSAGES ─────────────────────────────────────────────────────────────

    public void ShowFeedback(string message)
    {
        _messageTween?.Kill();
        _message.text  = message;
        _message.alpha = 1f;
        _message.gameObject.SetActive(true);
        _messageTween = DOTween.Sequence()
            .AppendInterval(_messageTime)
            .Append(DOVirtual.Float(1f, 0f, 0.25f, a => _message.alpha = a))
            .OnComplete(() => _message.gameObject.SetActive(false));
    }

    /// <summary>A brush cut and the damage number over whoever was hit.</summary>
    public void ShowHit(Character target, float damage)
    {
        if (!WorldAnchor.Place(_slash.transform, target.transform.position + Vector3.up)) return;
        _damage.transform.position = _slash.transform.position;

        _hitTween?.Kill();
        _slash.fillAmount = 0f;
        _slash.color      = Color.white;
        _damage.text      = $"{damage:0.#}";
        _damage.alpha     = 1f;
        _slash.gameObject.SetActive(true);
        _damage.gameObject.SetActive(true);

        _hitTween = DOTween.Sequence()
            .Append(DOVirtual.Float(0f, 1f, 0.15f, f => _slash.fillAmount = f))
            .AppendInterval(0.45f)
            .Append(DOVirtual.Float(1f, 0f, 0.25f, a =>
            {
                _slash.color  = new Color(1f, 1f, 1f, a);
                _damage.alpha = a;
            }))
            .OnComplete(() =>
            {
                _slash.gameObject.SetActive(false);
                _damage.gameObject.SetActive(false);
            });
    }
}
