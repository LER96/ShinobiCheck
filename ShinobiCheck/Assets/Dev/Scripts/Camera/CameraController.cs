using System;
using DG.Tweening;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using static Constants;

public class CameraController : MonoBehaviour
{
    public float Distance => forwardDistance;
    public Camera Camera => camera;
    public CameraSO CameraSettings => cameraSettings;
    
    [SerializeField] private CameraSO cameraSettings;
    [SerializeField] private new Camera camera;
    [SerializeField] private Transform followTarget;

    // Distance from camera to target along the camera’s forward axis.
    [SerializeField] private float forwardDistance;
    private float targetDistance;
    private float zoomVelocity;
    private bool controlsLocked;

    private Tween currentCameraTween;
    
    public void LockControls(bool shouldLock)
    {
        controlsLocked = shouldLock;
    }

    private void SetTarget(Transform target)
    {
        followTarget = target;
        forwardDistance = cameraSettings.startingDistance;
        targetDistance = forwardDistance;
        Recenter();
    }

    private void Awake()
    {
        EventBus.Register<Transform>(CAMERA_SET_TARGET, SetTarget);
    }
    
    private void LateUpdate()
    {
        if (!followTarget) return;

        HandleZoom();

        if (currentCameraTween == null || !currentCameraTween.IsActive())
        {
            forwardDistance = Mathf.SmoothDamp(forwardDistance, targetDistance, ref zoomVelocity, cameraSettings.zoomSmoothTime);
        }

        // Keep the target on the camera’s forward axis while preserving the camera’s rotation.
        transform.position = followTarget.position - transform.forward * forwardDistance;
    }

    private void HandleZoom()
    {
        if (Mouse.current == null || controlsLocked) return;

        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Abs(scroll) > 0.01f)
        {
            currentCameraTween?.Kill();
            
            targetDistance -= scroll * cameraSettings.zoomSpeed * Time.deltaTime;
            targetDistance = Mathf.Clamp(targetDistance, cameraSettings.minDistance, cameraSettings.maxDistance);
        }
    }

    private void Recenter()
    {
        if (followTarget)
            transform.position = followTarget.position - transform.forward * forwardDistance;
    }


}
