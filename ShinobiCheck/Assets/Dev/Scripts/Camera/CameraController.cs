using System;
using DG.Tweening;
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

    [Header("Cinemachine hand-off")]
    [Tooltip("Drag the Cinemachine Camera (vcam) component here. It's disabled while in combat so this script can drive the camera, and re-enabled on exit so Cinemachine blends back. Leave empty if you don't use Cinemachine.")]
    [SerializeField] private Behaviour _cinemachineCamera;

    // Distance from camera to target along the camera’s forward axis.
    [SerializeField] private float forwardDistance;
    private float targetDistance;
    private float zoomVelocity;
    private bool controlsLocked;

    private Tween currentCameraTween;

    // ── Combat (over-the-shoulder) state ───────────────────────────────────────
    private bool       _combatMode;
    private Transform  _combatEnemy;
    private Quaternion _mapRotation;     // map-view rotation, for the manual (non-Cinemachine) return
    private float      _shoulderSign = 1f;

    // The transform we actually move for the combat shot: the rendering camera.
    private Transform CamT => camera ? camera.transform : transform;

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
        EventBus.Register<Transform>(COMBAT_FRAME_TARGET, OnFrameTarget);
        EventBus.Register<GameState>(GAME_STATE_CHANGED, OnGameStateChanged);
    }

    private void OnDestroy()
    {
        EventBus.Unregister<Transform>(CAMERA_SET_TARGET, SetTarget);
        EventBus.Unregister<Transform>(COMBAT_FRAME_TARGET, OnFrameTarget);
        EventBus.Unregister<GameState>(GAME_STATE_CHANGED, OnGameStateChanged);
    }

    private void LateUpdate()
    {
        if (!followTarget) return;
        if (_combatMode) return;            // combat pose is tween-driven; skip map follow
        if (_cinemachineCamera) return;     // Cinemachine owns the map follow; nothing for us to do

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
        if (followTarget && !_cinemachineCamera)
            transform.position = followTarget.position - transform.forward * forwardDistance;
    }

    // ── Combat camera ──────────────────────────────────────────────────────────

    private void OnFrameTarget(Transform enemy)
    {
        if (!enemy) return;
        EnterCombat(enemy);
    }

    private void OnGameStateChanged(GameState state)
    {
        if (state != GameState.Battle && _combatMode) ExitCombat();
    }

    public void EnterCombat(Transform enemy)
    {
        if (!_combatMode)
        {
            _mapRotation   = CamT.rotation;          // remembered for the non-Cinemachine return path
            _combatMode    = true;
            controlsLocked = true;
            _shoulderSign  = cameraSettings.combatRightShoulder ? 1f : -1f;

            // Take the camera away from Cinemachine so we can move it ourselves.
            if (_cinemachineCamera) _cinemachineCamera.enabled = false;
        }
        _combatEnemy = enemy;
        TweenToCombatPose();
    }

    public void ExitCombat()
    {
        if (!_combatMode) return;
        controlsLocked = false;
        currentCameraTween?.Kill();

        if (_cinemachineCamera)
        {
            // Re-enable the vcam: Cinemachine's brain blends the camera back to the follow pose.
            _combatMode  = false;
            _combatEnemy = null;
            _cinemachineCamera.enabled = true;
            return;
        }

        // No Cinemachine: tween ourselves back to the stored map pose.
        Vector3 fwd = _mapRotation * Vector3.forward;
        Vector3 pos = followTarget ? followTarget.position - fwd * forwardDistance : CamT.position;

        var seq = DOTween.Sequence();
        seq.Join(CamT.DOMove(pos, cameraSettings.combatTransitionTime).SetEase(Ease.InOutCubic));
        seq.Join(CamT.DORotateQuaternion(_mapRotation, cameraSettings.combatTransitionTime).SetEase(Ease.InOutCubic));
        seq.OnComplete(() => { _combatMode = false; _combatEnemy = null; });
        currentCameraTween = seq;
    }

    private void TweenToCombatPose()
    {
        Transform playerAnchor = ResolvePlayerAnchor();
        if (!playerAnchor || !_combatEnemy) return;

        Vector3 p = playerAnchor.position;
        Vector3 e = _combatEnemy.position;

        Vector3 flatForward = e - p;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude < 0.0001f) flatForward = playerAnchor.forward; // same-spot fallback
        flatForward.Normalize();

        Vector3 right = Vector3.Cross(Vector3.up, flatForward);

        Vector3 camPos = p
            - flatForward * cameraSettings.combatBackDistance
            + right * (cameraSettings.combatShoulderOffset * _shoulderSign)
            + Vector3.up * cameraSettings.combatHeight;

        Vector3 lookAt = e + Vector3.up * cameraSettings.combatLookHeight;
        Quaternion camRot = Quaternion.LookRotation((lookAt - camPos).normalized, Vector3.up);

        currentCameraTween?.Kill();
        var seq = DOTween.Sequence();
        seq.Join(CamT.DOMove(camPos, cameraSettings.combatTransitionTime).SetEase(Ease.InOutCubic));
        seq.Join(CamT.DORotateQuaternion(camRot, cameraSettings.combatTransitionTime).SetEase(Ease.InOutCubic));
        currentCameraTween = seq;
    }

    private Transform ResolvePlayerAnchor()
    {
        if (ServiceLocator.TryGet<IPlayerService>(out var ps) && ps.PlayerCharacter)
        {
            var player = ps.PlayerCharacter;
            return player.Center ? player.Center : player.transform;
        }
        return followTarget;
    }
}