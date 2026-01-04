using MoreMountains.Feedbacks;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

public class GridTile : MonoBehaviour
{
    [SerializeField] Vector2 _position;
    [SerializeField] MMF_Player _tileEffect;

    [Header("Material")]
    [SerializeField] MeshRenderer _tileMat;
    [SerializeField] Material _regularMat,_hoverMat, _selectedMat;

    public MMF_Player Effect=> _tileEffect;

    private void Start()
    {
        SetMat(TileMatType.Regular);
    }

    public void SetPositon(Position pos)
    {
        _position= new Vector2(pos.X,pos.Y);
    }

    public string TileToString()
    {
        return $"{_position.x}:{_position.y}";
    }


    public void SetMat(TileMatType mat)
    {
        switch (mat)
        {
            case TileMatType.Regular:
                _tileMat.material= _regularMat;
                break;
            case TileMatType.Hover:
                _tileMat.material = _hoverMat;
                break;
            case TileMatType.Selected:
                _tileMat.material = _selectedMat;
                break;
        }
    }
}
