using UnityEngine;

[CreateAssetMenu(fileName = "Camera Settings", menuName = "ScriptableObject/Camera Data")]
public class CameraSO : ScriptableObject
{
    [Header("Map follow")]
    public float startingDistance;
    public float minDistance;
    public float maxDistance;
    public float zoomSpeed;
    public float zoomSmoothTime = 0.1f;
    public float rotateSpeed = 10f;

    [Header("Combat (over-the-shoulder)")]
    [Tooltip("How far behind the player the camera sits.")]
    public float combatBackDistance = 3.5f;
    [Tooltip("Sideways offset so the player sits in a corner, not dead-centre.")]
    public float combatShoulderOffset = 0.9f;
    [Tooltip("Camera height above the player anchor.")]
    public float combatHeight = 1.8f;
    [Tooltip("How high up the enemy the camera aims (≈ chest).")]
    public float combatLookHeight = 1.2f;
    [Tooltip("Seconds for the transition in and out of combat framing.")]
    public float combatTransitionTime = 0.6f;
    [Tooltip("True = over the right shoulder, false = left.")]
    public bool combatRightShoulder = true;
}