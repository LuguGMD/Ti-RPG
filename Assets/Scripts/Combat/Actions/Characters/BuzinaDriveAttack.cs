
using RPG.Combat.Actions.Effects;
using RPG.Combat.Grid;
using RPG.Combat.Preview;
using RPG.Extensions;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FMODUnity;
using RPG.Audio;

namespace RPG.Combat.Actions
{
    [System.Serializable]
    public class BuzinaDriveAttack : CombatAction
    {
        private const float shakeCameraForce = 0.15f;
        private const float shakeCameraForceMovement = 0.05f;
        private const float shakeCameraForceMax = 0.35f;

        [SerializeField] private float _baseDamage = 2;
        [SerializeField] private float _movementDamage = 2;
        [SerializeField] private EventReference _honkSound;
        [SerializeField] private EventReference _motorSound;

        public override void Init(StageEntityController user)
        {
            _user = user;
        }

        public override IEnumerator Execute(PreviewTileInfo selectedPreviewTile)
        {
            PreviewTileInfo root = PreviewTileInfo.GetRoot(selectedPreviewTile);
            bool didHit = false;

            Vector2Int startPos = _user.Position;

            Vector2Int targetTile = _user.Position + root.Direction.ToVector2Int();
            Vector3 targetPos = MapManager.Instance.GetWorldPosition(targetTile);
            _user.transform.LookAt(targetPos);

            AudioManager.Instance.PlayOneShot(_honkSound);
            yield return new WaitForSeconds(1.09f / CombatManager.CombatSpeed);

            do
            {
                AudioManager.Instance.PlayOneShot(_motorSound);
                yield return _user.Movement.Move(new Movement(root.Direction, true), 1);

                if (root == selectedPreviewTile) break;

                root = root.Child;
            } while (root != null);

            int movedDistance =
                Mathf.Abs(startPos.x - _user.Position.x) +
                Mathf.Abs(startPos.y - _user.Position.y);

            float force = shakeCameraForce + (shakeCameraForceMovement * movedDistance);

            CombatManager.Instance.CameraShake(Mathf.Min(force, shakeCameraForceMax));

            _effects[0].Commands.Add(new DamageEffect(_baseDamage + (_movementDamage * movedDistance)));
            _effects[1].Commands.Add(new DamageEffect(_baseDamage + (_movementDamage * movedDistance)));

            foreach (Effect effect in _effects)
            {
                if (effect.Execute(_user))
                {
                    didHit = true;
                }
            }

            _effects[0].Commands.RemoveAt(_effects[0].Commands.Count - 1);
            _effects[1].Commands.RemoveAt(_effects[1].Commands.Count - 1);

            if (didHit)
            {
                CombatManager.Instance.HealCharge(_user, (_user.Info as CharacterScriptable).HealAmount);
            }
        }

        private Effect CreatePreviewEffect(int movementDistance)
        {
            Effect previewEffect = Effect.Clone(_effects[0]);
            previewEffect.Area[0] = Vector2Int.zero;

            float predictedDamage = _baseDamage + (_movementDamage * movementDistance);

            previewEffect.Commands.Add(new DamageEffect(predictedDamage));

            return previewEffect;
        }

        public override List<PreviewTileInfo> Preview()
        {
            PreviewTileInfo up;
            PreviewTileInfo down;
            PreviewTileInfo right;
            PreviewTileInfo left;

            List<PreviewTileInfo> firstSteps = new List<PreviewTileInfo>();

            up = new PreviewTileInfo(Vector2Int.up, Grid.DirectionEnum.Up, false, false);
            up.Effects.Add(CreatePreviewEffect(0));

            PreviewTileInfo child = up.CreateChild(Vector2Int.up, Grid.DirectionEnum.Up, false, false);
            child.Effects.Add(CreatePreviewEffect(1));

            child = child.CreateChild(Vector2Int.up, Grid.DirectionEnum.Up, false, false);
            child.Effects.Add(CreatePreviewEffect(2));

            child = child.CreateChild(Vector2Int.up, Grid.DirectionEnum.Up, false, false);
            child.Effects.Add(CreatePreviewEffect(3));


            down = new PreviewTileInfo(Vector2Int.down, Grid.DirectionEnum.Down, false, false);
            down.Effects.Add(CreatePreviewEffect(0));

            child = down.CreateChild(Vector2Int.down, Grid.DirectionEnum.Down, false, false);
            child.Effects.Add(CreatePreviewEffect(1));

            child = child.CreateChild(Vector2Int.down, Grid.DirectionEnum.Down, false, false);
            child.Effects.Add(CreatePreviewEffect(2));

            child = child.CreateChild(Vector2Int.down, Grid.DirectionEnum.Down, false, false);
            child.Effects.Add(CreatePreviewEffect(3));


            right = new PreviewTileInfo(Vector2Int.right, Grid.DirectionEnum.Right, false, false);
            right.Effects.Add(CreatePreviewEffect(0));

            child = right.CreateChild(Vector2Int.right, Grid.DirectionEnum.Right, false, false);
            child.Effects.Add(CreatePreviewEffect(1));

            child = child.CreateChild(Vector2Int.right, Grid.DirectionEnum.Right, false, false);
            child.Effects.Add(CreatePreviewEffect(2));

            child = child.CreateChild(Vector2Int.right, Grid.DirectionEnum.Right, false, false);
            child.Effects.Add(CreatePreviewEffect(3));


            left = new PreviewTileInfo(Vector2Int.left, Grid.DirectionEnum.Left, false, false);
            left.Effects.Add(CreatePreviewEffect(0));

            child = left.CreateChild(Vector2Int.left, Grid.DirectionEnum.Left, false, false);
            child.Effects.Add(CreatePreviewEffect(1));

            child = child.CreateChild(Vector2Int.left, Grid.DirectionEnum.Left, false, false);
            child.Effects.Add(CreatePreviewEffect(2));

            child = child.CreateChild(Vector2Int.left, Grid.DirectionEnum.Left, false, false);
            child.Effects.Add(CreatePreviewEffect(3));


            firstSteps.Add(up);
            firstSteps.Add(down);
            firstSteps.Add(right);
            firstSteps.Add(left);

            return firstSteps;
        }
    }
}
