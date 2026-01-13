using UnityEngine;

public enum TileType
{
    Active,
    Inactive,
    Hover,
    Selected,
    Occupied,
    Walkable,
    Block,
    PlayerStart,
    EnemyStart
}

public interface IPosition 
{
    public int X { get; set; }
    public int Y { get; set; }

}

public struct Position : IPosition
{
    private int _x;
    private int _y;
    public int X { get=> _x; set=> _x=value; }
    public int Y { get => _y; set=>_y=value; }

    public Position(int x, int y)
    {
        _x = x;
        _y = y;
    }

    public override string ToString()
    {
        return $"({_x}, {_y})";
    }

    public override int GetHashCode()
    {
        return X.GetHashCode() ^ Y.GetHashCode();
    }

    public override bool Equals(object obj)
    {
        if (!(obj is Position)) return false;

        var position = (Position)obj;
        return X == position.X && Y == position.Y;
    }

    public static Position operator +(Position a, Position b)
    {
        return new Position(a.X + b.X, a.Y + b.Y);
    }

    public static Position operator -(Position a, Position b)
    {
        return new Position(a.X - b.X, a.Y - b.Y);
    }
}
