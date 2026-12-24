using System;
using DG.Tweening;
using Unity.Cinemachine;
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

    private CombatShot _shot;            // where the camera is once the opening move has settled
    private bool       _enteringShot;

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
        if (_cinemachineCamera is CinemachineVirtualCameraBase vcam) vcam.Follow = target;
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
            _enteringShot  = true;
            controlsLocked = true;
            _shoulderSign  = cameraSettings.combatRightShoulder ? 1f : -1f;

            // Take the camera away from Cinemachine so we can move it ourselves.
            if (_cinemachineCamera) _cinemachineCamera.enabled = false;
        }
        else if (_enteringShot && enemy == _combatEnemy) return;   // already on the way to him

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

        Vector3 flat = _combatEnemy.position - playerAnchor.position;
        flat.y = 0f;
        if (flat.sqrMagnitude < 0.0001f) flat = Vector3.Scale(playerAnchor.forward, new Vector3(1f, 0f, 1f)); // same-spot fallback

        var next = new CombatShot
        {
            anchor   = playerAnchor.position,
            yaw      = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg,
            distance = flat.magnitude,
            lookY    = _combatEnemy.position.y + cameraSettings.combatLookHeight
        };
        float time = cameraSettings.combatTransitionTime;

        currentCameraTween?.Kill();

        if (_enteringShot)
        {
            // Coming from the map view: fly straight into place.
            Pose pose = PoseOf(next);
            var seq = DOTween.Sequence();
            seq.Join(CamT.DOMove(pose.position, time).SetEase(Ease.InOutCubic));
            seq.Join(CamT.DORotateQuaternion(pose.rotation, time).SetEase(Ease.InOutCubic));
            seq.OnComplete(() => { _shot = next; _enteringShot = false; });
            currentCameraTween = seq;
            return;
        }

        // Already in the fight: swing around the player to face the new enemy, the short way
        // round. A straight line would pass through the player when enemies stand on both sides.
        CombatShot from = _shot;
        float turn = Mathf.DeltaAngle(from.yaw, next.yaw);
        time *= 1f + Mathf.Abs(turn) / 180f;         // a wide turn gets longer, not faster

        currentCameraTween = DOVirtual.Float(0f, 1f, time, t =>
        {
            _shot.anchor   = Vector3.Lerp(from.anchor, next.anchor, t);
            _shot.yaw      = from.yaw + turn * t;
            _shot.distance = Mathf.Lerp(from.distance, next.distance, t);
            _shot.lookY    = Mathf.Lerp(from.lookY, next.lookY, t);

            Pose pose = PoseOf(_shot);
            CamT.SetPositionAndRotation(pose.position, pose.rotation);
        }).SetEase(Ease.InOutCubic);
    }

    // The over-the-shoulder shot, described as an orbit around the player.
    private struct CombatShot
    {
        public Vector3 anchor;               // the player
        public float   yaw, distance, lookY; // where the enemy is from there
    }

    private Pose PoseOf(CombatShot shot)
    {
        Quaternion facing  = Quaternion.Euler(0f, shot.yaw, 0f);
        Vector3    forward = facing * Vector3.forward;

        Vector3 position = shot.anchor
            - forward * cameraSettings.combatBackDistance
            + facing * Vector3.right * (cameraSettings.combatShoulderOffset * _shoulderSign)
            + Vector3.up * cameraSettings.combatHeight;

        Vector3 lookAt = shot.anchor + forward * shot.distance;
        lookAt.y = shot.lookY;
        return new Pose(position, Quaternion.LookRotation(lookAt - position, Vector3.up));
    }

    private Transform ResolvePlayerAnchor()
    {
        if (ServiceLocator.TryGet<IPartyService>(out var ps) && ps.Active)
        {
            var player = ps.Active;
            return player.Center ? player.Center : player.transform;
        }
        return followTarget;
    }
}