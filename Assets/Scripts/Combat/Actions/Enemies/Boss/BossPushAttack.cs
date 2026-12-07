using RPG.Combat.Actions.Effects;
using RPG.Combat.Grid;
using RPG.Combat.Preview;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RPG.Combat.Actions
{
    [System.Serializable]
    public class BossPushAttack : BossCombatAction
    {
        private PushEffect _pushEffect;

        public override void Init(StageEntityController user)
        {
            _user = user;

            _pushEffect = new PushEffect(Grid.DirectionEnum.Down, 1, false);
            Effect effect = new Effect();
            effect.Commands.Add(_pushEffect);
            for (int j = 1; j < Map.Rows; j++)
            {
                for (int i = 0; i < 12; i++)
                {
                    effect.Area.Add(Vector2Int.right * i + Vector2Int.up * j);
                }
            }
            effect.TargetList.Add(TeamEnum.Enemies);
            _effects.Add(effect);

        }

        public override IEnumerator Execute(PreviewTileInfo selectedPreviewTile)
        {
            yield return new WaitForSeconds(2.9f / CombatManager.CombatSpeed);
            _effects[0].Execute(_user);
            yield return new WaitForSeconds(1.2f / CombatManager.CombatSpeed);

            _lastTurnUsed = CombatManager.TurnCount;
        }

        public override List<PreviewTileInfo> Preview()
        {
            List<PreviewTileInfo> previewTilesInfo = new List<PreviewTileInfo>();
            return previewTilesInfo;
        }

        public override bool CheckRequirements()
        {
            if(CombatManager.RemainingEnemies.Count <= 1)
            {
                return false;
            }

            return base.CheckRequirements();
        }
    }
}
