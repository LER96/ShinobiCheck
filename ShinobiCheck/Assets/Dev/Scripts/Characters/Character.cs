using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Character : MonoBehaviour, IDamageable, IKillable
{
    [SerializeField] protected CharacterSO _characterData;
    [SerializeField] protected float _turnDelay;

    protected Vector2Int _characterPos;
    protected Vector2Int _currentPos;
    protected float _currentHp;

    protected List<Vector2Int> _moveableSteps= new List<Vector2Int>();
    protected List<GridTile> _moveableTile = new List<GridTile>();
    protected GridTile _currentTile;

    #region Getters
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

    protected virtual void SetData()
    {
        _characterPos = _characterData.StartPosition;
        _currentHp = _characterData.HP;

        _moveableSteps.Clear();
        for (int i = 0; i < _characterData.MoveablePositions.Count; i++)
        {
            _moveableSteps.Add(_characterData.MoveablePositions[i]);
        }
    }

    protected void SetCharacterPos(GridTile tile)
    {
        _currentTile = tile;
        _currentTile. SetMat(TileMatType.Occupied);
        if(_currentTile != null)
        {
            transform.position= _currentTile.transform.position;
        }
    }

    public virtual void Death()
    {
        GameManager.OnCharacterDie?.Invoke(this);
        this.gameObject.SetActive(false);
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

}
