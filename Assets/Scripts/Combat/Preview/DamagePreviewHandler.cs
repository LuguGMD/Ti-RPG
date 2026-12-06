
using RPG.Combat;
using RPG.Combat.Actions;
using RPG.Combat.Grid;
using RPG.Combat.UI;
using UnityEngine;

namespace RPG.Combat.Preview
{
    public class DamagePreviewHandler : MonoBehaviour
    {
        private ActionPreviewTile _parentTile;
        private ActionPreviewTile _actionTile;

        private EnemyHealthBar _previewedHealthBar;

        [SerializeField] private SpriteRenderer _effectSprite;
        [SerializeField] private SpriteRenderer _effectOutlineSprite;

        public void Init(ActionPreviewTile parentTile, ActionPreviewTile actionTile)
        {
            HideDamagePreview();

            _effectSprite.color = parentTile.Color;
            _effectOutlineSprite.color = parentTile.SecondaryColor;

            _parentTile = parentTile;
            _actionTile = actionTile;

            bool isHittingTarget = IsHittingTarget();

            _effectSprite.enabled = isHittingTarget;

            if (isHittingTarget)
            {
                ShowPredictedDamage();
            }
        }

        private bool IsHittingTarget()
        {
            if (_parentTile.Info == null) return false;

            Tile tile = MapManager.Map.GetTile(_actionTile.TilePosition);

            if (tile == null || !tile.IsOccupied) return false;

            foreach (Effect effect in _parentTile.Info.Effects)
            {
                foreach (TeamEnum target in effect.TargetList)
                {
                    if (tile.TileObject.Entity.Info.Team == target)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void ShowPredictedDamage()
        {
            StageEntityController user = _parentTile.User;

            if (user == null || _parentTile.Info == null) return;

            Tile tile = MapManager.Map.GetTile(_actionTile.TilePosition);

            if (tile == null || !tile.IsOccupied) return;

            StageEntityController target = tile.TileObject.Entity;

            if (target == null) return;

            EnemyHealthBar healthBar = target.GetComponent<EnemyHealthBar>();
            EnemyController enemy = target.GetComponent<EnemyController>();

            if (healthBar == null || enemy == null) return;

            float totalDamage = 0f;

            foreach (Effect effect in _parentTile.Info.Effects)
            {
                totalDamage += effect.GetPreviewDamage(
                    user,
                    target,
                    _parentTile.TilePosition,
                    _parentTile.Info.Direction
                );
            }

            if (totalDamage <= 0f) return;

            float predictedHealth = Mathf.Clamp01(
                (enemy.CurrentHealth - totalDamage) / enemy.MaxHealth
            );

            _previewedHealthBar = healthBar;
            _previewedHealthBar.ShowDamagePreview(predictedHealth);
        }

        public void HideDamagePreview()
        {
            if (_previewedHealthBar != null)
            {
                _previewedHealthBar.HideDamagePreview();
                _previewedHealthBar = null;
            }
        }

        private void OnDisable()
        {
            HideDamagePreview();
        }
    }
}
