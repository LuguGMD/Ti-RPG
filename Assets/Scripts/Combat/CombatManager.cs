using Lugu.Singleton;
using RPG.Combat.Preview;
using RPG.Combat.Actions;
using System;
using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using System.Linq;
using RPG.Combat.Wave;
using RPG.Combat.Cameras;
using RPG.Combat.Grid;
using RPG.Combat.UI;
using Unity.Cinemachine;
using RPG.Save;
using RPG.Management.Progression;
using RPG.Combat.Upgrades;

namespace RPG.Combat
{
    public class CombatManager : SingletonMono<CombatManager>
    {
        private const float shakeCameraDamage = 0.22f;
        private const float shakeCameraDamageApresentador = 0.45f;

        [Header("Enemies")]
        [SerializeField] private EnemySpawnWarning _enemySpawnWarningPrefab;
        [SerializeField] private BossController _bossPrefab;
        [Header("Tiles")]
        [SerializeField] private ActionPreviewTile _previewTilePrefab;
        [SerializeField] private PreviewTileGroup _characterPreviewGroups;
        [SerializeField] private PreviewTileGroup _enemyPreviewGroups;

        [Header("Tile Upgrades")]
        [SerializeField] private Material _tileMaterial;
        [SerializeField] private Texture _tilePushImage;
        [SerializeField] private Texture _tileWeaknessImage;
        [SerializeField] private Texture _tileResistenceImage;

        [Header("Super")]
        [SerializeField] private CombatUpgradeScriptable _superHealInfo;
        [SerializeField] private CombatUpgradeScriptable _superPushInfo;
        [SerializeField] private CombatUpgradeScriptable _superSpotlightInfo;

        [Header("Other")]
        [SerializeField] private CharacterPlacementUIPreview _characterPlacementUIPreview;

        private CinemachineImpulseSource _impulseSource;

        private CombatTurnStateEnum _currentTurnState;
        private int _turnCount;
        private bool _hasCombatStarted = false;
        private bool _hasCombatEnded = false;

        private CharacterController _selectedCharacter;
        private List<CharacterController> _usedCharacters = new List<CharacterController>();
        private bool _canSelectCharacter = true;

        private EnemyController _attackingEnemy;
        private List<EnemyController> _remainingEnemies = new List<EnemyController>();
        private List<CharacterController> _remainingCharacters = new List<CharacterController>();
        private List<CharacterController> _defeatedCharacters = new List<CharacterController>();
        private HashSet<CharacterController> _revivedThisTurn = new HashSet<CharacterController>();
        private ApresentadorController _apresentador;

        private bool _isActionInProgress = false;
        private float _combatSpeed = 1;

        private HashSet<string> _combatUpgrades = new HashSet<string>();
        private float _healAmount = 0;

        #region Properties

        public static EnemySpawnWarning EnemySpawnWarningPrefab { get { return Instance._enemySpawnWarningPrefab; } }
        public static ActionPreviewTile PreviewTilePrefab
        {
            get { return Instance._previewTilePrefab; }
        }
        public static PreviewTileGroup CharacterPreviewGroups { get { return Instance._characterPreviewGroups; } }
        public static PreviewTileGroup EnemyPreviewGroups { get { return Instance._enemyPreviewGroups; } }
        public static CombatTurnStateEnum CurrentTurnState { get { return Instance._currentTurnState; } }
        public static int TurnCount { get { return Instance._turnCount; } }
        public static float CombatSpeed { get { return Instance._combatSpeed; } }
        public static ApresentadorController Apresentador { get { return Instance._apresentador; } }
        public static CharacterController SelectedCharacter { get { return Instance._selectedCharacter; } }
        public static bool HasCombatStarted { get { return Instance._hasCombatStarted; } }
        public static EnemyController AttackingEnemy { get  { return Instance._attackingEnemy; } }
        public static List<EnemyController> RemainingEnemies { get { return Instance._remainingEnemies; } }
        public static List<CharacterController> RemainingCharacters { get { return Instance._remainingCharacters; } }
        public static bool IsActionInProgress { get { return Instance._isActionInProgress; } }
        public static HashSet<string> CombatUpgrades { get { return Instance._combatUpgrades; } }

