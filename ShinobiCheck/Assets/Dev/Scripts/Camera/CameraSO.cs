using UnityEngine;

[CreateAssetMenu(fileName = "Camera Settings", menuName = "ScriptableObject/Camera Data")]
public class CameraSO : ScriptableObject
{
    public float startingDistance;
    public float minDistance;
    public float maxDistance;
    public float zoomSpeed;
    public float zoomSmoothTime = 0.1f;
    public float rotateSpeed = 10f;
}