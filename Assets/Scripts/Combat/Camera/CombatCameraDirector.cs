using Lugu.Singleton;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using CharacterController = RPG.Combat.CharacterController;

namespace RPG.Combat.Cameras
{
    [DefaultExecutionOrder(-40)]
    public class CombatCameraDirector : SingletonMono<CombatCameraDirector>
    {
        private const int StandbyPriority = 0;
        private const int PlayerPriority = 15;
        private const int EnemyLivePriority = 20;

        [Header("Cameras")]
        [SerializeField] private CinemachineCamera _playerCamera;
        [SerializeField] private CinemachineCamera _enemyCamera;
        [SerializeField] private CinemachineCamera _bossCamera;
        [SerializeField] private CinemachineInputAxisController _playerAxisController;

        [Header("Focus")]
        [SerializeField] private CombatCameraFocusTarget _playerFocus;
        [SerializeField] private CombatCameraFocusTarget _enemyFocus;
        [SerializeField] private List<CharacterScriptable> _stageCenterCharacters = new List<CharacterScriptable>();

        [Header("Timing")]
        [Tooltip("Todos os tempos sao divididos por CombatManager.CombatSpeed.")]
        [SerializeField] private float _baseBlendTime = 0.5f;
        [SerializeField] private float _enemyFocusSettleTime = 0.4f;
        [SerializeField] private float _returnSettleTime = 0.15f;
        [SerializeField] private float _bossIntroTime = 1.5f;
        [SerializeField] private float _defeatFocusTime = 1f;

        private CinemachineBrain _brain;
        private CinemachineBlendDefinition.Styles _returnBlendStyle;
        private bool _isEnemyViewLive;
        private CharacterController _selectedCharacter;
        private Transform _defeatAnchor;
        private Coroutine _defeatFocusRoutine;
        private CombatCameraFocusTarget _defeatFocus;
        private Transform _defeatPreviousTarget;
        private StageEntityController _defeatPreviousEntity;
        private static float CombatSpeed
        {
            get { return CombatManager.Instance != null ? CombatManager.CombatSpeed : 1f; }
        }
        private static Transform RestTarget
        {
            get { return CombatManager.Instance != null && CombatManager.Apresentador != null ? CombatManager.Apresentador.transform : null; }
        }

        public static bool HasBossCamera
        {
            get { return Instance != null && Instance._bossCamera != null; }
        }

        protected override void Awake()
        {
            base.Awake();

            if (Instance != this) return;

            UnityEngine.Camera main = UnityEngine.Camera.main;

            if (main != null) _brain = main.GetComponent<CinemachineBrain>();

            if (_brain != null) _returnBlendStyle = _brain.DefaultBlend.Style;

            _defeatAnchor = new GameObject("DefeatFocusAnchor").transform;
            _defeatAnchor.SetParent(transform, false);

            ApplyBlendTime();
        }
        private void Start()
        {
            if (Instance != this) return;

            _playerCamera.Priority = PlayerPriority;
            _enemyCamera.Priority = StandbyPriority;
            if (_bossCamera != null) _bossCamera.Priority = StandbyPriority;
            _isEnemyViewLive = false;

            _enemyFocus.FaceStageCenter();
            _playerFocus.SetTarget(RestTarget, true);
        }
        private void OnEnable()
        {
            ActionsManager.Instance.OnCharacterSelected += HandleCharacterSelected;
            ActionsManager.Instance.OnCharacterDeselected += HandleCharacterDeselected;
            ActionsManager.Instance.OnApresentadorSelected += HandleApresentadorSelected;
            ActionsManager.Instance.OnStageEntityDefeated += HandleStageEntityDefeated;
            ActionsManager.Instance.OnActionStart += HandleActionStart;
            ActionsManager.Instance.OnCombatStart += HandleCombatStart;
            ActionsManager.Instance.OnCombatWon += HandleCombatEnded;
            ActionsManager.Instance.OnCombatLost += HandleCombatEnded;
            ActionsManager.Instance.OnPauseToggle += HandlePauseToggle;
            ActionsManager.Instance.OnCombatSpeedChanged += ApplyBlendTime;
        }

        private void OnDisable()
        {
            ActionsManager.Instance.OnCharacterSelected -= HandleCharacterSelected;
            ActionsManager.Instance.OnCharacterDeselected -= HandleCharacterDeselected;
            ActionsManager.Instance.OnApresentadorSelected -= HandleApresentadorSelected;
            ActionsManager.Instance.OnStageEntityDefeated -= HandleStageEntityDefeated;
            ActionsManager.Instance.OnActionStart -= HandleActionStart;
            ActionsManager.Instance.OnCombatStart -= HandleCombatStart;
            ActionsManager.Instance.OnCombatWon -= HandleCombatEnded;
            ActionsManager.Instance.OnCombatLost -= HandleCombatEnded;
            ActionsManager.Instance.OnPauseToggle -= HandlePauseToggle;
            ActionsManager.Instance.OnCombatSpeedChanged -= ApplyBlendTime;
        }
        #region Static API
        public static IEnumerator FocusEntity(StageEntityController entity)
        {
            if (Instance == null || entity == null) yield break;

            if (entity is BossController && entity.SelectedActionIndex == -1) yield break;

            Instance.ApplyBlendStyle(CinemachineBlendDefinition.Styles.Cut);

            if (entity is BossController && Instance._bossCamera != null)
            {
                Instance.SetLiveCamera(Instance._bossCamera);
            }
            else
            {
                Instance._enemyFocus.SetEntityTarget(entity, true);
                Instance.SetLiveCamera(Instance._enemyCamera);
            }

            Instance._isEnemyViewLive = true;

            yield return new WaitForSeconds(Instance._enemyFocusSettleTime / CombatSpeed);
        }
        public static IEnumerator PlayBossIntro()
        {
            if (!HasBossCamera) yield break;

            Instance.ApplyBlendStyle(CinemachineBlendDefinition.Styles.Cut);
            Instance.SetLiveCamera(Instance._bossCamera);
            Instance._isEnemyViewLive = true;

            yield return new WaitForSeconds(Instance._bossIntroTime / CombatSpeed);
        }
        public static void FocusStageCenter()
        {
            if (Instance == null) return;

            Instance.Focus(null);
        }
        public static IEnumerator ReturnToPlayerView()
        {
            if (Instance == null || !Instance._isEnemyViewLive) yield break;

            Instance.ApplyBlendStyle(Instance._returnBlendStyle);

            Instance.StopDefeatFocus();
            Instance.SetStandbyCameras();
            Instance._enemyFocus.SetTarget(null);
            Instance._playerFocus.SetTarget(RestTarget);
            Instance._isEnemyViewLive = false;

            yield return Instance.WaitForBlend();

            yield return new WaitForSeconds(Instance._returnSettleTime / CombatSpeed);
        }