        public static Material TileMaterial { get { return Instance._tileMaterial; } }
        public static Texture TilePushImage { get { return Instance._tilePushImage; } }
        public static Texture TileWeaknessImage { get { return Instance._tileWeaknessImage; } }
        public static Texture TileResistenceImage { get { return Instance._tileResistenceImage; } }

        public static CombatUpgradeScriptable SuperHealInfo { get { return Instance._superHealInfo; } }
        public static CombatUpgradeScriptable SuperPushInfo { get { return Instance._superPushInfo; } }
        public static CombatUpgradeScriptable SuperSpotlightInfo { get { return Instance._superSpotlightInfo; } }

        public static CharacterPlacementUIPreview CharacterPlacementUIPreview { get { return Instance._characterPlacementUIPreview; } }

        #endregion

        protected override void Awake()
        {
            base.Awake();


            if (Instance == this)
            {
                GetCombatUpgrades();
                _impulseSource = GetComponent<CinemachineImpulseSource>();
            }
        }

        private void Start()
        {
            if (Instance != this) return;

            _apresentador = GameObject.FindAnyObjectByType<ApresentadorController>(FindObjectsInactive.Include);
            _apresentador.gameObject.SetActive(true);
            ActionsManager.Instance.OnPreviewTileSelected += PlaceCharacter;
        }

        private void OnEnable()
        {
            //if (Instance != null && Instance != this) return;

            ActionsManager.Instance.OnCombatStart += InitializeBattle;
            ActionsManager.Instance.OnCharacterClicked += OnCharacterClicked;
            ActionsManager.Instance.OnApresentadorSelected += OnApresentadorSelected;
            ActionsManager.Instance.OnActionTileSelected += OnCombatActionSelected;
            ActionsManager.Instance.OnApresentadorActionCompleted += CheckEndPlayerTurn;
            ActionsManager.Instance.OnPlayerTurnEnded += EndPlayerTurn;
            ActionsManager.Instance.OnCharacterDamageTaken += CharacterDamageTaken;
            ActionsManager.Instance.OnApresentadorDamageTaken += ApresentadorDamageTaken;
        }

        private void OnDisable()
        {
            //if (Instance != null && Instance != this) return;

            ActionsManager.Instance.OnCombatStart -= InitializeBattle;
            ActionsManager.Instance.OnCharacterClicked -= OnCharacterClicked;
            ActionsManager.Instance.OnApresentadorSelected -= OnApresentadorSelected;
            ActionsManager.Instance.OnActionTileSelected -= OnCombatActionSelected;
            ActionsManager.Instance.OnApresentadorActionCompleted -= CheckEndPlayerTurn;
            ActionsManager.Instance.OnPlayerTurnEnded -= EndPlayerTurn;
            ActionsManager.Instance.OnCharacterDamageTaken -= CharacterDamageTaken;
            ActionsManager.Instance.OnApresentadorDamageTaken -= ApresentadorDamageTaken;
            ActionsManager.Instance.OnPreviewTileSelected -= PlaceCharacter;
        }

        #region Preparation

        private void GetCombatUpgrades()
        {
            UpgradeGraphData data = SaveManager.SaveData.UpgradeGraphData;

            if (data == null) return;

            foreach (string upgradeKey in data.PurchasedUpgradeIDs)
            {
                _combatUpgrades.Add(upgradeKey);
            }
        }

        public void PlaceCharacter(Vector2Int position)
        {
            if (MapManager.Map.GetTile(position).IsOccupied)
            {
                ActionsManager.Instance.OnError?.Invoke();
            }
            else if (position.y >= Map.Rows - 1)
            {
                ActionsManager.Instance.OnError?.Invoke();
            }
            else
            {
                int characterToPlace = -1;
                int characterCount = 0;

                for(int i = 0; i < _remainingCharacters.Count; i ++)
                {
                    if (!_remainingCharacters[i].gameObject.activeSelf)
                    {
                        if(characterToPlace == -1)
                        {
                            characterToPlace = i;
                        }
                        characterCount++;
                    }
                }

                if(characterToPlace != -1)
                {
                    CharacterController character = _remainingCharacters[characterToPlace];
                    character.gameObject.SetActive(true);
                    character.Movement.Teleport(DirectionEnum.Up, position);
                    character.TileObject.UpdatePosition();
                    ActionsManager.Instance.OnCharacterCreated?.Invoke(character);
                    characterCount--;

                    if(characterCount == 0)
                    {
                        ActionsManager.Instance.OnPreviewTileSelected -= PlaceCharacter;
                        _characterPlacementUIPreview.DisablePlacement();
                    }
                }
                else
                {
                    CharacterScriptable characterInfo = GameManager.CurrentParty[_remainingCharacters.Count];
                    CharacterSpawnInfo characterSpawnInfo = new CharacterSpawnInfo(characterInfo, position);
                    CombatFactory.InstantiateCharacter(characterSpawnInfo);
                }
            }

        }

