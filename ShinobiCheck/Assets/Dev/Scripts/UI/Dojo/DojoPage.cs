using UnityEngine;

/// <summary>One tab of the dojo.</summary>
public abstract class DojoPage : MonoBehaviour
{
    /// <summary>Redraws everything for the brother in charge. Called when it opens and after every change.</summary>
    public abstract void Refresh(DojoScreen dojo);
}
