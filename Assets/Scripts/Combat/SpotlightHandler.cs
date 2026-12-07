using DG.Tweening;
using Lugu.Singleton;
using RPG.Combat.Grid;
using RPG.Extensions;
using RPG.Management.Progression;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Splines;
using UnityEngine.UIElements;
using FMODUnity;
using RPG.Audio;

namespace RPG.Combat
{
    public class SpotlightHandler : SingletonMono<SpotlightHandler>
    {
        private int _lastChangeTurn = 0;
        private int _currentPosition = 0;
        private Vector2Int _currentSpotlightPosition = new Vector2Int(0, 1);

        [SerializeField] private EventReference _spotlightOnSFX;
        [SerializeField] private EventReference _spotlightOffSFX;
        private bool _isInitialized = false;

        [SerializeField] private GameObject _visual;
        [SerializeField] private float _closeDuration = 0.2f;
        [SerializeField] private float _hiddenDuration = 0.3f;
        [SerializeField] private float _openDuration = 0.25f;
        [SerializeField] private Ease _closeEase = Ease.InBack;
        [SerializeField] private Ease _openEase = Ease.OutBack;

        private Vector3 _visualScale;
        private Coroutine _updateCoroutine;

        private bool _isSuperActive = false;

        #region Properties

        public Vector2Int CurrentSpotlightPosition { get { return _currentSpotlightPosition; } }
        public bool IsSuperActive { get { return _isSuperActive; } }

        #endregion

        private void Start()
        {
            Init();
        }

        private void OnEnable()
        {
            ActionsManager.Instance.OnPlayerTurnStarted += CheckChangePosition;
            ActionsManager.Instance.OnSpotlightSuperStarted += HandleSpotlightSuper;
            ActionsManager.Instance.OnTileHovered += OnTileHovered;
            ActionsManager.Instance.OnPreviewTileSelected += OnTileSelected;
        }

        private void OnDisable()
        {
            ActionsManager.Instance.OnPlayerTurnStarted -= CheckChangePosition;
            ActionsManager.Instance.OnSpotlightSuperStarted -= HandleSpotlightSuper;
            ActionsManager.Instance.OnTileHovered -= OnTileHovered;
            ActionsManager.Instance.OnPreviewTileSelected -= OnTileSelected;

            if (_visual != null) _visual.transform.DOKill();
        }

        private void CheckChangePosition()
        {
            ChangeVisualPosition(_currentSpotlightPosition);

            if (CombatManager.TurnCount >= _lastChangeTurn + CombatConstants.SPOTLIGHT_CHANGE_TURNS)
            {
                float chance = UnityEngine.Random.Range(0f, 1f);
                int position = chance > 0.5f ? 1 : -1;
                ChangePosition(_currentPosition + (position * (Map.Columns / CombatConstants.MAP_SECTIONS)));
            }
        }

        private void ChangePosition(int position)
        {
            _lastChangeTurn = CombatManager.TurnCount;

            _currentPosition = position;

            _currentPosition += Map.Columns;
            _currentPosition %= Map.Columns;
            StartUpdateSpotlightPosition();
        }

        private void StartUpdateSpotlightPosition()
        {
            if (_updateCoroutine != null) StopCoroutine(_updateCoroutine);
            _updateCoroutine = StartCoroutine(UpdateSpotlightPosition());
        }

        private IEnumerator UpdateSpotlightPosition()
        {
            _currentSpotlightPosition = new Vector2Int(_currentPosition, 1);
            ActionsManager.Instance.OnSpotlightPositionChanged?.Invoke(_currentSpotlightPosition);
            ActionsManager.Instance.OnMapChanged?.Invoke();

            Transform visualTransform = _visual.transform;
            visualTransform.DOKill();

            if (_isInitialized)
            {
                AudioManager.Instance.PlayOneShot(_spotlightOffSFX);
            }

            if (_visual.activeSelf)
            {
                yield return visualTransform
                    .DOScale(Vector3.zero, _closeDuration / CombatManager.CombatSpeed)
                    .SetEase(_closeEase)
                    .WaitForCompletion();
            }

            _visual.SetActive(false);
            ChangeVisualPosition(_currentSpotlightPosition);

            yield return new WaitForSeconds(_hiddenDuration / CombatManager.CombatSpeed);

            AudioManager.Instance.PlayOneShot(_spotlightOnSFX);

            visualTransform.localScale = Vector3.zero;
            _visual.SetActive(true);

            yield return visualTransform
                .DOScale(_visualScale, _openDuration / CombatManager.CombatSpeed)
                .SetEase(_openEase)
                .WaitForCompletion();

            _updateCoroutine = null;
        }

        private void ChangeVisualPosition(Vector2Int spotlightPosition)
        {
            transform.position = MapManager.Instance.GetWorldPosition(spotlightPosition);
            transform.LookAt(Vector3.zero);
        }

        #region Super

        private void HandleSpotlightSuper()
        {
            _isSuperActive = true;
        }

        private void OnTileHovered(Vector2Int tile)
        {
            if (!_isSuperActive) return;

            Vector2Int position = tile;
            position.y = 1;
            ChangeVisualPosition(position);
        }

        private void OnTileSelected(Vector2Int tile)
        {
            if (!_isSuperActive) return;
            ChangePosition(tile.x);
            _isSuperActive = false;
            ActionsManager.Instance.OnSpotlightSuperEnded?.Invoke();
        }

        #endregion

        private void Init()
        {
            if (CombatManager.HasUpgrade(UpgradeConstants.UpgradeKey.Spotlight))
            {
                _currentPosition = UnityEngine.Random.Range(0, CombatConstants.MAP_SECTIONS);
                _currentPosition *= (Map.Columns / CombatConstants.MAP_SECTIONS);
                _visualScale = _visual.transform.localScale;
                _visual.SetActive(false);
                StartUpdateSpotlightPosition();
                _isInitialized = true;
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
