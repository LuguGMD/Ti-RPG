using RPG.Combat.Actions;
using RPG.Combat.Grid;
using RPG.Extensions;
using RPG.Input;
using System.Collections.Generic;
using UnityEngine;

namespace RPG.Combat.Preview
{
    public class MovementArrowPreviewController : MonoBehaviour
    {
        [Header("Arrow Prefab")]
        [SerializeField] private MovementArrowRenderer _arrowPrefab;

        [Header("Visual & Simulation Settings")]
        [SerializeField] private MovementArrowStyleSettings _styleSettings = new MovementArrowStyleSettings();

        private readonly MovementArrowSimulator _simulator = new MovementArrowSimulator();
        private readonly List<MovementArrowRenderer> _arrowPool = new List<MovementArrowRenderer>(8);
        private readonly List<MovementArrowChain> _chainPool = new List<MovementArrowChain>(8);
        private readonly List<MovementArrowChain> _activeChains = new List<MovementArrowChain>(8);

        private Transform _arrowsContainer;
        private ActionPreviewTile _currentHoveredPreviewTile;
        private Vector2Int _lastHoveredPosition;
        private bool _hasHoveredPosition = false;
        private int _cachedSelectedActionIndex = -1;
        private int _activeArrowCount = 0;
        private int _chainPoolCursor = 0;
        private bool _subscribedToCursorHover = false;

        private void Awake()
        {
            GameObject containerObj = new GameObject("MovementArrowsContainer");
            containerObj.transform.SetParent(transform, false);
            _arrowsContainer = containerObj.transform;
        }

        private void Start()
        {
            TrySubscribeCursorHover();
        }

        private void OnEnable()
        {
            ActionsManager actions = ActionsManager.Instance;
            actions.OnTileHovered += HandleTileHovered;
            actions.OnEntityHovered += HandleEntityHovered;
            actions.OnCharacterSelected += HandleCharacterSelected;
            actions.OnCharacterDeselected += ClearAndHideArrows;
            actions.OnApresentadorSelected += ClearAndHideArrows;
            actions.OnActionStart += ClearAndHideArrows;
            actions.OnActionTileSelected += HandleActionTileSelected;
            actions.OnRotationAnimationStarted += HideActiveArrows;
            actions.OnMapChanged += RefreshCurrentHover;
            actions.OnPlayerTurnEnded += ClearAndHideArrows;
            actions.OnEnemyTurnStarted += ClearAndHideArrows;
            actions.OnCombatWon += ClearAndHideArrows;
            actions.OnCombatLost += ClearAndHideArrows;

            TrySubscribeCursorHover();
        }

        private void OnDisable()
        {
            ActionsManager actions = ActionsManager.Instance;
            if (actions != null)
            {
                actions.OnTileHovered -= HandleTileHovered;
                actions.OnEntityHovered -= HandleEntityHovered;
                actions.OnCharacterSelected -= HandleCharacterSelected;
                actions.OnCharacterDeselected -= ClearAndHideArrows;
                actions.OnApresentadorSelected -= ClearAndHideArrows;
                actions.OnActionStart -= ClearAndHideArrows;
                actions.OnActionTileSelected -= HandleActionTileSelected;
                actions.OnRotationAnimationStarted -= HideActiveArrows;
                actions.OnMapChanged -= RefreshCurrentHover;
                actions.OnPlayerTurnEnded -= ClearAndHideArrows;
                actions.OnEnemyTurnStarted -= ClearAndHideArrows;
                actions.OnCombatWon -= ClearAndHideArrows;
                actions.OnCombatLost -= ClearAndHideArrows;
            }

            UnsubscribeCursorHover();
            ClearAndHideArrows();
        }

        private void LateUpdate()
        {
            if (!_subscribedToCursorHover)
            {
                TrySubscribeCursorHover();
            }

            CharacterController selectedCharacter = CombatManager.Instance != null
                ? CombatManager.SelectedCharacter
                : null;

            if (selectedCharacter == null
                || !CombatManager.HasCombatStarted
                || CombatManager.IsActionInProgress
                || CombatManager.CurrentTurnState != CombatTurnStateEnum.PlayerTurn)
            {
                if (_activeArrowCount > 0)
                {
                    HideActiveArrows();
                }
                _currentHoveredPreviewTile = null;
                _cachedSelectedActionIndex = -1;
                return;
            }

            if (selectedCharacter.SelectedActionIndex != _cachedSelectedActionIndex)
            {
                _cachedSelectedActionIndex = selectedCharacter.SelectedActionIndex;
                if (_hasHoveredPosition)
                {
                    RefreshCurrentHover();
                }
            }

            // Detect when PreviewActionHandler.HidePreview() was called directly (e.g. Cancel button)
            if (_activeArrowCount > 0)
            {
                if (_currentHoveredPreviewTile == null
                    || !_currentHoveredPreviewTile.gameObject.activeInHierarchy
                    || !_currentHoveredPreviewTile.CanBeSelected)
                {
                    _currentHoveredPreviewTile = null;
                    HideActiveArrows();
                }
            }
        }

        private void TrySubscribeCursorHover()
        {
            if (_subscribedToCursorHover)
            {
                return;
            }

            if (CursorInput.Instance != null && CursorInput.Actions != null && CursorInput.Actions.HoverTarget != null)
            {
                CursorInput.Actions.HoverTarget.OnUpdate(HandleCursorHoverTargetChanged);
                _subscribedToCursorHover = true;
            }
        }

        private void UnsubscribeCursorHover()
        {
            if (!_subscribedToCursorHover)
            {
                return;
            }

            if (CursorInput.Instance != null && CursorInput.Actions != null && CursorInput.Actions.HoverTarget != null)
            {
                CursorInput.Actions.HoverTarget.Remove.OnUpdate(HandleCursorHoverTargetChanged);
            }

            _subscribedToCursorHover = false;
        }

