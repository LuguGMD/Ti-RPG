using RPG.Combat.Actions.Effects;
using RPG.Combat.Grid;
using RPG.Combat.Preview;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RPG.Combat.Actions
{
    [System.Serializable]
    public class CharacterDirectionalPunch : CombatAction
    {
        [SerializeField] private float _damage = 2;
        [SerializeField] private int _pushAmount = 1;

        [SerializeField] private float _windUpTime = 0f;
        [SerializeField] private float _moveTime = 0.3f;
        [SerializeField] private float _hitDelay = 0f;

        public override void Init(StageEntityController user)
        {
            _user = user;
            _effects[0].Commands.Add(new DamageEffect(_damage));
            _effects[0].Commands.Add(new PushEffect(Grid.DirectionEnum.Up, _pushAmount));

            if(_effects.Count > 1)
            {
                _effects[1].Commands.Add(new DamageEffect(_damage));
            }
        }

        public override IEnumerator Execute(PreviewTileInfo selectedPreviewTile)
        {
            PreviewTileInfo root = PreviewTileInfo.GetRoot(selectedPreviewTile);
            bool didHit = false;

            do
            {
                _user.TileObject.SetDirection(root.Direction);

                Vector2Int targetTile = _user.Position + selectedPreviewTile.RelativePosition;
                Vector3 targetPos = MapManager.Instance.GetWorldPosition(targetTile);
                targetPos.y = _user.transform.position.y;

                _user.transform.LookAt(targetPos);

                if (_windUpTime > 0f)
                    yield return new WaitForSeconds(_windUpTime / CombatManager.CombatSpeed);


                float hitDelay = Mathf.Clamp(_hitDelay, 0f, _moveTime * 0.95f);
                if (hitDelay > 0f)
                    yield return new WaitForSeconds(hitDelay / CombatManager.CombatSpeed);

                foreach(Effect effect in _effects)
                {
                    if (effect.Execute(_user))
                    {
                        didHit = true;
                    }
                }

                bool moveDone = false;

                _user.StartCoroutine(MoveRoutine(root.Direction, () => moveDone = true));

                yield return new WaitUntil(() => moveDone);
                root = root.Child;
            } while (root != null);

            if (didHit)
            {
                CombatManager.Instance.HealCharge(_user, (_user.Info as CharacterScriptable).HealAmount);
            }
        }

        private IEnumerator MoveRoutine(Grid.DirectionEnum direction, System.Action onDone)
        {
            yield return _user.Movement.Move(new Movement(direction, true), 1, _moveTime);
            onDone();
        }

        public override List<PreviewTileInfo> Preview()
        {
            PreviewTileInfo up;
            PreviewTileInfo down;
            PreviewTileInfo right;
            PreviewTileInfo left;

            List<PreviewTileInfo> firstSteps = new List<PreviewTileInfo>();

            Effect previewEffect = Effect.Clone(_effects[0]);
            previewEffect.Area[0] = Vector2Int.zero;

            up = new PreviewTileInfo(Vector2Int.up, Grid.DirectionEnum.Up, false);
            up.Effects.Add(previewEffect);

            down = new PreviewTileInfo(Vector2Int.down, Grid.DirectionEnum.Down, false);
            down.Effects.Add(previewEffect);


            right = new PreviewTileInfo(Vector2Int.right, Grid.DirectionEnum.Right, false);
            right.Effects.Add(previewEffect);


            left = new PreviewTileInfo(Vector2Int.left, Grid.DirectionEnum.Left, false);
            left.Effects.Add(previewEffect);

            firstSteps.Add(up);
            firstSteps.Add(down);
            firstSteps.Add(right);
            firstSteps.Add(left);

            return firstSteps;
        }
    }
}
