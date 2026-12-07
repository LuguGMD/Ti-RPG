using RPG.Combat.Actions;
using RPG.Combat.Actions.Effects;
using RPG.Combat.Grid;
using RPG.Extensions;
using RPG.Management.Progression;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPG.Combat.Preview
{
    [Serializable]
    public class MovementArrowStyleSettings
    {
        [Header("Parabola")]
        public float GroundOffset = 0.25f;
        public float BaseArcHeight = 0.9f;
        public float ArcHeightPerMeter = 0.18f;
        public float MaxArcHeight = 4.2f;
        public float CurvedPathMaxArcHeight = 1.35f;
        public float PushArcHeight = 0.8f;
        public float MinArcLength = 1.45f;
        [Range(0.45f, 0.85f)] public float BlockedImpactFraction = 0.65f;
        public float PushStartOffset = 0.22f;

        [Header("Resolution")]
        public int MinSamplesPerSegment = 24;
        public int MaxSamplesPerSegment = 96;
        public float SamplesPerMeter = 8f;

        [Header("Character Arrow")]
        public float PrimaryWidth = 0.85f;
        [Range(0f, 0.5f)] public float PrimaryBodyWhiten = 0.1f;
        [Range(0f, 0.8f)] public float PrimaryHeadOutlineDarken = 0.42f;
        [Range(0f, 0.85f)] public float PrimaryTailOutlineDarken = 0.58f;

        [Header("Push Arrow")]
        public float SecondaryWidth = 0.7f;
        public Color PushBodyColor = new Color(1f, 0.26f, 0.34f, 1f);
        public Color PushHeadOutlineColor = new Color(0.55f, 0.04f, 0.12f, 1f);
        public Color PushTailOutlineColor = new Color(0.35f, 0.02f, 0.08f, 1f);

        [Header("Blocked Push Arrow")]
        public Color BlockedPushBodyColor = new Color(0.35f, 0.62f, 1f, 1f);
        public Color BlockedPushHeadOutlineColor = new Color(0.12f, 0.26f, 0.62f, 1f);
        public Color BlockedPushTailOutlineColor = new Color(0.07f, 0.16f, 0.42f, 1f);
    }

    public class MovementArrowSimulator
    {
        private List<PreviewTileInfo> _stepChain = new List<PreviewTileInfo>();
        private List<Vector3> _segmentPoints = new List<Vector3>();
        private HashSet<Vector2Int> _vacatedTiles = new HashSet<Vector2Int>();
        private HashSet<Vector2Int> _occupiedTiles = new HashSet<Vector2Int>();
        private List<Vector2Int> _checkedTiles = new List<Vector2Int>();
        private List<MovementArrowChain> _chainPool = new List<MovementArrowChain>();
        private int _chainPoolIndex = 0;

        public void BuildPreviewChains(CharacterController character, CombatAction action, PreviewTileInfo selectedTileInfo, MovementArrowStyleSettings settings, List<MovementArrowChain> outputChains)
        {
            outputChains.Clear();
            _chainPoolIndex = 0;

            if (character == null || action == null || selectedTileInfo == null || MapManager.Instance == null || MapManager.Map == null)
                return;

            BuildStepChain(selectedTileInfo);
            if (_stepChain.Count == 0) return;

            _vacatedTiles.Clear();
            _occupiedTiles.Clear();
            _segmentPoints.Clear();

            MovementArrowChain primaryChain = CreatePrimaryChain(character, settings);

            Vector2Int startPos = character.Position;
            Vector2Int currentPos = startPos;

            _segmentPoints.Add(GetWorldPosition(startPos, settings.GroundOffset));

            bool effectsBeforeMove = action is CharacterDirectionalPunch || action is DonLiponWeightAttack;
            bool effectsOnlyAtEnd = action is BuzinaDriveAttack;
            bool stoppedEarly = false;

            int stepCount = _stepChain.Count;

            for (int i = 0; i < stepCount; i++)
            {
                PreviewTileInfo node = _stepChain[i];
                bool isLastStep = i == stepCount - 1;
                DirectionEnum stepDir = node.Direction != DirectionEnum.None ? node.Direction : node.RelativePosition.ToDirection();

                if (effectsBeforeMove)
                {
                    SimulatePushEffects(character, action.Effects, currentPos, stepDir, settings, outputChains);
                }

                Vector2Int prevPos = currentPos;
                Vector2Int nextPos = (currentPos + node.RelativePosition).ClampMap();

                if (CanEnterTile(character, action, node, nextPos, isLastStep))
                {
                    AddIntermediateRingPoints(action, prevPos, node.RelativePosition, settings.GroundOffset);

                    currentPos = nextPos;
                    Vector3 stepWorldPos = GetWorldPosition(currentPos, settings.GroundOffset);
                    _segmentPoints.Add(stepWorldPos);

                    if (!isLastStep && (selectedTileInfo.DoShowParent || node.AlwaysShowEffect))
                    {
                        FlushPrimarySegment(primaryChain, settings, false);
                        _segmentPoints.Clear();
                        _segmentPoints.Add(stepWorldPos);
                    }
                }
                else
                {
                    stoppedEarly = true;
                    Vector3 lastWorld = _segmentPoints[_segmentPoints.Count - 1];
                    Vector3 targetWorld = GetWorldPosition(nextPos, settings.GroundOffset);
                    _segmentPoints.Add(Vector3.Lerp(lastWorld, targetWorld, settings.BlockedImpactFraction));
                    break;
                }

                if (!effectsBeforeMove && (!effectsOnlyAtEnd || isLastStep))
                {
                    DirectionEnum facing = action is AnikaJumpAttack ? DirectionEnum.Up : stepDir;
                    SimulatePushEffects(character, action.Effects, currentPos, facing, settings, outputChains);
                }
            }

            if (!effectsBeforeMove && effectsOnlyAtEnd && stoppedEarly)
            {
                PreviewTileInfo lastNode = _stepChain[_stepChain.Count - 1];
                DirectionEnum lastDir = lastNode.Direction != DirectionEnum.None ? lastNode.Direction : lastNode.RelativePosition.ToDirection();
                SimulatePushEffects(character, action.Effects, currentPos, lastDir, settings, outputChains);
            }

            if (_segmentPoints.Count >= 2)
            {
                FlushPrimarySegment(primaryChain, settings, true);
            }

            if (primaryChain.Segments.Count > 0)
            {
                outputChains.Insert(0, primaryChain);
            }
        }

        private MovementArrowChain GetChain()
        {
            if (_chainPoolIndex < _chainPool.Count)
            {
                MovementArrowChain chain = _chainPool[_chainPoolIndex++];
                chain.Clear();
                return chain;
            }

            MovementArrowChain newChain = new MovementArrowChain();
            _chainPool.Add(newChain);
            _chainPoolIndex++;
            return newChain;
        }

        private void AddIntermediateRingPoints(CombatAction action, Vector2Int fromPos, Vector2Int relativeMove, float groundOffset)
        {
            if (action is AnikaJumpAttack) return;

            int absDeltaX = Mathf.Abs(relativeMove.x);
            if (relativeMove.y == 0 && absDeltaX > 1 && absDeltaX < Map.Columns / 2)
            {
                int sign = relativeMove.x > 0 ? 1 : -1;
                for (int s = 1; s < absDeltaX; s++)
                {
                    Vector2Int midTile = new Vector2Int(fromPos.x + s * sign, fromPos.y).ClampMap();
                    _segmentPoints.Add(GetWorldPosition(midTile, groundOffset));
                }
            }
        }

        private void FlushPrimarySegment(MovementArrowChain primaryChain, MovementArrowStyleSettings settings, bool isLast)
        {
            if (_segmentPoints.Count < 2) return;

            ParabolaSegment segment = primaryChain.AddSegment();
            segment.SetPoints(_segmentPoints, 0f);

            float groundLength = segment.EstimateGroundLength();
            float maxHeight = segment.IsMultiTileCurve ? settings.CurvedPathMaxArcHeight : settings.MaxArcHeight;
            float heightScale = segment.IsMultiTileCurve ? settings.ArcHeightPerMeter * 0.35f : settings.ArcHeightPerMeter;
            float minLength = isLast ? settings.MinArcLength : 0.5f;

            segment.ArcHeight = GetArcHeight(segment, groundLength, settings.BaseArcHeight, heightScale, maxHeight, minLength);
        }

        private MovementArrowChain CreatePrimaryChain(CharacterController character, MovementArrowStyleSettings settings)
        {
            MovementArrowChain chain = GetChain();
            chain.WidthMultiplier = settings.PrimaryWidth;

            Color fillColor = Color.white;
            Color outlineColor = Color.white;

            if (character != null && character.Info != null)
            {
                fillColor = character.Info.EntitySecondaryColor;
                outlineColor = character.Info.EntityColor;
            }

            chain.BodyColor = Color.Lerp(fillColor, Color.white, settings.PrimaryBodyWhiten);
            chain.HeadOutlineColor = Color.Lerp(outlineColor, Color.black, settings.PrimaryHeadOutlineDarken);
            chain.TailOutlineColor = Color.Lerp(outlineColor, Color.black, settings.PrimaryTailOutlineDarken);

            return chain;
        }

        private void BuildStepChain(PreviewTileInfo target)
        {
            _stepChain.Clear();
            PreviewTileInfo current = target;
            int count = 0;

            while (current != null && count < 32)
            {
                _stepChain.Add(current);
                current = current.Parent;
                count++;
            }

            _stepChain.Reverse();
        }

        private bool CanEnterTile(CharacterController character, CombatAction action, PreviewTileInfo node, Vector2Int pos, bool isLastStep)
        {
            if (pos == Map.CENTER_POS || pos.y < 0 || pos.y >= Map.Rows - 1)
                return false;

            if (action is FolesbelaAcrobaticsAttack && !isLastStep && !node.NeedsToBeEmpty)
                return true;

            return !IsTileOccupied(pos, character);
        }

        private void SimulatePushEffects(CharacterController character, List<Effect> effects, Vector2Int originPos, DirectionEnum facingDir, MovementArrowStyleSettings settings, List<MovementArrowChain> outputChains)
        {
            if (effects == null || effects.Count == 0) return;

            for (int e = 0; e < effects.Count; e++)
            {
                Effect effect = effects[e];
                if (effect == null || effect.Commands == null || effect.Commands.Count == 0) continue;
                if (effect.DoNeedSpotlight && !character.TileObject.IsOnSpotlight) continue;
                if (!HasPushCommand(effect)) continue;

                _checkedTiles.Clear();

                for (int a = 0; a < effect.Area.Count; a++)
                {
                    Vector2Int offset = effect.IsRelativeToMovement ? effect.Area[a].RelativeTo(facingDir) : effect.Area[a];
                    Vector2Int checkPos = (originPos + offset).ClampMap();

                    if (_checkedTiles.Contains(checkPos)) continue;
                    _checkedTiles.Add(checkPos);

                    if (checkPos == Map.CENTER_POS || checkPos.y < 0 || checkPos.y >= Map.Rows) continue;
                    if (_vacatedTiles.Contains(checkPos)) continue;

                    Tile targetTile = MapManager.Map.GetTile(checkPos);
                    if (targetTile == null || !targetTile.IsOccupied || targetTile.TileObject == null) continue;

                    StageEntityController targetEntity = targetTile.TileObject.Entity;
                    if (targetEntity == null || !CombatManager.CanTarget(character.Info, targetEntity.GetEntityInfo(), effect)) continue;

                    SimulateEntityPush(character, effect.Commands, targetEntity, originPos, checkPos, facingDir, settings, outputChains);
                }
            }
        }

        private static bool HasPushCommand(Effect effect)
        {
            for (int i = 0; i < effect.Commands.Count; i++)
            {
                if (effect.Commands[i] is PushEffect || effect.Commands[i] is PushRelativeEffect)
                    return true;
            }
            return false;
        }

        private void SimulateEntityPush(CharacterController character, List<EffectCommand> commands, StageEntityController targetEntity, Vector2Int effectOriginPos, Vector2Int entityStartPos, DirectionEnum facingDir, MovementArrowStyleSettings settings, List<MovementArrowChain> outputChains)
        {
            Vector2Int currentPos = entityStartPos;

            for (int c = 0; c < commands.Count; c++)
            {
                EffectCommand command = commands[c];
                DirectionEnum pushDir = DirectionEnum.None;
                int pushAmount = 0;
                bool canGoToLastRow = false;
                bool checkCollision = false;

                if (command is PushEffect pushEffect)
                {
                    pushDir = pushEffect.IsPushDirectionRelative ? pushEffect.PushDirection.RelativeTo(facingDir) : pushEffect.PushDirection;
                    pushAmount = pushEffect.PushAmount;
                    canGoToLastRow = targetEntity.Movement != null && targetEntity.Movement.CanGoToLastRow;
                    checkCollision = true;
                }
                else if (command is PushRelativeEffect pushRelativeEffect)
                {
                    pushDir = (currentPos - effectOriginPos).ToDirection();
                    pushAmount = pushRelativeEffect.PushAmount;
                }
                else
                {
                    continue;
                }

                if (pushDir == DirectionEnum.None || pushAmount <= 0) continue;

                Vector2Int pushOrigin = currentPos;
                bool blockedByUpgrade = IsPushBlockedByTile(pushOrigin);

                if (!blockedByUpgrade)
                {
                    for (int step = 0; step < pushAmount; step++)
                    {
                        if (IsPushBlockedByTile(currentPos)) break;

                        Vector2Int nextPos = (currentPos + pushDir.ToVector2Int()).ClampMap();
                        int lastRow = canGoToLastRow ? Map.Rows : Map.Rows - 1;

                        if (nextPos == Map.CENTER_POS || nextPos.y < 0 || nextPos.y >= lastRow || IsTileOccupied(nextPos, character))
                            break;

                        currentPos = nextPos;
                    }
                }

                if (currentPos != pushOrigin)
                {
                    _vacatedTiles.Add(pushOrigin);
                    _occupiedTiles.Add(currentPos);

                    MovementArrowChain pushChain = CreatePushChain(pushOrigin, currentPos, false, settings);
                    if (pushChain != null) outputChains.Add(pushChain);
                }
                else if (checkCollision && !blockedByUpgrade)
                {
                    Vector2Int blockedPos = (pushOrigin + pushDir.ToVector2Int()).ClampMap();
                    if (blockedPos != Map.CENTER_POS && blockedPos.y >= 0 && blockedPos.y < Map.Rows && IsTileOccupied(blockedPos, character))
                    {
                        MovementArrowChain collisionChain = CreatePushChain(pushOrigin, blockedPos, true, settings);
                        if (collisionChain != null) outputChains.Add(collisionChain);
                    }
                }
            }
        }

        private static bool IsPushBlockedByTile(Vector2Int pos)
        {
            Tile tile = MapManager.Map.GetTile(pos);
            if (tile == null) return false;

            return tile.TileUpgrade == UpgradeConstants.UpgradeKey.TilePushBlock1
                || tile.TileUpgrade == UpgradeConstants.UpgradeKey.TilePushBlock2;
        }

        private bool IsTileOccupied(Vector2Int pos, CharacterController actingCharacter)
        {
            if (_occupiedTiles.Contains(pos)) return true;
            if (_vacatedTiles.Contains(pos)) return false;

            Tile tile = MapManager.Map.GetTile(pos);
            if (tile == null || !tile.IsOccupied || tile.TileObject == null) return false;
            if (actingCharacter != null && tile.TileObject == actingCharacter.TileObject) return false;

            return true;
        }

        private MovementArrowChain CreatePushChain(Vector2Int fromTile, Vector2Int toTile, bool isBlocked, MovementArrowStyleSettings settings)
        {
            Vector3 startWorld = GetWorldPosition(fromTile, settings.GroundOffset);
            Vector3 endWorld = GetWorldPosition(toTile, settings.GroundOffset);

            Vector3 delta = endWorld - startWorld;
            float dist = delta.magnitude;
            if (dist < 0.01f) return null;

            if (settings.PushStartOffset > 0f && dist > settings.PushStartOffset * 2f)
            {
                startWorld += (delta / dist) * settings.PushStartOffset;
            }

            if (isBlocked)
            {
                endWorld = Vector3.Lerp(startWorld, endWorld, settings.BlockedImpactFraction);
            }

            MovementArrowChain chain = GetChain();
            chain.IsSecondaryInteraction = true;
            chain.WidthMultiplier = settings.SecondaryWidth;

            if (isBlocked)
            {
                chain.HeadOutlineColor = settings.BlockedPushHeadOutlineColor;
                chain.TailOutlineColor = settings.BlockedPushTailOutlineColor;
                chain.BodyColor = settings.BlockedPushBodyColor;
            }
            else
            {
                chain.HeadOutlineColor = settings.PushHeadOutlineColor;
                chain.TailOutlineColor = settings.PushTailOutlineColor;
                chain.BodyColor = settings.PushBodyColor;
            }

            ParabolaSegment segment = chain.AddSegment();
            segment.SetTwoPoints(startWorld, endWorld, 0f);

            float groundLength = Vector3.Distance(startWorld, endWorld);
            segment.ArcHeight = GetArcHeight(segment, groundLength, settings.PushArcHeight, settings.ArcHeightPerMeter * 0.5f, settings.MaxArcHeight, settings.MinArcLength);

            return chain;
        }

        private static float GetArcHeight(ParabolaSegment segment, float groundDistance, float baseHeight, float heightPerMeter, float maxHeight, float minArcLength)
        {
            float height = Mathf.Clamp(baseHeight + groundDistance * heightPerMeter, 0.35f, maxHeight);
            segment.ArcHeight = height;

            if (minArcLength > 0f && segment.EstimateArcLength() < minArcLength)
            {
                float halfChord = 0.5f * groundDistance;
                float halfTarget = 0.5f * minArcLength;
                if (halfTarget > halfChord)
                {
                    float neededHeight = Mathf.Sqrt(halfTarget * halfTarget - halfChord * halfChord);
                    height = Mathf.Max(height, neededHeight);
                }
            }

            return height;
        }

        private static Vector3 GetWorldPosition(Vector2Int tilePosition, float groundOffset)
        {
            Tile tile = MapManager.Map != null ? MapManager.Map.GetTile(tilePosition) : null;
            Vector3 pos = tile != null && tile.Transform != null ? tile.Transform.position : MapManager.Instance.GetWorldPosition(tilePosition);
            pos.y += groundOffset;
            return pos;
        }
    }
}
