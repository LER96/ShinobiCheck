using DG.Tweening;
using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.TextCore.Text;
using static EnumHandler;

public class Player : Character
{
    private PlayerSO _data;

    //Leveling
    [SerializeField] private int _radarRadius;
    [SerializeField] private int _xpToNextLevel;
    [SerializeField] private MaskPositionUpdater _maskPositionUpdater;
    private bool _isMoving;
    private Character _enemy;
    private List<PlayerXpPerLevel> _xps= new List<PlayerXpPerLevel>();

    public bool IsMoving=> _isMoving;
    public PlayerSO PlayerData => _data;
    public int RadarRadius { get => _radarRadius; set => SetRadius(value); }// _radarRadius = value; }
    public int CurrentLevel { get => _data.currentLevel; set=> _data.currentLevel=value; }
    public int CurrentXP { get => _data.currentXP; set=> _data.currentXP=value; }
    public int SkillPoints {get=> _data.SkillPoints; set=> _data.SkillPoints=value; }

    protected override void Start()
    {
        GameManager.OnPlayerLeveledUp += SetData;
        PlayerManager.Instance.PlayerCharacter = this;
        base.Start();
        _maskPositionUpdater = GetComponent<MaskPositionUpdater>();
        //SetData();
    }

    protected override void SetData()
    {
        _data = (PlayerSO)_characterData;
        if (_data == null) return;
        _xps = _data.XpPerLevels;
        _xpToNextLevel = _xps[CurrentLevel-1].xp;
        _radarRadius = _data.RadarRadius;
        base.SetData();

        foreach (SkillNodeSO skill in _data.SkillsCollected)
        {
            if (skill.effect != null)
            {
                skill.effect.Apply(this);
            }
        }
    }

    public void AddXP(int amount)
    {
        CurrentXP += amount;
        if (CurrentXP >= _xpToNextLevel)
        {
            LevelUp();
        }
    }

    private void SetRadius(int range)
    {
        _radarRadius = range;
        _maskPositionUpdater.Radius= _radarRadius;
    }

    private void LevelUp()
    {
        CurrentLevel++;
        CurrentXP -= _xpToNextLevel;
        SkillPoints++;

        GameManager.OnPlayerLeveledUp?.Invoke();
    }

    public void Rebuild()
    {
        SetData();
    }

    public void PassTurn()
    {
        StartCoroutine(TurnDelay());
    }

    public void ActivateMoveableSkils()
    {
        foreach(SkillNodeSO skill in _data.SkillsCollected)
        {
            if(skill.effect is MobilityEffectSO)
            {
                MobilityEffectSO mobility= (MobilityEffectSO)skill.effect;
                if (mobility != null)
                    mobility.Apply(this);
            }
        }
    }

    protected override void SetMoveable(List<GridTile> tiles)
    {
        _moveableTile.Clear();
        for (int i = 0; i < tiles.Count; i++)
        {
            _moveableTile.Add(tiles[i]);
            tiles[i].SetMat(TileType.Active);
        }
    }

    public override void MoveTo(GridTile tile)
    {
        if (UseEnergy(-1))
        {
            _isMoving = true;
            _currentTile = tile;
            _characterPos = new Vector2Int(tile.TilePosition.X, tile.TilePosition.Y);
            RotateTowards();
            SetAnimation();
            //transform.DOMove(_currentTile.transform.position, 1f).OnComplete(() => ReachedDestination());
            //transform.DOJump(tile.transform.position, 3, 1, .5f).OnComplete(() => ReachedDestination());
        }
        else
        {
            _isMoving = false;
            PassTurn();
        }
    }

    protected override void SetAnimation()
    {
        if (_currentTile.CharacterTile is BaseEnemy)
        {
            _animationHandler.PlayAnimation("Attack");
        }
        else if (_currentTile.JumpingOver)
        {
            _animationHandler.PlayAnimation("JumpOver");
        }
        else
            _animationHandler.PlayAnimation("Roll");
    }

    public void MoveToTile(float duration)
    {
        transform.DOMove(_currentTile.transform.position, duration).OnComplete(() => ReachedDestination());
    }

    public void Attack()
    {
        if (_currentTile == null) return;

        if (_currentTile.CharacterTile is BaseEnemy)
            _enemy = _currentTile.CharacterTile;

        if (_enemy == null) return;
        ApplyDamage(_enemy);
    }

    public override void ApplyDamage(Character character)
    {
        if (character == null) return;
        character.TakeDamage(_damage);
    }

    public override void TakeDamage(float takeDamage)
    {
        _currentHp -= takeDamage;
        SetUIRatio();
        if (_currentHp <= 0)
        {
            _currentHp = 0;
            Death();
        }
    }

    private void ReachedDestination()
    {
        _isMoving = false;
        Attack();

        if (_currentEnergy == 0)
            PassTurn();
        else
        {
            GameManager.Instance.Map.SetBoard();
        }
    }

    protected override void SetCharacterPos(GridTile tile)
    {
        base.SetCharacterPos(tile);
        //GameManager.Instance.Map.UpdateVisibility(_currentTile.TilePositionInt, _data.RadarRadius);
    }

    public void UpdateVisible()
    {
        GameManager.Instance.Map.UpdateVisibility(_currentTile.TilePositionInt, _radarRadius);
    }

    protected override IEnumerator TurnDelay()
    {
        yield return new WaitForSeconds(_turnDelay);
        UseEnergy(1);
        if (CheckEnemies())
            GameManager.NPCTurn?.Invoke();
        else
            GameManager.PlayerTurn?.Invoke();
    }

    private bool CheckEnemies()
    {
        foreach (Character character in GameManager.Instance.Characters)
        {
            if (character is BaseEnemy)
                return true;
        }
        return false;
    }

}

