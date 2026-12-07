using RPG.Combat.Grid;
using UnityEngine;

namespace RPG.Combat.Cameras
{
    [DefaultExecutionOrder(-50)]
    public class CombatCameraFocusTarget : MonoBehaviour
    {
        [SerializeField] private Transform _fallbackTarget;
        [SerializeField] private Vector3 _localOffset = new Vector3(0f, 1.2f, 0f);
        [SerializeField] private float _positionSmoothTime = 0.18f;
        [SerializeField] private float _rotationSmoothTime = 0.25f;
        [Tooltip("Copia o yaw do alvo. Use apenas no proxy da camera de inimigo.")]
        [SerializeField] private bool _copyTargetYaw = false;

        private Transform _transform;
        private Transform _target;
        private StageEntityController _entity;
        private Vector3 _velocity;
        private float _yaw;
        private float _yawVelocity;
        private bool _faceStageCenter;

        public Transform Target { get { return _target; } }
        public StageEntityController Entity { get { return _entity; } }

        private Transform ActiveTarget
        {
            get { return _target != null ? _target : _fallbackTarget; }
        }
        private void Awake()
        {
            _transform = transform;
            _yaw = _transform.eulerAngles.y;
        }
        private void Start()
        {
            Snap();
        }
        public void SetTarget(Transform target, bool snap = false)
        {
            _target = target;
            _entity = null;

            if (snap) Snap();
        }
        public void SetEntityTarget(StageEntityController entity, bool snap = false)
        {
            _target = entity != null ? entity.transform : null;
            _entity = entity;

            if (snap) Snap();
        }
        public void FaceStageCenter()
        {
            _faceStageCenter = true;
        }
        private void Snap()
        {
            Transform target = ActiveTarget;

            if (_copyTargetYaw)
            {
                _yaw = DesiredYaw(target);
                _transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }

            _transform.position = DesiredPosition(target);
            _velocity = Vector3.zero;
            _yawVelocity = 0f;
        }
        private void LateUpdate()
        {
            Transform target = ActiveTarget;

            if (target == null) return;

            if (_copyTargetYaw)
            {
                _yaw = Mathf.SmoothDampAngle(_yaw, DesiredYaw(target), ref _yawVelocity, _rotationSmoothTime);
                _transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }

            _transform.position = Vector3.SmoothDamp(
                _transform.position,
                DesiredPosition(target),
                ref _velocity,
                _positionSmoothTime
            );
        }
        private Vector3 DesiredPosition(Transform target)
        {
            if (target == null) return _localOffset;

            return _copyTargetYaw
                ? target.position + (Quaternion.Euler(0f, _yaw, 0f) * _localOffset)
                : target.position + _localOffset;
        }
        private float DesiredYaw(Transform target)
        {
            if (_faceStageCenter && target != null && _fallbackTarget != null)
            {
                Vector3 awayFromCenter = target.position - _fallbackTarget.position;
                awayFromCenter.y = 0f;

                if (awayFromCenter.sqrMagnitude > 0.0001f)
                {
                    return Quaternion.LookRotation(awayFromCenter, Vector3.up).eulerAngles.y;
                }

                return _yaw;
            }

            Vector3 entityDirection = EntityWorldDirection();

            if (entityDirection != Vector3.zero)
            {
                return Quaternion.LookRotation(entityDirection, Vector3.up).eulerAngles.y;
            }

            return target != null ? target.eulerAngles.y : _yaw;
        }
        private Vector3 EntityWorldDirection()
        {
            if (_entity == null || MapManager.Instance == null) return Vector3.zero;

            return MapManager.Instance.GetWorldDirection(_entity.Position, _entity.Direction);
        }
    }
}
