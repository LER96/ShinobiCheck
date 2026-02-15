using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using static EnumHandler;

public class GridTile : MonoBehaviour
{
    [SerializeField] Vector2Int _pos;
    [SerializeField] MMF_Player _tileEffect;

    [Header("Material")]
    [SerializeField] MeshRenderer _tileMat;
    [SerializeField] Material _pressableMat, _unpressableMat, _hoverMat, _selectedMat, _occupied, _block, _path;

    [Header("Radar & Visibility")]
    [SerializeField] private bool _isRevealed = false;
    [SerializeField] private GameObject _visualContent; // Child objects like props/decorations
    [SerializeField] private MMF_Player _revealFeedback; // Optional: MMF for fade-in effect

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
    public bool Walkable { get => _walkable; set => _walkable = value; }
    public MMF_Player Effect => _tileEffect;
    public TileType TileType => _type;
    public Position TilePosition => _position;
    public Vector2Int TilePositionInt => _pos;
    public Character CharacterTile { get => _characterOn; set => _characterOn = value; }

    public void SetRevealed(bool state)
    {
        // Optimization: Only trigger if state actually changes
        //if(_isRevealed==state) return;

        _isRevealed = state;

        // Toggle the MeshRenderer
        if (_tileMat != null)
        {
            _tileMat.enabled = state;
        }

        // Toggle child decorations (trees, rocks, etc.)
        if (_visualContent != null)
        {
            _visualContent.SetActive(state);
        }

        // Hide or Show characters standing on this tile
        if (_characterOn != null)
        {
            _characterOn.Body.SetActive(state);
            //_characterOn.gameObject.SetActive(state);
        }

        // Play More Mountains Feedback if assigned (e.g., a scale up or fade)
        if (state && _revealFeedback != null)
        {
            _revealFeedback.PlayFeedbacks();
        }
    }

    public void SetTile(TileType type, Position position)
    {
        _isRevealed = false;
        _visualContent.SetActive(false);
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
                _tileMat.material = _pressableMat;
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