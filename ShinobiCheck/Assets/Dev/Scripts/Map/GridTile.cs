using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using static Constants;

public class GridTile : MonoBehaviour
{
    [SerializeField] Vector2Int _pos;
    [SerializeField] MMF_Player _tileEffect;

    [Header("Material")]
    [SerializeField] MeshRenderer _tileMat;
    [SerializeField] Material _pressableMat, _unpressableMat, _hoverMat, _selectedMat, _occupied, _block, _path;
    [Tooltip("A tile he can move to that an enemy is watching.")]
    [SerializeField] Material _watchedMat;

    [Header("Radar & Visibility")]
    [SerializeField] private bool _isRevealed = false;
    [SerializeField] private GameObject _visualContent;
    [SerializeField] private MMF_Player _revealFeedback;

    private int hCost, gCost;
    [SerializeField] private bool _walkable;
    private bool _jumpingOver;
    [SerializeField] private TileType _type;
    private Position _position;
    private Character _characterOn;

    public int H => hCost;
    public int G => gCost;
    public int F => hCost + gCost;

    public bool IsRevealed => _isRevealed;
    public bool JumpingOver { get => _jumpingOver; set=> _jumpingOver = value; }
    /// <summary>The enemy you assassinate by landing here.</summary>
    public BaseEnemy JumpTarget { get; set; }
    /// <summary>An enemy whose sight the active brother can read is watching it.</summary>
    public bool Watched { get; set; }
    public bool Walkable { get => _walkable; set => _walkable = value; }
    public MMF_Player Effect => _tileEffect;
    public TileType TileType => _type;
    public Position TilePosition => _position;
    public Vector2Int TilePositionInt => _pos;
    public Character CharacterTile { get => _characterOn; set => _characterOn = value; }

    public void SetRevealed(bool state)
    {
        _isRevealed = state; 
    }

    public void SetTile(TileType type, Position position)
    {
        _isRevealed = false;
        //_visualContent.SetActive(false);
        _position = position;
        _pos = new Vector2Int(position.X, position.Y);
        SetMat(type);
    }

    public void SetPositon(Position pos)
    {
        _position = pos;
    }

    public string TileToString()
    {
        return $"{_position.ToString()}";
    }

    public void SetMat(TileType mat)
    {
        _type = mat;
        _walkable = true;
        switch (mat)
        {
            case TileType.Active:
                _tileMat.material = Watched ? _watchedMat : _pressableMat;
                break;
            case TileType.Inactive:
                _tileMat.material = _unpressableMat;
                break;
            case TileType.Hover:
                _tileMat.material = _hoverMat;
                break;
            case TileType.Selected:
                _tileMat.material = _selectedMat;
                break;
            case TileType.Occupied:
                _tileMat.material = _occupied;
                _walkable = false;
                break;
            case TileType.Block:
                _tileMat.material = _block;
                _walkable = false;
                break;
            case TileType.Path:
                _tileMat.material= _path;
                break;
        }
    }

    public bool ComapreTile(Position a)
    {
        return _position.Equals(a);
    }

    public bool ComapreTile(Vector2Int a)
    {
        Position _a = new Position(a.x, a.y);
        return _position.Equals(_a);
    }
}