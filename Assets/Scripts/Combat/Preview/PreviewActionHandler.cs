
using RPG.Combat.Actions;
using RPG.Combat.Actions.Effects;
using RPG.Combat.Grid;
using RPG.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UIElements;

namespace RPG.Combat.Preview
{
    [RequireComponent(typeof(StageEntityController))]
    public class PreviewActionHandler : MonoBehaviour
    {
        protected StageEntityController _stageEntityController;

        protected CombatAction _actionToPreview;

        protected List<PreviewTileInfo> _previewTileInfos = new List<PreviewTileInfo>();
        protected List<ActionPreviewTile> _activePreviewTiles = new List<ActionPreviewTile>();
        protected List<int> _activePreviewMaterial = new List<int>();

        private bool _isPreviewing = false;

        protected void Awake()
        {
            _stageEntityController = GetComponent<StageEntityController>();
        }

        protected void OnEnable()
        {
            ActionsManager.Instance.OnMapChanged += UpdatePreview;
        }

        protected void OnDisable()
        {
            ActionsManager.Instance.OnMapChanged -= UpdatePreview;
        }

        public void ChangeActionToPreview(CombatAction actionToPreview)
        {
            _actionToPreview = actionToPreview;

            _previewTileInfos = _actionToPreview.Preview();

            //TO DO remover depois
            if (_isPreviewing)
                ShowPreview();
        }

        public virtual void ShowPreview()
        {
            HidePreview();

            _isPreviewing = true;

            for (int i = 0; i < _previewTileInfos.Count; i++)
            {
                PreviewTileInfo currentPreviewTileInfo = _previewTileInfos[i];
                Vector2Int position = _stageEntityController.Position;
                bool doCancelPattern = false;
                ActionPreviewTile lastPreviewTile = null;
                do
                {
                    position += currentPreviewTileInfo.RelativePosition;
                    StageEntityController stageEntityTarget = MapManager.Map.GetTile(position)?.TileObject?.Entity;

                    if (IsPositionValid(currentPreviewTileInfo, position, out doCancelPattern))
                    {
                        AddPreviewTile(currentPreviewTileInfo, position, ref lastPreviewTile);
                    }
                    else if (!_actionToPreview.LastTileNeedsToBeEmpty)
                    {
                        if (stageEntityTarget != null && _actionToPreview.Effects[0].TargetList.Contains(stageEntityTarget.Info.Team))
                        {
                            AddPreviewTile(currentPreviewTileInfo, position, ref lastPreviewTile);
                        }
                        doCancelPattern = true;
                    }
                    else if (currentPreviewTileInfo.AlwaysShowEffect)
                    {
                        AddPreviewTile(currentPreviewTileInfo, position, ref lastPreviewTile, false);
                    }

                    currentPreviewTileInfo = currentPreviewTileInfo.Child;
                } while (currentPreviewTileInfo != null && !doCancelPattern);
            }
        }

        private bool IsPositionValid(PreviewTileInfo previewTileInfo, Vector2Int position, out bool doCancelPattern)
        {
            doCancelPattern = false;
            if (position.y >= Map.Rows) return false;

            Tile tile = MapManager.Map.GetTile(position);

            if (tile.Position != Map.CENTER_POS && tile.IsOccupied)
            {
                if (tile.TileObject.TryGetComponent<StageEntityController>(out StageEntityController stageEntity))
                {
                    doCancelPattern = previewTileInfo.NeedsToBeEmpty;
                    //TO DO adicionar mais condições em relação ao ataque selecionado
                    return false;
                }
            }

            return true;
        }

        public void HidePreview()
        {
            _isPreviewing = false;

            for (int i = 0; i < _activePreviewTiles.Count; i++)
            {
                PreviewTilesPool.Pool.Release(_activePreviewTiles[i]);
            }
            _activePreviewTiles.Clear();

            for (int i = 0; i < _activePreviewMaterial.Count; i++)
            {
                ActionPreviewMaterial previewMaterial = MapManager.StageCenterLights;
                previewMaterial.StopPreview(_activePreviewMaterial[i]);
            }
            _activePreviewMaterial.Clear();
        }

        protected virtual void AddPreviewTile(PreviewTileInfo previewTileInfo, Vector2Int position, ref ActionPreviewTile lastPreviewTile, bool canBeSelected = true)
        {
            if (position.y < Map.CENTER_POS.y || position.y >= Map.Rows)
            {
                return;
            }

            if (position.y == Map.CENTER_POS.y)
            {
                bool isDamageOnCircus = previewTileInfo.Effects.Any((effect) =>
                    effect.Commands.Any(command => command is DamageEffect)
                    && effect.TargetList.Contains(TeamEnum.Circus)
                );
                if (isDamageOnCircus)
                {
                    if (position.x >= Map.Columns)
                    {
                        Debug.LogError(
                            $"{gameObject.name}: Tentativa de acesso a uma luz do apresentador fora dos índices {position.x}.\n" +
                            $"Confira se o {MapManager.Instance.name} possui todas as referências na lista."
                        );
                        return;
                    }
                    ActionPreviewMaterial previewMaterial = MapManager.StageCenterLights;
                    int invertedIndex = (Map.Columns - position.x) % Map.Columns;
                    previewMaterial.StartPreview(invertedIndex);
                    _activePreviewMaterial.Add(invertedIndex);
                }
            }
            else
            {
                PreviewTilesPool.Pool.Get(out ActionPreviewTile previewTile);
                previewTile.SetInfo(previewTileInfo);
                previewTile.SetUser(_stageEntityController);
                previewTile.SetCanBeSelected(canBeSelected);
                previewTile.SetPosition(position);
                previewTile.SetMeshes(CombatManager.CharacterPreviewGroups.Movement);
                previewTile.SetColor(_stageEntityController.Info.EntityColor, _stageEntityController.Info.EntityColorHDR, _stageEntityController.Info.EntitySecondaryColor);

                if (!canBeSelected)
                {
                    previewTile.HideMeshes();
                }

                if (lastPreviewTile != null)
                {
                    previewTile.SetParent(lastPreviewTile);
                }

                lastPreviewTile = previewTile;
                _activePreviewTiles.Add(previewTile);
            }
        }

        private void UpdatePreview()
        {
            if (_isPreviewing)
            {
                ShowPreview();
            }
        }
    }
}
