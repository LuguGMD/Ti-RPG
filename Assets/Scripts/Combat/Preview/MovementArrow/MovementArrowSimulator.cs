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
        [Header("Geometry & Parabola")]
        [Tooltip("Height offset above the stage tile surface.")]
        public float GroundOffset = 0.25f;
        [Tooltip("Base height of each parabola hop.")]
        public float BaseArcHeight = 0.9f;
        [Tooltip("Extra parabola height per meter of distance on direct jumps (e.g. Anika).")]
        public float ArcHeightPerMeter = 0.18f;
        [Tooltip("Maximum parabola height for cross-stage jumps.")]
        public float MaxArcHeight = 4.2f;
        [Tooltip("Maximum parabola height when curving along multiple stage tiles (e.g. Bi bi).")]
        public float CurvedPathMaxArcHeight = 1.35f;
        [Tooltip("Base parabola height for secondary push arrows.")]
        public float PushArcHeight = 0.8f;
        [Tooltip("Minimum total arc length (> 1.0m ArrowHeadLength) so the arrow head never clips.")]
        public float MinArcLength = 1.45f;
        [Tooltip("Fraction of tile distance reached when stopping in front of an occupied/blocked tile.")]
        [Range(0.45f, 0.85f)]
        public float BlockedImpactFraction = 0.65f;
        [Tooltip("Forward offset on secondary push arrows so they do not overlap the primary arrow tip.")]
        public float PushStartOffset = 0.22f;

        [Header("Sampling")]
        public int MinSamplesPerSegment = 24;
        public int MaxSamplesPerSegment = 96;
        public float SamplesPerMeter = 8f;

        [Header("Primary Arrow (Character Colors)")]
        public float PrimaryWidth = 0.85f;
        [Tooltip("How much white is mixed into the character's color for the arrow body fill (0 = pure character color).")]
        [Range(0f, 0.5f)]
        public float PrimaryBodyWhiten = 0.1f;
        [Tooltip("How much the character's color is darkened for the arrow head outline.")]
        [Range(0f, 0.8f)]
        public float PrimaryHeadOutlineDarken = 0.42f;
        [Tooltip("How much the character's color is darkened for the arrow tail outline.")]
        [Range(0f, 0.85f)]
        public float PrimaryTailOutlineDarken = 0.58f;

        [Header("Secondary Arrow (Push Interaction)")]
        public float SecondaryWidth = 0.7f;
        public Color PushBodyColor = new Color(1f, 0.26f, 0.34f, 1f);
        public Color PushHeadOutlineColor = new Color(0.55f, 0.04f, 0.12f, 1f);
        public Color PushTailOutlineColor = new Color(0.35f, 0.02f, 0.08f, 1f);

        [Header("Secondary Arrow (Blocked / Collision Push)")]
        public Color BlockedPushBodyColor = new Color(0.35f, 0.62f, 1f, 1f);
        public Color BlockedPushHeadOutlineColor = new Color(0.12f, 0.26f, 0.62f, 1f);
        public Color BlockedPushTailOutlineColor = new Color(0.07f, 0.16f, 0.42f, 1f);
    }

    public class MovementArrowSimulator
    {
        private readonly List<PreviewTileInfo> _stepChain = new List<PreviewTileInfo>(8);
        private readonly List<Vector3> _currentSegmentPoints = new List<Vector3>(8);
        private readonly HashSet<Vector2Int> _vacatedTiles = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _newlyOccupiedTiles = new HashSet<Vector2Int>();
        private readonly List<Vector2Int> _checkedEffectTiles = new List<Vector2Int>(16);

        public void BuildPreviewChains(
            CharacterController character,
            CombatAction action,
            PreviewTileInfo selectedTileInfo,
            MovementArrowStyleSettings settings,
            List<MovementArrowChain> outputChains,
            Func<MovementArrowChain> chainFactory)
        {
            outputChains.Clear();

            if (character == null || action == null || selectedTileInfo == null || MapManager.Instance == null || MapManager.Map == null)
            {
                return;
            }

            BuildOrderedStepChain(selectedTileInfo);
            if (_stepChain.Count == 0)
            {
                return;
            }

            _vacatedTiles.Clear();
            _newlyOccupiedTiles.Clear();
            _currentSegmentPoints.Clear();

            MovementArrowChain primaryChain = CreateStyledPrimaryChain(character, settings, chainFactory);

            Vector2Int charStartPos = character.Position;
            Vector2Int simCharPos = charStartPos;

            Vector3 startWorldPos = GetTileWorldPosition(charStartPos, settings.GroundOffset);
            _currentSegmentPoints.Add(startWorldPos);

            bool executesEffectsBeforeMove = ExecutesEffectsBeforeMovement(action);
            bool executesEffectsOnlyAtEnd = action is BuzinaDriveAttack;
            bool stoppedBeforeTile = false;

            int stepCount = _stepChain.Count;

            for (int i = 0; i < stepCount; i++)
            {
                PreviewTileInfo node = _stepChain[i];
                bool isLastStep = i == stepCount - 1;
                DirectionEnum stepDir = ResolveStepDirection(node);

                if (executesEffectsBeforeMove)
                {
                    SimulatePushEffectsAtPosition(
                        character,
                        action.Effects,
                        simCharPos,
                        stepDir,
                        settings,
                        outputChains,
                        chainFactory
                    );
                }

                Vector2Int prevPos = simCharPos;
                Vector2Int candidatePos = (simCharPos + node.RelativePosition).ClampMap();
                bool canEnterCandidate = CanCharacterEnterStep(character, action, node, candidatePos, isLastStep);

                if (canEnterCandidate)
                {
                    AppendIntermediateRingPointsIfNeeded(action, prevPos, node.RelativePosition, settings.GroundOffset);

                    simCharPos = candidatePos;
                    Vector3 stepWorldPos = GetTileWorldPosition(simCharPos, settings.GroundOffset);
                    _currentSegmentPoints.Add(stepWorldPos);

                    bool hasIntermediateBounce = !isLastStep && (selectedTileInfo.DoShowParent || node.AlwaysShowEffect);
                    if (hasIntermediateBounce)
                    {
                        FlushCurrentPrimarySegment(primaryChain, settings, isFinalSegment: false);
                        _currentSegmentPoints.Clear();
                        _currentSegmentPoints.Add(stepWorldPos);
                    }
                }
                else
                {
                    stoppedBeforeTile = true;
                    Vector3 lastReachedWorld = _currentSegmentPoints[_currentSegmentPoints.Count - 1];
                    Vector3 blockedTileWorld = GetTileWorldPosition(candidatePos, settings.GroundOffset);
                    Vector3 impactPoint = Vector3.Lerp(lastReachedWorld, blockedTileWorld, settings.BlockedImpactFraction);
                    _currentSegmentPoints.Add(impactPoint);
                    break;
                }

                if (!executesEffectsBeforeMove && (!executesEffectsOnlyAtEnd || isLastStep))
                {
                    DirectionEnum postMoveFacing = action is AnikaJumpAttack ? DirectionEnum.Up : stepDir;
                    SimulatePushEffectsAtPosition(
                        character,
                        action.Effects,
                        simCharPos,
                        postMoveFacing,
                        settings,
                        outputChains,
                        chainFactory
                    );
                }
            }

            if (!executesEffectsBeforeMove && executesEffectsOnlyAtEnd && stoppedBeforeTile)
            {
                DirectionEnum lastDir = ResolveStepDirection(_stepChain[_stepChain.Count - 1]);
                SimulatePushEffectsAtPosition(
                    character,
                    action.Effects,
                    simCharPos,
                    lastDir,
                    settings,
                    outputChains,
                    chainFactory
                );
            }

            if (_currentSegmentPoints.Count >= 2)
            {
                FlushCurrentPrimarySegment(primaryChain, settings, isFinalSegment: true);
            }

            if (primaryChain.Segments.Count > 0)
            {
                outputChains.Insert(0, primaryChain);
            }
        }

        private void AppendIntermediateRingPointsIfNeeded(
            CombatAction action,
            Vector2Int fromPos,
            Vector2Int relativeMove,
            float groundOffset)
        {
            if (action is AnikaJumpAttack)
            {
                return;
            }

            int absDeltaX = Mathf.Abs(relativeMove.x);
            if (relativeMove.y == 0 && absDeltaX > 1 && absDeltaX < Map.Columns / 2)
            {
                int stepSign = relativeMove.x > 0 ? 1 : -1;
                for (int s = 1; s < absDeltaX; s++)
                {
                    Vector2Int midTile = new Vector2Int(fromPos.x + s * stepSign, fromPos.y).ClampMap();
                    _currentSegmentPoints.Add(GetTileWorldPosition(midTile, groundOffset));
                }
            }
        }

        private void FlushCurrentPrimarySegment(
            MovementArrowChain primaryChain,
            MovementArrowStyleSettings settings,
            bool isFinalSegment)
        {
            if (_currentSegmentPoints.Count < 2)
            {
                return;
            }

            ParabolaSegment segment = primaryChain.AddSegment();
            segment.SetPoints(_currentSegmentPoints, 0f);

            float groundLength = segment.EstimateGroundLength();
            bool isMultiTileCurve = segment.IsMultiTileCurve;

            float maxAllowedHeight = isMultiTileCurve ? settings.CurvedPathMaxArcHeight : settings.MaxArcHeight;
            float perMeterScale = isMultiTileCurve ? settings.ArcHeightPerMeter * 0.35f : settings.ArcHeightPerMeter;
            float minArcLen = isFinalSegment ? settings.MinArcLength : 0.5f;

            segment.ArcHeight = CalculateSegmentArcHeight(
                segment,
                groundLength,
                settings.BaseArcHeight,
                perMeterScale,
                maxAllowedHeight,
                minArcLen
            );
        }

        private static MovementArrowChain CreateStyledPrimaryChain(
            CharacterController character,
            MovementArrowStyleSettings settings,
            Func<MovementArrowChain> chainFactory)
        {
            MovementArrowChain chain = chainFactory();
            chain.Clear();
            chain.IsSecondaryInteraction = false;
            chain.WidthMultiplier = settings.PrimaryWidth;

            Color fillColor = Color.white;
            Color baseOutlineColor = Color.white;

            if (character != null && character.Info != null)
            {
                fillColor = character.Info.EntitySecondaryColor;
                baseOutlineColor = character.Info.EntityColor;
            }

            chain.BodyColor = Color.Lerp(fillColor, Color.white, settings.PrimaryBodyWhiten);
            chain.HeadOutlineColor = Color.Lerp(baseOutlineColor, Color.black, settings.PrimaryHeadOutlineDarken);
            chain.TailOutlineColor = Color.Lerp(baseOutlineColor, Color.black, settings.PrimaryTailOutlineDarken);

            return chain;
        }

        private void BuildOrderedStepChain(PreviewTileInfo leafOrSelected)
        {
            _stepChain.Clear();
            PreviewTileInfo current = leafOrSelected;
            int safety = 0;

            while (current != null && safety < 32)
            {
                _stepChain.Add(current);
                current = current.Parent;
                safety++;
            }

            _stepChain.Reverse();
        }

        private static bool ExecutesEffectsBeforeMovement(CombatAction action)
        {
            return action is CharacterDirectionalPunch || action is DonLiponWeightAttack;
        }

        private static DirectionEnum ResolveStepDirection(PreviewTileInfo node)
        {
            if (node.Direction != DirectionEnum.None)
            {
                return node.Direction;
            }

            return node.RelativePosition.ToDirection();
        }

        private bool CanCharacterEnterStep(
            CharacterController character,
            CombatAction action,
            PreviewTileInfo node,
            Vector2Int candidatePos,
            bool isLastStep)
        {
            if (candidatePos == Map.CENTER_POS || candidatePos.y < 0 || candidatePos.y >= Map.Rows - 1)
            {
                return false;
            }

            if (action is FolesbelaAcrobaticsAttack && !isLastStep && !node.NeedsToBeEmpty)
            {
                return true;
            }

            return !IsVirtualTileOccupied(candidatePos, character);
        }

        private void SimulatePushEffectsAtPosition(
            CharacterController character,
            List<Effect> effects,
            Vector2Int originPos,
            DirectionEnum facingDir,
            MovementArrowStyleSettings settings,
            List<MovementArrowChain> outputChains,
            Func<MovementArrowChain> chainFactory)
        {
            if (effects == null || effects.Count == 0)
            {
                return;
            }

            for (int e = 0; e < effects.Count; e++)
            {
                Effect effect = effects[e];
                if (effect == null || effect.Commands == null || effect.Commands.Count == 0)
                {
                    continue;
                }

                if (effect.DoNeedSpotlight && !character.TileObject.IsOnSpotlight)
                {
                    continue;
                }

                if (!HasAnyPushCommand(effect))
                {
                    continue;
                }

                _checkedEffectTiles.Clear();

                for (int a = 0; a < effect.Area.Count; a++)
                {
                    Vector2Int offset = effect.IsRelativeToMovement
                        ? effect.Area[a].RelativeTo(facingDir)
                        : effect.Area[a];

                    Vector2Int checkPos = (originPos + offset).ClampMap();

                    if (_checkedEffectTiles.Contains(checkPos))
                    {
                        continue;
                    }
                    _checkedEffectTiles.Add(checkPos);

                    if (checkPos == Map.CENTER_POS || checkPos.y < 0 || checkPos.y >= Map.Rows)
                    {
                        continue;
                    }

                    if (_vacatedTiles.Contains(checkPos))
                    {
                        continue;
                    }

                    Tile targetTile = MapManager.Map.GetTile(checkPos);
                    if (targetTile == null || !targetTile.IsOccupied || targetTile.TileObject == null)
                    {
                        continue;
                    }

                    StageEntityController targetEntity = targetTile.TileObject.Entity;
                    if (targetEntity == null || !CombatManager.CanTarget(character.Info, targetEntity.GetEntityInfo(), effect))
                    {
                        continue;
                    }

                    SimulateEntityPushCommands(
                        character,
                        effect.Commands,
                        targetEntity,
                        originPos,
                        checkPos,
                        facingDir,
                        settings,
                        outputChains,
                        chainFactory
                    );
                }
            }
        }

        private static bool HasAnyPushCommand(Effect effect)
        {
            for (int i = 0; i < effect.Commands.Count; i++)
            {
                EffectCommand command = effect.Commands[i];
                if (command is PushEffect || command is PushRelativeEffect)
                {
                    return true;
                }
            }
            return false;
        }

        private void SimulateEntityPushCommands(
            CharacterController character,
            List<EffectCommand> commands,
            StageEntityController targetEntity,
            Vector2Int effectOriginPos,
            Vector2Int entityStartPos,
            DirectionEnum facingDir,
            MovementArrowStyleSettings settings,
            List<MovementArrowChain> outputChains,
            Func<MovementArrowChain> chainFactory)
        {
            Vector2Int currentEntityPos = entityStartPos;

            for (int c = 0; c < commands.Count; c++)
            {
                EffectCommand command = commands[c];
                DirectionEnum pushDir = DirectionEnum.None;
                int pushAmount = 0;
                bool canGoToLastRow = false;
                bool checkCollisionOnBlocked = false;

                if (command is PushEffect pushEffect)
                {
                    pushDir = pushEffect.IsPushDirectionRelative
                        ? pushEffect.PushDirection.RelativeTo(facingDir)
                        : pushEffect.PushDirection;
                    pushAmount = pushEffect.PushAmount;
                    canGoToLastRow = targetEntity.Movement != null && targetEntity.Movement.CanGoToLastRow;
                    checkCollisionOnBlocked = true;
                }
                else if (command is PushRelativeEffect pushRelativeEffect)
                {
                    pushDir = (currentEntityPos - effectOriginPos).ToDirection();
                    pushAmount = pushRelativeEffect.PushAmount;
                    canGoToLastRow = false;
                    checkCollisionOnBlocked = false;
                }
                else
                {
                    continue;
                }

                if (pushDir == DirectionEnum.None || pushAmount <= 0)
                {
                    continue;
                }

                Vector2Int pushOrigin = currentEntityPos;
                bool blockedByUpgrade = IsTilePushBlocked(pushOrigin);

                if (!blockedByUpgrade)
                {
                    for (int step = 0; step < pushAmount; step++)
                    {
                        if (IsTilePushBlocked(currentEntityPos))
                        {
                            break;
                        }

                        Vector2Int nextPos = (currentEntityPos + pushDir.ToVector2Int()).ClampMap();
                        if (!CanEntityBePushedInto(nextPos, canGoToLastRow, character))
                        {
                            break;
                        }

                        currentEntityPos = nextPos;
                    }
                }

                if (currentEntityPos != pushOrigin)
                {
                    _vacatedTiles.Add(pushOrigin);
                    _newlyOccupiedTiles.Add(currentEntityPos);

                    MovementArrowChain pushChain = BuildSecondaryPushChain(
                        pushOrigin,
                        currentEntityPos,
                        isBlockedCollision: false,
                        settings,
                        chainFactory
                    );

                    if (pushChain != null)
                    {
                        outputChains.Add(pushChain);
                    }
                }
                else if (checkCollisionOnBlocked && !blockedByUpgrade)
                {
                    Vector2Int blockedNextPos = (pushOrigin + pushDir.ToVector2Int()).ClampMap();
                    if (blockedNextPos != Map.CENTER_POS
                        && blockedNextPos.y >= 0
                        && blockedNextPos.y < Map.Rows
                        && IsVirtualTileOccupied(blockedNextPos, character))
                    {
                        MovementArrowChain collisionChain = BuildSecondaryPushChain(
                            pushOrigin,
                            blockedNextPos,
                            isBlockedCollision: true,
                            settings,
                            chainFactory
                        );

                        if (collisionChain != null)
                        {
                            outputChains.Add(collisionChain);
                        }
                    }
                }
            }
        }

        private static bool IsTilePushBlocked(Vector2Int pos)
        {
            Tile tile = MapManager.Map.GetTile(pos);
            if (tile == null)
            {
                return false;
            }

            return tile.TileUpgrade == UpgradeConstants.UpgradeKey.TilePushBlock1
                || tile.TileUpgrade == UpgradeConstants.UpgradeKey.TilePushBlock2;
        }

        private bool CanEntityBePushedInto(Vector2Int nextPos, bool canGoToLastRow, CharacterController actingCharacter)
        {
            int lastRow = canGoToLastRow ? Map.Rows : Map.Rows - 1;

            if (nextPos == Map.CENTER_POS || nextPos.y < 0 || nextPos.y >= lastRow)
            {
                return false;
            }

            return !IsVirtualTileOccupied(nextPos, actingCharacter);
        }

        private bool IsVirtualTileOccupied(Vector2Int pos, CharacterController actingCharacter)
        {
            if (_newlyOccupiedTiles.Contains(pos))
            {
                return true;
            }

            if (_vacatedTiles.Contains(pos))
            {
                return false;
            }

            Tile tile = MapManager.Map.GetTile(pos);
            if (tile == null || !tile.IsOccupied || tile.TileObject == null)
            {
                return false;
            }

            if (actingCharacter != null && tile.TileObject == actingCharacter.TileObject)
            {
                return false;
            }

            return true;
        }

        private static MovementArrowChain BuildSecondaryPushChain(
            Vector2Int fromTile,
            Vector2Int toTile,
            bool isBlockedCollision,
            MovementArrowStyleSettings settings,
            Func<MovementArrowChain> chainFactory)
        {
            Vector3 startWorld = GetTileWorldPosition(fromTile, settings.GroundOffset);
            Vector3 endWorld = GetTileWorldPosition(toTile, settings.GroundOffset);

            Vector3 delta = endWorld - startWorld;
            float totalDist = delta.magnitude;
            if (totalDist < 0.01f)
            {
                return null;
            }

            Vector3 dir = delta / totalDist;

            if (settings.PushStartOffset > 0f && totalDist > settings.PushStartOffset * 2f)
            {
                startWorld += dir * settings.PushStartOffset;
            }

            if (isBlockedCollision)
            {
                endWorld = Vector3.Lerp(startWorld, endWorld, settings.BlockedImpactFraction);
            }

            MovementArrowChain chain = chainFactory();
            chain.Clear();
            chain.IsSecondaryInteraction = true;
            chain.WidthMultiplier = settings.SecondaryWidth;

            if (isBlockedCollision)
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
            segment.ArcHeight = CalculateSegmentArcHeight(
                segment,
                groundLength,
                settings.PushArcHeight,
                settings.ArcHeightPerMeter * 0.5f,
                settings.MaxArcHeight,
                settings.MinArcLength
            );

            return chain;
        }

        private static float CalculateSegmentArcHeight(
            ParabolaSegment segment,
            float groundDistance,
            float baseHeight,
            float heightPerMeter,
            float maxHeight,
            float minArcLength)
        {
            float height = Mathf.Clamp(baseHeight + groundDistance * heightPerMeter, 0.35f, maxHeight);
            segment.ArcHeight = height;

            if (minArcLength > 0f)
            {
                float currentLength = segment.EstimateArcLength();
                if (currentLength < minArcLength)
                {
                    float halfChord = 0.5f * groundDistance;
                    float halfTarget = 0.5f * minArcLength;
                    if (halfTarget > halfChord)
                    {
                        float neededHeight = Mathf.Sqrt(halfTarget * halfTarget - halfChord * halfChord);
                        height = Mathf.Max(height, neededHeight);
                    }
                }
            }

            return height;
        }

        private static Vector3 GetTileWorldPosition(Vector2Int tilePosition, float groundOffset)
        {
            Tile tile = MapManager.Map != null ? MapManager.Map.GetTile(tilePosition) : null;
            Vector3 basePos = tile != null && tile.Transform != null
                ? tile.Transform.position
                : MapManager.Instance.GetWorldPosition(tilePosition);

            basePos.y += groundOffset;
            return basePos;
        }
    }
}
