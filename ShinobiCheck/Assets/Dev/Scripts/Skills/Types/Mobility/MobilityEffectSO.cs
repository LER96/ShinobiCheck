using System.Collections.Generic;

public abstract class MobilityEffectSO : SkillEffectSO
{
    // This allows the ScriptableObject to add or remove tiles from the player's potential moves
    public abstract void ModifyPossibleMoves(Player player, List<GridTile> possibleTiles);
}
