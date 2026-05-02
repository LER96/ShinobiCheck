using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Constants;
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

    [SerializeField] protected float _currentHp,_maxHP;
    protected float _damage;
    protected float _currentEnergy, _maxEnergy;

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
        float energyRatio = _currentEnergy / _maxEnergy;
        GameManager.Instance.UI.EnergyBar.UpdateSlider(_currentEnergy);

        float hpRatio = _currentHp / _maxHP;
        GameManager.Instance.UI.HPBar.UpdateSlider(_currentHp);
    }

    protected virtual void SetData()
    {
        if (_animationHandler) _animationHandler.Character = this;

        //Variables
        _maxHP = _characterData.HP;
        GameManager.Instance.UI.HPBar.SetSlots((int)_maxHP);
        _currentHp= _maxHP;

        _maxEnergy = _characterData.Energy;
        _currentEnergy= _maxEnergy;

        _damage = _characterData.Damage;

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
        if(_currentTile)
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
        character.TakeDamage(this._damage);
    }
}
