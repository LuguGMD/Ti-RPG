using Lugu.Singleton;
using RPG.Combat;
using RPG.Combat.Actions;
using RPG.Combat.Preview;
using RPG.Level;
using RPG.Combat.Challenge;
using System;
using UnityEngine;
using CharacterController = RPG.Combat.CharacterController;
using RPG.Management.Progression;

namespace RPG
{
    public class ActionsManager : Singleton<ActionsManager>
    {
        #region Combat

        public Action OnCombatStart;

        public Action OnMapChanged;
        public Action OnRotationAnimationStarted;
        public Action OnRotationAnimationEnded;
        public Action<int> OnMapLineStuck;
        public Action<int> OnMapLineUnstuck;
        public Action OnMapLinesFree;
        public Action OnRowRotated;
        public Action<int> OnTryRotateLineStuck;

        public Action OnCombatWon;
        public Action OnCombatLost;

        public Action OnCombatSpeedChanged;
        public Action<float> OnApresentadorDamageTaken;
        public Action<float> OnApresentadorHealed;
        public Action OnSpotlightSuperStarted;
        public Action OnSpotlightSuperEnded;
        public Action<int> OnPushSuperActivated;

        public Action OnApresentadorActionCompleted;
        public Action OnApresentadorActionCanceled;

        public Action OnApresentadorHoverEnter;
        public Action OnApresentadorHoverExit;

        public Action<CharacterController, float> OnCharacterDamageTaken;
        public Action<CharacterController, float> OnCharacterHealed;
        public Action<CharacterController> OnCharacterCreated;
        public Action<CharacterController> OnCharacterDefeated;
        public Action<CharacterController> OnCharacterRevived;

        public Action<CharacterController> OnCharacterActionUsed;
        public Action<CharacterController> OnCharacterActionReset;

        public Action<CharacterController> OnCharacterHoverEnter;
        public Action<CharacterController> OnCharacterHoverExit;

        public Action<StageEntityController> OnStageEntityCreated;
        public Action<StageEntityController> OnStageEntityDefeated;

        public Action<EnemyController> OnEnemyDefeated;
        public Action<EnemyController, float> OnEnemyDamageTaken;
        public Action<EnemyController> OnEnemyActionUsed;
        public Action<EnemyController> OnEnemySpawnedWithSpotlight;

        public Action<Vector2Int> OnSpotlightPositionChanged;

        #region Pause

        public Action<bool> OnPauseToggle;

        #endregion

        #region Effect Triggers

        public Action OnActionStart;
        public Action OnActionEnd;

        #endregion

        #region Tile Interaction

        public Action<PreviewTileInfo> OnActionTileSelected;
        public Action<Vector2Int> OnPreviewTileSelected;
        public Action<Vector2Int> OnTileHovered;

        #endregion

        #region Selection

        public Action<EntityController> OnEntitySelected;
        public Action<EntityController> OnEntityHovered;

        public Action<CharacterController> OnCharacterClicked;

        public Action<CharacterController> OnCharacterSelected;
        public Action OnCharacterDeselected;

        public Action OnApresentadorSelected;
        public Action OnApresentadorUIOpen;
        public Action OnApresentadorUIClose;

        #endregion

        #region Turns

        public Action OnTurnPassed;

        public Action OnPlayerTurnStarted;
        public Action OnPlayerTurnEnded;

        public Action OnEnemyTurnStarted;
        public Action OnEnemyTurnEnded;

        #endregion

        #region Challenge

        public Action<ChallengeHandler> OnChallengeProgressChanged;
        public Action<ChallengeHandler> OnChallengeCompleted;

        #endregion

        #endregion

        #region Management

        #region Level

        public Action<LevelScriptable> OnLevelSelected;

        #endregion

        #region Upgrades

        public Action OnUpgradePanelOpen;
        public Action OnUpgradePanelClose;
        public Action OnCoinsAmountChanged;

        public Action<UpgradeConstants.UpgradeKey> OnCurrentSuperUpgradeSet;
        public Action<UpgradeConstants.UpgradeKey> OnCurrentTileUpgradeSet;

        #endregion

        #endregion

        #region Dialogue

        public Action OnDialogueStart;
        public Action OnDialogueEnd;

        #endregion

        #region Audio

        public Action OnError;

        #endregion

        public Action OnCharacterAffectionIncreased;
    }
}