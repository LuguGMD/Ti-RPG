
using RPG.Combat.Actions;
using RPG.Combat.Grid;
using RPG.Combat.Preview;
using RPG.Combat.UI;
using RPG.Management.Progression;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RPG.Combat
{
    [RequireComponent(typeof(EnemyHealthBar))]
    public class EnemyController : StageEntityController
    {
        private const float shakeCameraDamage = 0.12f;

        protected EnemyScriptable _enemyInfo;

        private EnemyHealthBar _healthBar;
        private float _health;
        protected PreviewTileInfo _preparedAction;
        protected List<ActionTargetInfo> _actionTargets;

        public List<ActionTargetInfo> ActionTargets { get { return _actionTargets; } }

        // NOVO: permite consultar a vida do inimigo.
        public float CurrentHealth => _health;
        public float MaxHealth => _enemyInfo.Health;

        public override EntityScriptable GetEntityInfo()
        {
            return _info;
        }

        protected new void Start()
        {
            base.Start();
            Initialize();
        }

        private void Initialize()
        {
            _enemyInfo = (EnemyScriptable)_info;
            _health = _enemyInfo.Health;

            _healthBar = GetComponent<EnemyHealthBar>();

            UpdateHealthBar();
        }

        public override void TakeDamage(float damage)
        {
            if (_tileObject.CurrentTile.TileUpgrade == UpgradeConstants.UpgradeKey.TileDamageIncrease1 ||
            _tileObject.CurrentTile.TileUpgrade == UpgradeConstants.UpgradeKey.TileDamageIncrease1) damage *= 1.5f;

            if (_tileObject.CurrentTile.TileUpgrade == UpgradeConstants.UpgradeKey.TileDamageReduction1 ||
            _tileObject.CurrentTile.TileUpgrade == UpgradeConstants.UpgradeKey.TileDamageReduction1) damage /= 1.5f;

            float previousHealth = _health;
            _health -= damage;

            CombatManager.Instance.CameraShake(shakeCameraDamage);

            UpdateHealthBar();
            base.TakeDamage(damage);
            ActionsManager.Instance.OnEnemyDamageTaken?.Invoke(this, _health - previousHealth);
        }

        public override void Heal(float heal)
        {
            _health += heal;
            _health = Mathf.Clamp(_health, 0, _enemyInfo.Health);

            UpdateHealthBar();
        }

        private void UpdateHealthBar()
        {
            _healthBar.UpdateHealth(_health / _enemyInfo.Health);
        }

        protected override void CheckDefeated()
        {
            if (_health <= 0)
            {
                Defeated();
            }
        }

        protected override void Defeated()
        {
            base.Defeated();

            _preview.HidePreview();

            ActionsManager.Instance.OnEnemyDefeated?.Invoke(this);
            CombatManager.Instance.RemoveEnemy(this);
            _tileObject.CurrentTile.SetTileObject(null);
            //TO DO esperar fim animação de morte
            Destroy(gameObject);
        }

        public IEnumerator UsePreparedAction()
        {
            if (_selectedActionIndex == -1)
            {
                yield break;
            }

            //TO DO guardar acao preparada e usar aqui
            ActionsManager.Instance.OnEnemyActionUsed?.Invoke(this);
            yield return UseSelectedAction(_preparedAction);
            _actionTargets = null;
        }

        public virtual void PrepareAction()
        {

        }

        protected virtual List<ActionTargetInfo> GetActionTargets()
        {
            List<ActionTargetInfo> targets = new List<ActionTargetInfo>();
            return targets;
        }

        public void CalculateActionTargets()
        {
            _actionTargets = GetActionTargets();
        }

        protected override void OnHoverStart()
        {
            base.OnHoverStart();
            _preview.ShowPreview();
        }

        protected override void OnHoverEnd()
        {
            if (!_isHovered)
                HidePreview();
        }

        protected override void OnSelected()
        {
            base.OnSelected();

            if (_isHovered)
            {
                _isHovered = false;
                ActionsManager.Instance.OnPreviewTileSelected?.Invoke(Position);
            }
        }

        protected override void CheckHovered(Vector2Int hoveredPositon)
        {
            base.CheckHovered(hoveredPositon);
            if (_isHovered)
            {
                _preview.ShowPreview();
            }
            else
            {
                HidePreview();
            }
        }

        private void HidePreview()
        {
            if (Position.y != 0)
                _preview.HidePreview();
        }
    }
}
