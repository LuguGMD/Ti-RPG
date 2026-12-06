using Lugu.Singleton;
using RPG.Combat;
using RPG.Level;
using RPG.Management.Progression;
using RPG.Save;
using RPG.Tutorial;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.Text;
using CharacterController = RPG.Combat.CharacterController;

namespace RPG
{
    public class GameManager : SingletonMonoPersistent<GameManager>, ISavable<GameManager, GameManagerAdapter>
    {
        [SerializeField] private LevelScriptable _selectedLevel;
        [SerializeField] private LevelScriptable _bossFightLevel;
        [SerializeField] private CharacterScriptable[] _currentParty = new CharacterScriptable[CombatConstants.MAX_CHARACTERS_COUNT];
        [SerializeField] private CharacterScriptable[] _availableCharacters;
        private int[] _charactersAffectionLevel = new int[5];
        private List<string> _completedChallenges = new List<string>();
        private List<string> _completedLevels = new List<string>();

        private UpgradeConstants.UpgradeKey _currentSuperEqquiped;
        private UpgradeConstants.UpgradeKey _currentTileEqquiped;

        private int _coins = 0;

        #region Properties

        public static LevelScriptable SelectedLevel { get { return Instance._selectedLevel; } }
        public static LevelScriptable BossFightLevel { get { return Instance._bossFightLevel; } }
        public static CharacterScriptable[] CurrentParty { get { return Instance._currentParty; } }
        public static CharacterScriptable[] AvailableCharacters { get { return Instance._availableCharacters; } }
        public static int[] CharactersAffectionLevel { get { return Instance._charactersAffectionLevel; } }
        public static int Coins { get { return Instance._coins; } }
        public static List<string> CompletedChallenges { get { return Instance._completedChallenges; } }
        public static List<string> CompletedLevels { get { return Instance._completedLevels; } }
        public static UpgradeConstants.UpgradeKey CurrentSuperEqquiped { get { return Instance._currentSuperEqquiped; } }
        public static UpgradeConstants.UpgradeKey CurrentTileEqquiped { get { return Instance._currentTileEqquiped; } }

        #endregion

        protected override void Awake()
        {
            base.Awake();
            SaveManager.Instance.LoadAll();
        }

        private void OnEnable()
        {
            ActionsManager.Instance.OnLevelSelected += SelectLevel;
        }

        private void OnDisable()
        {
            ActionsManager.Instance.OnLevelSelected -= SelectLevel;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                SaveManager.Instance.SaveAll();
        }

        private void SelectLevel(LevelScriptable selectedLevel)
        {
            _selectedLevel = selectedLevel;
        }

        public void SetCurrentSuper(UpgradeConstants.UpgradeKey superKey)
        {
            _currentSuperEqquiped = superKey;
            ActionsManager.Instance.OnCurrentSuperUpgradeSet?.Invoke(superKey);
        }

        public void SetCurrentTile(UpgradeConstants.UpgradeKey tileKey)
        {
            _currentTileEqquiped = tileKey;
            ActionsManager.Instance.OnCurrentTileUpgradeSet?.Invoke(tileKey);
        }

        public void SetCurrentParty(CharacterScriptable[] party)
        {
            _currentParty = party;
        }

        #region Progression

        [ContextMenu("Add Coins")]
        private void AddTestCoins()
        {
            AddCoins(100);
        }

        public void SetCoins(int coinsAmount)
        {
            _coins = coinsAmount;
            ActionsManager.Instance.OnCoinsAmountChanged?.Invoke();
        }

        public void AddCoins(int coinsAmount)
        {
            SetCoins(_coins + coinsAmount);
        }

        public void SpendCoins(int coinsAmount)
        {
            _coins -= coinsAmount;
            ActionsManager.Instance.OnCoinsAmountChanged?.Invoke();
        }

        public void CompleteChallenge(string challengeKey)
        {
            _completedChallenges.Add(challengeKey);
        }

        public void CompleteLevel(string levelKey)
        {
            _completedLevels.Add(levelKey);
        }

        public void SetCharacterAffectionLevel(int characterIndex, int affectionLevel)
        {
            _charactersAffectionLevel[characterIndex] = affectionLevel;
        }

        public void SetCharacterAffectionLevel(CharacterScriptable character, int affectionLevel)
        {
            int characterIndex = Array.IndexOf(_availableCharacters, character);
            if (characterIndex != -1)
            {
                SetCharacterAffectionLevel(characterIndex, affectionLevel);
            }
        }

        public int GetCharacterAffectionLevel(int characterIndex)
        {
            return _charactersAffectionLevel[characterIndex];
        }

        public int GetCharacterAffectionLevel(CharacterScriptable character)
        {
            int characterIndex = Array.IndexOf(_availableCharacters, character);
            if (characterIndex != -1)
            {
                return GetCharacterAffectionLevel(characterIndex);
            }
            else
            {
                return -1;
            }
        }

        public void IncreaseCharacterAffectionLevel(int characterIndex)
        {
            SetCharacterAffectionLevel(characterIndex, _charactersAffectionLevel[characterIndex] + 1);
            ActionsManager.Instance.OnCharacterAffectionIncreased?.Invoke();
        }

        public void IncreaseCharacterAffectionLevel(CharacterScriptable character)
        {
            int characterIndex = Array.IndexOf(_availableCharacters, character);
            if (characterIndex != -1)
            {
                IncreaseCharacterAffectionLevel(characterIndex);
            }
        }

        #endregion

        #region General

        public static void ChangeScene(ScenesEnum scene)
        {
            ChangeScene((int)scene);
        }

        public static void ChangeScene(string name)
        {
            ChangeScene(SceneManager.GetSceneByName(name).buildIndex);
        }

        public static void ChangeScene(int buildIndex)
        {
            SceneManager.LoadScene(buildIndex);
        }

        public static void LoadAdditiveScene(ScenesEnum scene)
        {
            SceneManager.LoadScene((int)scene, LoadSceneMode.Additive);
        }

        public static void UnloadAdditiveScene(ScenesEnum scene)
        {
            SceneManager.UnloadSceneAsync((int)scene);
        }

        public void Save()
        {
            ISavable<GameManager, GameManagerAdapter> savable = (ISavable<GameManager, GameManagerAdapter>)this;
            savable.SaveInfo();
        }

        public void Load()
        {
            ISavable<GameManager, GameManagerAdapter> savable = (ISavable<GameManager, GameManagerAdapter>)this;
            savable.LoadInfo();
        }

        #endregion
    }
}
