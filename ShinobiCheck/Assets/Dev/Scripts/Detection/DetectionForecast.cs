/// <summary>What one move does to one enemy's meter for the brother making it.</summary>
public struct DetectionForecast
{
    public BaseEnemy enemy;
    public int  before, after;
    public bool sees;               // false when he was only warned by somebody else
}