        private void HandleCursorHoverTargetChanged(GameObject target)
        {
            if (target == null)
            {
                _hasHoveredPosition = false;
                _currentHoveredPreviewTile = null;
                HideActiveArrows();
                return;
            }

            bool isBoardElement = target.GetComponentInParent<StageTile>() != null
                || target.GetComponentInParent<EntityController>() != null
                || target.GetComponentInParent<PreviewTile>() != null;

            if (!isBoardElement)
            {
                _hasHoveredPosition = false;
                _currentHoveredPreviewTile = null;
                HideActiveArrows();
            }
        }

        private void HandleCharacterSelected(CharacterController character)
        {
            _currentHoveredPreviewTile = null;
            _cachedSelectedActionIndex = character != null ? character.SelectedActionIndex : -1;
            HideActiveArrows();
        }

        private void HandleActionTileSelected(PreviewTileInfo _)
        {
            ClearAndHideArrows();
        }

        private void HandleEntityHovered(EntityController entity)
        {
            if (entity == null || entity.IsDefeated)
            {
                return;
            }

            HandleTileHovered(entity.Position);
        }

        private void HandleTileHovered(Vector2Int hoveredPosition)
        {
            if (MapManager.Instance == null || MapManager.Map == null)
            {
                return;
            }

            _lastHoveredPosition = hoveredPosition.ClampMap();
            _hasHoveredPosition = true;

            RefreshPreviewForPosition(_lastHoveredPosition);
        }

        private void RefreshCurrentHover()
        {
            if (!_hasHoveredPosition)
            {
                HideActiveArrows();
                return;
            }

            RefreshPreviewForPosition(_lastHoveredPosition);
        }

        private void RefreshPreviewForPosition(Vector2Int tilePosition)
        {
            if (_arrowPrefab == null
                || CombatManager.Instance == null
                || !CombatManager.HasCombatStarted
                || CombatManager.IsActionInProgress
                || CombatManager.CurrentTurnState != CombatTurnStateEnum.PlayerTurn)
            {
                _currentHoveredPreviewTile = null;
                HideActiveArrows();
                return;
            }

            CharacterController selectedCharacter = CombatManager.SelectedCharacter;
            if (selectedCharacter == null)
            {
                _currentHoveredPreviewTile = null;
                HideActiveArrows();
                return;
            }

            int actionIndex = selectedCharacter.SelectedActionIndex;
            if (actionIndex < 0 || actionIndex >= selectedCharacter.Actions.Count)
            {
                _currentHoveredPreviewTile = null;
                HideActiveArrows();
                return;
            }

            ActionPreviewTile matchingPreviewTile = FindSelectablePreviewTileAt(tilePosition);
            if (matchingPreviewTile == null || matchingPreviewTile.Info == null)
            {
                _currentHoveredPreviewTile = null;
                HideActiveArrows();
                return;
            }

            _currentHoveredPreviewTile = matchingPreviewTile;
            _cachedSelectedActionIndex = actionIndex;

            CombatAction selectedAction = selectedCharacter.Actions[actionIndex];
            _chainPoolCursor = 0;

            _simulator.BuildPreviewChains(
                selectedCharacter,
                selectedAction,
                matchingPreviewTile.Info,
                _styleSettings,
                _activeChains,
                RentChainFromPool
            );

            RenderChains(_activeChains);
        }

        private static ActionPreviewTile FindSelectablePreviewTileAt(Vector2Int position)
        {
            ActionPreviewTile[] activeTiles = FindObjectsByType<ActionPreviewTile>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );

            for (int i = 0; i < activeTiles.Length; i++)
            {
                ActionPreviewTile tile = activeTiles[i];
                if (tile != null && tile.CanBeSelected && tile.Info != null && tile.TilePosition == position)
                {
                    return tile;
                }
            }

            return null;
        }

        private MovementArrowChain RentChainFromPool()
        {
            if (_chainPoolCursor < _chainPool.Count)
            {
                MovementArrowChain existing = _chainPool[_chainPoolCursor++];
                existing.Clear();
                return existing;
            }

            MovementArrowChain created = new MovementArrowChain();
            _chainPool.Add(created);
            _chainPoolCursor++;
            return created;
        }

        private MovementArrowRenderer GetArrowInstance(int index)
        {
            while (_arrowPool.Count <= index)
            {
                MovementArrowRenderer instance = Instantiate(_arrowPrefab, _arrowsContainer);
                instance.name = $"MovementArrow_{_arrowPool.Count}";
                instance.Hide();
                _arrowPool.Add(instance);
            }

            return _arrowPool[index];
        }

        private void RenderChains(List<MovementArrowChain> chains)
        {
            int neededCount = chains.Count;

            for (int i = 0; i < neededCount; i++)
            {
                MovementArrowRenderer arrow = GetArrowInstance(i);
                arrow.RenderChain(
                    chains[i],
                    _styleSettings.MinSamplesPerSegment,
                    _styleSettings.MaxSamplesPerSegment,
                    _styleSettings.SamplesPerMeter
                );
            }

            for (int i = neededCount; i < _arrowPool.Count; i++)
            {
                _arrowPool[i].Hide();
            }

            _activeArrowCount = neededCount;
        }

        private void HideActiveArrows()
        {
            for (int i = 0; i < _arrowPool.Count; i++)
            {
                if (_arrowPool[i] != null)
                {
                    _arrowPool[i].Hide();
                }
            }

            _activeArrowCount = 0;
        }

        private void ClearAndHideArrows()
        {
            _hasHoveredPosition = false;
            _currentHoveredPreviewTile = null;
            HideActiveArrows();
        }
    }
}