        #endregion

        #region Control


        public static bool CanTarget(EntityScriptable user, EntityScriptable target, Effect effect)
        {
            if (user == target)
            {
                return effect.CanTargetSelf;
            }

            return effect.TargetList.Contains(target.Team);
        }

        #endregion

        #region Feedback

        private void CharacterDamageTaken(CharacterController character, float amount)
        {
            CameraShake(shakeCameraDamage);
        }

        private void ApresentadorDamageTaken(float amount)
        {
            CameraShake(shakeCameraDamageApresentador);
        }

        public void CameraShake(float force)
        {
            if (_impulseSource == null) return;

            _impulseSource.GenerateImpulse(force);
        }


        #endregion

        private void OnCharacterClicked(CharacterController selectedCharacter)
        {
            if (_hasCombatEnded || !_hasCombatStarted || _characterPlacementUIPreview.gameObject.activeSelf)
            {

            }
            else if (_usedCharacters.Contains(selectedCharacter))
            {
                ActionsManager.Instance.OnError?.Invoke();
            }
            else if (!_canSelectCharacter)
            {
                ActionsManager.Instance.OnError?.Invoke();
            }
            else
            {
                DeselectCharacter();

                _selectedCharacter = selectedCharacter;
                ActionsManager.Instance.OnCharacterSelected?.Invoke(_selectedCharacter);
            }
        }

        private void OnApresentadorSelected()
        {
            DeselectCharacter();
        }

        private void OnCombatActionSelected(PreviewTileInfo previewTileInfo)
        {
            if (_selectedCharacter == null || _hasCombatEnded || _isActionInProgress) return;
            StartCoroutine(PlayerActionCoroutine(previewTileInfo));
        }

        #region Metodos Combate

        private void InitializeBattle()
        {
            ActionsManager.Instance.OnPreviewTileSelected -= PlaceCharacter;
            CombatUIManager.Instance.ChangePanel(CombatUIManager.DefaultPanelIndex);
            _turnCount = 0;
            _currentTurnState = CombatTurnStateEnum.PlayerTurn;
            _hasCombatStarted = true;
            _hasCombatEnded = false;
            StartCoroutine(CombatInitializeCoroutine());
        }

        private void SwitchTurn()
        {
            if (_currentTurnState == CombatTurnStateEnum.PlayerTurn)
            {
                _currentTurnState = CombatTurnStateEnum.EnemyTurn;
                ActionsManager.Instance.OnEnemyTurnStarted?.Invoke();

                StartEnemyTurn();
            }
            else if (_currentTurnState == CombatTurnStateEnum.EnemyTurn)
            {
                _healAmount = 0;

                ActionsManager.Instance.OnEnemyTurnEnded?.Invoke();
                _currentTurnState = CombatTurnStateEnum.PlayerTurn;
                PassTurn();
                ActionsManager.Instance.OnPlayerTurnStarted?.Invoke();

                StartPlayerTurn();
            }
        }

        private void PassTurn()
        {
            _turnCount++;
            ActionsManager.Instance.OnTurnPassed?.Invoke();
        }

        public void SetCombatSpeed(int speedTier)
        {
            _combatSpeed = CombatConstants.CombatSpeedTiers[speedTier];
            ActionsManager.Instance.OnCombatSpeedChanged?.Invoke();
        }

        public void PassCombatSpeedTier()
        {
            int currentSpeedTier = Array.IndexOf(CombatConstants.CombatSpeedTiers, _combatSpeed);
            currentSpeedTier++;

            currentSpeedTier %= CombatConstants.CombatSpeedTiers.Length;
            SetCombatSpeed(currentSpeedTier);
        }

