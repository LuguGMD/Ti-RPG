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
        [SerializeField] private MovementArrowRenderer _arrowPrefab;
        [SerializeField] private MovementArrowStyleSettings _styleSettings = new MovementArrowStyleSettings();

        private MovementArrowSimulator _simulator = new MovementArrowSimulator();
        private List<MovementArrowRenderer> _arrowPool = new List<MovementArrowRenderer>();
        private List<MovementArrowChain> _activeChains = new List<MovementArrowChain>();

        private Transform _arrowsContainer;
        private ActionPreviewTile _currentHoveredTile;
        private Vector2Int _lastHoveredPos;
        private bool _hasHoveredPos = false;
        private int _lastActionIndex = -1;
        private int _activeArrowCount = 0;
        private bool _cursorSubscribed = false;

        private void Awake()
        {
            _arrowsContainer = new GameObject("MovementArrowsContainer").transform;
            _arrowsContainer.SetParent(transform, false);
        }

        private void Start()
        {
            SubscribeCursorHover();
        }

        private void OnEnable()
        {
            ActionsManager.Instance.OnTileHovered += OnTileHovered;
            ActionsManager.Instance.OnEntityHovered += OnEntityHovered;
            ActionsManager.Instance.OnCharacterSelected += OnCharacterSelected;
            ActionsManager.Instance.OnCharacterDeselected += ClearArrows;
            ActionsManager.Instance.OnApresentadorSelected += ClearArrows;
            ActionsManager.Instance.OnActionStart += ClearArrows;
            ActionsManager.Instance.OnActionTileSelected += OnActionTileSelected;
            ActionsManager.Instance.OnRotationAnimationStarted += HideArrows;
            ActionsManager.Instance.OnMapChanged += RefreshHover;
            ActionsManager.Instance.OnPlayerTurnEnded += ClearArrows;
            ActionsManager.Instance.OnEnemyTurnStarted += ClearArrows;
            ActionsManager.Instance.OnCombatWon += ClearArrows;
            ActionsManager.Instance.OnCombatLost += ClearArrows;

            SubscribeCursorHover();
        }

        private void OnDisable()
        {
            if (ActionsManager.Instance != null)
            {
                ActionsManager.Instance.OnTileHovered -= OnTileHovered;
                ActionsManager.Instance.OnEntityHovered -= OnEntityHovered;
                ActionsManager.Instance.OnCharacterSelected -= OnCharacterSelected;
                ActionsManager.Instance.OnCharacterDeselected -= ClearArrows;
                ActionsManager.Instance.OnApresentadorSelected -= ClearArrows;
                ActionsManager.Instance.OnActionStart -= ClearArrows;
                ActionsManager.Instance.OnActionTileSelected -= OnActionTileSelected;
                ActionsManager.Instance.OnRotationAnimationStarted -= HideArrows;
                ActionsManager.Instance.OnMapChanged -= RefreshHover;
                ActionsManager.Instance.OnPlayerTurnEnded -= ClearArrows;
                ActionsManager.Instance.OnEnemyTurnStarted -= ClearArrows;
                ActionsManager.Instance.OnCombatWon -= ClearArrows;
                ActionsManager.Instance.OnCombatLost -= ClearArrows;
            }

            UnsubscribeCursorHover();
            ClearArrows();
        }

        private void LateUpdate()
        {
            if (!_cursorSubscribed)
                SubscribeCursorHover();

            CharacterController selectedCharacter = CombatManager.Instance != null ? CombatManager.SelectedCharacter : null;

            if (selectedCharacter == null || !CombatManager.HasCombatStarted || CombatManager.IsActionInProgress || CombatManager.CurrentTurnState != CombatTurnStateEnum.PlayerTurn)
            {
                if (_activeArrowCount > 0)
                    HideArrows();

                _currentHoveredTile = null;
                _lastActionIndex = -1;
                return;
            }

            if (selectedCharacter.SelectedActionIndex != _lastActionIndex)
            {
                _lastActionIndex = selectedCharacter.SelectedActionIndex;
                if (_hasHoveredPos)
                    RefreshHover();
            }

            if (_activeArrowCount > 0)
            {
                if (_currentHoveredTile == null || !_currentHoveredTile.gameObject.activeInHierarchy || !_currentHoveredTile.CanBeSelected)
                {
                    _currentHoveredTile = null;
                    HideArrows();
                }
            }
        }

        private void SubscribeCursorHover()
        {
            if (_cursorSubscribed) return;

            if (CursorInput.Instance != null && CursorInput.Actions != null && CursorInput.Actions.HoverTarget != null)
            {
                CursorInput.Actions.HoverTarget.OnUpdate(OnCursorTargetChanged);
                _cursorSubscribed = true;
            }
        }

        private void UnsubscribeCursorHover()
        {
            if (!_cursorSubscribed) return;

            if (CursorInput.Instance != null && CursorInput.Actions != null && CursorInput.Actions.HoverTarget != null)
            {
                CursorInput.Actions.HoverTarget.Remove.OnUpdate(OnCursorTargetChanged);
            }

            _cursorSubscribed = false;
        }

        private void OnCursorTargetChanged(GameObject target)
        {
            if (target == null)
            {
                ClearArrows();
                return;
            }

            bool isBoardObject = target.GetComponentInParent<StageTile>() != null
                || target.GetComponentInParent<EntityController>() != null
                || target.GetComponentInParent<PreviewTile>() != null;

            if (!isBoardObject)
            {
                ClearArrows();
            }
        }

        private void OnCharacterSelected(CharacterController character)
        {
            _currentHoveredTile = null;
            _lastActionIndex = character != null ? character.SelectedActionIndex : -1;
            HideArrows();
        }

        private void OnActionTileSelected(PreviewTileInfo info)
        {
            ClearArrows();
        }

        private void OnEntityHovered(EntityController entity)
        {
            if (entity == null || entity.IsDefeated) return;
            OnTileHovered(entity.Position);
        }

        private void OnTileHovered(Vector2Int hoveredPosition)
        {
            if (MapManager.Instance == null || MapManager.Map == null) return;

            _lastHoveredPos = hoveredPosition.ClampMap();
            _hasHoveredPos = true;

            UpdatePreview(_lastHoveredPos);
        }

        private void RefreshHover()
        {
            if (!_hasHoveredPos)
            {
                HideArrows();
                return;
            }

            UpdatePreview(_lastHoveredPos);
        }

        private void UpdatePreview(Vector2Int tilePosition)
        {
            if (_arrowPrefab == null || CombatManager.Instance == null || !CombatManager.HasCombatStarted || CombatManager.IsActionInProgress || CombatManager.CurrentTurnState != CombatTurnStateEnum.PlayerTurn)
            {
                _currentHoveredTile = null;
                HideArrows();
                return;
            }

            CharacterController selectedCharacter = CombatManager.SelectedCharacter;
            if (selectedCharacter == null)
            {
                _currentHoveredTile = null;
                HideArrows();
                return;
            }

            int actionIndex = selectedCharacter.SelectedActionIndex;
            if (actionIndex < 0 || actionIndex >= selectedCharacter.Actions.Count)
            {
                _currentHoveredTile = null;
                HideArrows();
                return;
            }

            ActionPreviewTile previewTile = GetPreviewTileAt(tilePosition);
            if (previewTile == null || previewTile.Info == null)
            {
                _currentHoveredTile = null;
                HideArrows();
                return;
            }

            _currentHoveredTile = previewTile;
            _lastActionIndex = actionIndex;

            CombatAction selectedAction = selectedCharacter.Actions[actionIndex];
            _simulator.BuildPreviewChains(selectedCharacter, selectedAction, previewTile.Info, _styleSettings, _activeChains);

            RenderChains(_activeChains);
        }

        private static ActionPreviewTile GetPreviewTileAt(Vector2Int position)
        {
            ActionPreviewTile[] activeTiles = FindObjectsByType<ActionPreviewTile>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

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

        private MovementArrowRenderer GetArrow(int index)
        {
            while (_arrowPool.Count <= index)
            {
                MovementArrowRenderer instance = Instantiate(_arrowPrefab, _arrowsContainer);
                instance.Hide();
                _arrowPool.Add(instance);
            }

            return _arrowPool[index];
        }

        private void RenderChains(List<MovementArrowChain> chains)
        {
            int count = chains.Count;

            for (int i = 0; i < count; i++)
            {
                MovementArrowRenderer arrow = GetArrow(i);
                arrow.RenderChain(chains[i], _styleSettings.MinSamplesPerSegment, _styleSettings.MaxSamplesPerSegment, _styleSettings.SamplesPerMeter);
            }

            for (int i = count; i < _arrowPool.Count; i++)
            {
                _arrowPool[i].Hide();
            }

            _activeArrowCount = count;
        }

        private void HideArrows()
        {
            for (int i = 0; i < _arrowPool.Count; i++)
            {
                if (_arrowPool[i] != null)
                    _arrowPool[i].Hide();
            }

            _activeArrowCount = 0;
        }

        private void ClearArrows()
        {
            _hasHoveredPos = false;
            _currentHoveredTile = null;
            HideArrows();
        }
    }
}
