using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static EnumHandler;
//using static UnityEditor.PlayerSettings;

public class Character : MonoBehaviour, IDamageable, IKillable, IMoveable
{
    [Header("Character Data")]
    [SerializeField] protected CharacterSO _characterData;
    [SerializeField] protected float _turnDelay;

    [Header("Character Visual")]
    [SerializeField] protected CharacterAnimationHandler _animationHandler;
    [SerializeField] protected GameObject _characterBody;

    protected Vector2Int _characterPos, _startPos;
    protected Vector2Int _currentPos;

    protected float _currentHp,_maxHP;
    protected float _damage;
    protected float _currentEnergy, _maxEnergy;
    protected float _speed, _stealth;

    // Active status effects -> remaining turns.
    private readonly Dictionary<EnumHandler.StatusType, int> _statuses = new Dictionary<EnumHandler.StatusType, int>();

    protected List<Vector2Int> _moveableSteps= new List<Vector2Int>();
    protected List<GridTile> _moveableTile = new List<GridTile>();
    protected GridTile _currentTile;

    #region Getters
    public float MaxEnergy { get => _maxEnergy; set => SetEnergy(value); }
    public float MaxHP { get=> _maxHP; set => _maxHP = value; }
    public CharacterAnimationHandler AnimationHandler { get => _animationHandler; }
    public GameObject Body=> _characterBody;
    public CharacterSO Data => _characterData;
    public Vector2Int StartPosition { get=> _startPos; set => SetStart(value); }
    public Vector2Int CharacterPosition => _characterPos;
    public List<Vector2Int> MoveableSteps => _moveableSteps;
    public List<GridTile> MoveTiles { get => _moveableTile; set => SetMoveable(value); }
    public GridTile CharacterTile { get => _currentTile; set => SetCharacterPos(value); }
    public Position PlayerPos => _currentTile.TilePosition;

    // Combat helpers
    public float Initiative => _speed;
    public float Stealth => _stealth;
    public float AttackPower => _damage;
    public float CurrentHP => _currentHp;
    public float HealthRatio => _maxHP > 0f ? _currentHp / _maxHP : 0f;
    #endregion

    protected virtual void OnEnable() 
    {

    }

    protected virtual void OnDisable() { }

    protected virtual void Start()
    {
        GameManager.OnCharacterJoin?.Invoke(this);
        SetData();
    }

    protected void SetStart(Vector2Int pos)
    {
        _startPos = pos;
        _characterPos = pos;
    }

    protected void SetEnergy(float value)
    {
        _maxEnergy = value;
        _currentEnergy = _maxEnergy;
        SetUIRatio();
    }

    protected virtual void SetUIRatio()
    {
        float ratio = _currentEnergy / _maxEnergy;
        GameManager.Instance.UI.EnergyBar.UpdateSlider(ratio);
    }

    protected virtual void SetData()
    {
        if (_animationHandler != null) _animationHandler.Character = this;

        //Variables
        _maxHP = _characterData.HP;
        _currentHp= _maxHP;

        _maxEnergy = _characterData.Energy;
        _currentEnergy= _maxEnergy;

        _damage = _characterData.Damage;
        _speed = _characterData.Speed;
        _stealth = _characterData.Stealth;

        //Create moveable dirrection List
        _moveableSteps.Clear();
        for (int i = 0; i < _characterData.MoveablePositions.Count; i++)
        {
            _moveableSteps.Add(_characterData.MoveablePositions[i]);
        }
    }

    //On player Set On Tile
    protected virtual void SetCharacterPos(GridTile tile)
    {
        tile.CharacterTile = this;
        _currentTile = tile;
        _currentTile.SetMat(TileType.Occupied);
        if(_currentTile != null)
        {
            transform.position= _currentTile.transform.position;
        }
    }

    protected virtual void SetAnimation()
    {
        
    }

    protected virtual void RotateTowards()
    {
        Vector3 dir = _currentTile.transform.position - transform.position;
        float _angle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        Quaternion desireRotation = Quaternion.Euler(0, _angle, 0);
        _characterBody.transform.DORotateQuaternion(desireRotation, .3f);
    }

    public virtual void Death()
    {
        GameManager.OnCharacterDie?.Invoke(this);
        this.gameObject.SetActive(false);
    }

    public virtual bool UseEnergy(float energy)
    {
        _currentEnergy += energy;
        if (_currentEnergy < 0)
        {
            _currentEnergy = 0;
            SetUIRatio();
            return false;
        }
        else if (_currentEnergy > _maxEnergy)
            _currentEnergy = _maxEnergy;

        SetUIRatio();
        return true;
    }

    public virtual void TakeDamage(float takeDamage)
    {
        _currentHp -= takeDamage;

        if (_currentHp <= 0)
        {
            _currentHp = 0;
            Death();
        }
    }

    public virtual void MoveTo(GridTile tile){ }

    protected virtual IEnumerator TurnDelay()
    {
        yield return new WaitForSeconds(_turnDelay);
    }

    protected virtual void SetMoveable(List<GridTile> tiles){ }

    public virtual void ApplyDamage(Character character)
    {
    }

    #region Status Effects
    // Apply (or refresh) a status for a number of turns. Longest duration wins.
    public void ApplyStatus(EnumHandler.StatusType status, int turns)
    {
        if (status == EnumHandler.StatusType.None || turns <= 0) return;

        if (_statuses.TryGetValue(status, out int current))
            _statuses[status] = Mathf.Max(current, turns);
        else
            _statuses.Add(status, turns);
    }

    public bool HasStatus(EnumHandler.StatusType status)
        => _statuses.TryGetValue(status, out int turns) && turns > 0;

    // Call once at the end of this character's turn to count statuses down.
    public void TickStatuses()
    {
        if (_statuses.Count == 0) return;

        List<EnumHandler.StatusType> keys = new List<EnumHandler.StatusType>(_statuses.Keys);
        foreach (EnumHandler.StatusType key in keys)
        {
            _statuses[key]--;
            if (_statuses[key] <= 0) _statuses.Remove(key);
        }
    }
    #endregion
}