        private IEnumerator CombatInitializeCoroutine()
        {
            if (GameManager.SelectedLevel == GameManager.BossFightLevel)
            {
                yield return StartCoroutine(BossFightStartCutscene());
            }

            StartPlayerTurn();
            SwitchTurn();

            yield return null;
        }

        #region BossFight
        private IEnumerator BossFightStartCutscene()
        {
            _isActionInProgress = true;
            Instantiate(_bossPrefab);
            yield return null;

            if (CombatCameraDirector.HasBossCamera)
            {
                yield return CombatCameraDirector.PlayBossIntro();
            }
            else
            {
                yield return new WaitForSeconds(1f);
            }

            _isActionInProgress = false;
        }
        #endregion

        #region Metodos Player

        private IEnumerator PlayerActionCoroutine(PreviewTileInfo previewTileInfo)
        {
            _usedCharacters.Add(_selectedCharacter);

            _canSelectCharacter = false;
            _isActionInProgress = true;
            _selectedCharacter.Preview.HidePreview();
            HideAllEnemiesPreviews();

            yield return _selectedCharacter.UseSelectedAction(previewTileInfo);

            ShowAllEnemiesPreviews();
            HideAllEnemiesPreviews(false);
            DeselectCharacter();
            _canSelectCharacter = true;
            _isActionInProgress = false;

            if (_healAmount > 0)
            {
                Apresentador.Heal(_healAmount);
                _healAmount = 0;
                yield return new WaitForSeconds(0.5f);
            }

            

            CheckEndPlayerTurn();


        }

        public IEnumerator SuperActionCoroutine(PreviewTileInfo previewTileInfo)
        {
            _canSelectCharacter = false;
            _isActionInProgress = true;
            HideAllEnemiesPreviews();

            CombatCameraDirector.FocusStageCenter();
            yield return Apresentador.EquippedSuper.Execute(previewTileInfo);

            ShowAllEnemiesPreviews();
            HideAllEnemiesPreviews(false);
            DeselectCharacter();
            _canSelectCharacter = true;
            _isActionInProgress = false;


            CheckEndPlayerTurn();
        }

        private void CheckEndPlayerTurn()
        {
            if (_usedCharacters.Count >= _remainingCharacters.Count && _apresentador.HasActed)
            {
                EndPlayerTurn();
            }
        }

        private void EndPlayerTurn()
        {
            if (!_isActionInProgress && _currentTurnState == CombatTurnStateEnum.PlayerTurn)
            {
                _apresentador.CompleteAction();
                SwitchTurn();
            }
        }

        private void DeselectCharacter()
        {
            _selectedCharacter?.Preview.HidePreview();
            ActionsManager.Instance.OnCharacterDeselected?.Invoke();

            _selectedCharacter = null;

        }

        private void StartPlayerTurn()
        {
            ShowAllEnemiesPreviews();
            HideAllEnemiesPreviews(false);

            _apresentador.ResetAction();
            _usedCharacters.Clear();
            _revivedThisTurn.Clear();
            _canSelectCharacter = true;
        }

        public void AddCharacter(CharacterController character)
        {
            if (!_remainingCharacters.Contains(character))
            {
                _remainingCharacters.Add(character);
            }

            if (_remainingCharacters.Count >= GameManager.CurrentParty.Length)
            {
                ActionsManager.Instance.OnCombatStart?.Invoke();
            }
        }

        public void RemoveCharacter(CharacterController character)
        {
            if (_remainingCharacters.Contains(character))
            {
                _remainingCharacters.Remove(character);
                _defeatedCharacters.Add(character);
            }

            CheckPlayerLost();
        }

        private void CheckPlayerLost()
        {
            if (_remainingCharacters.Count <= 0)
            {
                StartCoroutine(EndCombat());
            }
        }

        public IEnumerator EndCombat()
        {
            ActionsManager.Instance.OnCombatLost?.Invoke();
            _hasCombatEnded = true;
            _isActionInProgress = true;
            yield return new WaitForSeconds(2f);
            GameManager.ChangeScene(ScenesEnum.Lose);
        }

        private void CheckPlayerWon()
        {
            if (WaveManager.AreAllWavesSpawned && _remainingEnemies.Count == 0)
            {
                StartCoroutine(WinCombat());
            }
        }