        #endregion

        private void SetLiveCamera(CinemachineCamera liveCamera)
        {
            StopDefeatFocus();
            SetStandbyCameras();

            liveCamera.PreviousStateIsValid = false;
            liveCamera.Priority = EnemyLivePriority;
        }
        private void SetStandbyCameras()
        {
            _enemyCamera.Priority = StandbyPriority;
            if (_bossCamera != null) _bossCamera.Priority = StandbyPriority;
        }
        private IEnumerator DefeatFocusCoroutine()
        {
            yield return new WaitForSeconds(_defeatFocusTime / CombatSpeed);

            _defeatFocusRoutine = null;
            RestoreDefeatFocus();
        }
        private void StopDefeatFocus()
        {
            if (_defeatFocusRoutine == null) return;

            StopCoroutine(_defeatFocusRoutine);
            _defeatFocusRoutine = null;
            RestoreDefeatFocus();
        }
        private void RestoreDefeatFocus()
        {
            _playerCamera.Priority = PlayerPriority;

            if (_defeatFocus != null && _defeatFocus.Target == _defeatAnchor)
            {
                if (_defeatPreviousEntity != null) _defeatFocus.SetEntityTarget(_defeatPreviousEntity);
                else _defeatFocus.SetTarget(_defeatPreviousTarget);
            }

            _defeatFocus = null;
            _defeatPreviousTarget = null;
            _defeatPreviousEntity = null;
        }
        private IEnumerator WaitForBlend()
        {
            if (_brain == null) yield break;

            float elapsed = 0f;
            float timeout = (_baseBlendTime / CombatSpeed) + 1f;

            while (_brain.IsBlending && elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        #region Handlers

        private void HandleCombatStart()
        {
            Focus(RestTarget);
        }
        private void HandleCharacterSelected(CharacterController character)
        {
            _selectedCharacter = character;
            Focus(IsStageCenterCharacter(character) ? RestTarget : character.transform);
        }
        private void HandleCharacterDeselected()
        {
            _selectedCharacter = null;
            Focus(RestTarget);
        }
        private void HandleActionStart()
        {
            if (_selectedCharacter == null)
            {
                Focus(RestTarget);
                return;
            }

            Focus(IsStageCenterCharacter(_selectedCharacter) ? null : _selectedCharacter.transform);
        }
        private bool IsStageCenterCharacter(CharacterController character)
        {
            return character == null || _stageCenterCharacters.Contains(character.CharacterInfo);
        }
        private void HandleApresentadorSelected()
        {
            Focus(RestTarget);
        }

        private void Focus(Transform target)
        {
            if (_isEnemyViewLive) return;

            _playerFocus.SetTarget(target);
        }
        private void HandleStageEntityDefeated(StageEntityController entity)
        {
            if (_playerFocus.Target == entity.transform) _playerFocus.SetTarget(RestTarget);
            if (_enemyFocus.Target == entity.transform) _enemyFocus.SetTarget(null);

            if (_defeatFocusTime <= 0f) return;

            bool isEnemyCameraLive = _enemyCamera.Priority == EnemyLivePriority;

            if (_isEnemyViewLive && !isEnemyCameraLive) return;

            if (_defeatFocusRoutine != null)
            {
                StopCoroutine(_defeatFocusRoutine);
            }
            else
            {
                _defeatFocus = _isEnemyViewLive ? _enemyFocus : _playerFocus;
                _defeatPreviousTarget = _defeatFocus.Target;
                _defeatPreviousEntity = _defeatFocus.Entity;
            }

            _defeatAnchor.position = entity.transform.position;
            _defeatFocus.SetTarget(_defeatAnchor);

            if (!_isEnemyViewLive) _playerCamera.Priority = EnemyLivePriority;

            _defeatFocusRoutine = StartCoroutine(DefeatFocusCoroutine());
        }
        private void HandleCombatEnded()
        {
            StopDefeatFocus();
            SetStandbyCameras();
            _enemyFocus.SetTarget(null);
            _playerFocus.SetTarget(null);
            _isEnemyViewLive = false;
        }
        private void HandlePauseToggle(bool isPaused)
        {
            _playerAxisController.enabled = !isPaused;
        }
        private void ApplyBlendTime()
        {
            if (_brain == null) return;

            _brain.DefaultBlend.Time = _baseBlendTime / CombatSpeed;
        }
        private void ApplyBlendStyle(CinemachineBlendDefinition.Styles style)
        {
            if (_brain == null) return;

            _brain.DefaultBlend.Style = style;
        }
        #endregion
    }
}