        public bool CheckPlayerRevive()
        {
            List<CharacterController> defeatedCharactersCopy = new List<CharacterController>(_defeatedCharacters);
            foreach (CharacterController character in defeatedCharactersCopy)
            {
                if (_revivedThisTurn.Contains(character)) continue;

                if (_apresentador.CurrentMotivation >= CombatConstants.MAX_MOTIVATION_APRESENTADOR - character.CurrentMotivation)
                {
                    RevivePlayer(character);
                }
            }

            return defeatedCharactersCopy.Count != _defeatedCharacters.Count;
        }

        private void RevivePlayer(CharacterController character)
        {
            if (_defeatedCharacters.Contains(character))
            {
                _remainingCharacters.Add(character);
                _defeatedCharacters.Remove(character);
                _revivedThisTurn.Add(character);
                ActionsManager.Instance.OnCharacterRevived?.Invoke(character);

                if(!_characterPlacementUIPreview.gameObject.activeSelf)
                {
                    ActionsManager.Instance.OnPreviewTileSelected += PlaceCharacter;
                }

                _characterPlacementUIPreview.gameObject.SetActive(true);
                _characterPlacementUIPreview.AddCharacter(character.CharacterInfo);
                _characterPlacementUIPreview.EnablePlacement();
            }
        }

        public IEnumerator WinCombat()
        {
            _isActionInProgress = true;
            ActionsManager.Instance.OnCombatWon?.Invoke();
            _hasCombatEnded = true;

            if (!GameManager.CompletedLevels.Contains(GameManager.SelectedLevel.LevelKey))
                GameManager.Instance.AddCoins(GameManager.SelectedLevel.CoinsReward);

            float waitTime = GameObject.FindAnyObjectByType<BossController>() == null ? 2f : 5f;

            yield return new WaitForSeconds(waitTime);
            GameManager.ChangeScene(ScenesEnum.Win);
        }

        #endregion

        #region Metodos Enemy

        private IEnumerator EnemyTurnCoroutine()
        {
            for (int i = 0; i < _remainingEnemies.Count; i++)
            {
                if (!_hasCombatEnded)
                {
                    _attackingEnemy = _remainingEnemies[i];
                    yield return CombatCameraDirector.FocusEntity(_remainingEnemies[i]);
                    yield return _remainingEnemies[i].UsePreparedAction();
                    yield return new WaitForSeconds(0.1f / _combatSpeed);
                }
            }

            yield return CombatCameraDirector.ReturnToPlayerView();

            SwitchTurn();
        }

        private void StartEnemyTurn()
        {
            DeselectCharacter();
            _canSelectCharacter = false;

            ShowAllEnemiesPreviews();
            HideAllEnemiesPreviews();

            StartCoroutine(EnemyTurnCoroutine());
        }

        private void ShowAllEnemiesPreviews()
        {
            for (int i = 0; i < _remainingEnemies.Count; i++)
            {
                _remainingEnemies[i].PrepareAction();
                _remainingEnemies[i].Preview.ShowPreview();
            }
        }

        private void HideAllEnemiesPreviews(bool hideInFirstRow = true)
        {
            for (int i = 0; i < _remainingEnemies.Count; i++)
            {
                if (hideInFirstRow || _remainingEnemies[i].Position.y != 0)
                    _remainingEnemies[i].Preview.HidePreview();
            }
        }

        public void AddEnemy(EnemyController enemy)
        {
            if (!_remainingEnemies.Contains(enemy))
            {
                _remainingEnemies.Add(enemy);
            }
        }

        public void RemoveEnemy(EnemyController enemy)
        {
            if (_remainingEnemies.Contains(enemy))
            {
                _remainingEnemies.Remove(enemy);
            }

            CheckPlayerWon();
        }

        public void HealCharge(StageEntityController user, float healAmount)
        {
            bool isOnSpotlight = user.TileObject.IsOnSpotlight;
            if (isOnSpotlight)
            {
                healAmount *= 1.25f;
            }
            _healAmount += Mathf.Abs(healAmount);
        }

        #endregion

        #endregion

        public static bool HasUpgrade(UpgradeConstants.UpgradeKey upgradeKey)
        {
            return CombatUpgrades.Contains(UpgradeConstants.UpgradeKeys[upgradeKey]);
        }
    }
}