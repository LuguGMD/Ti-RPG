using RPG.Combat;
using RPG.Combat.Cameras;
using RPG.Combat.Grid;
using RPG.Dialogue;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CharacterController = RPG.Combat.CharacterController;

namespace RPG.Tutorial
{
    public class CombatTutorialHandler : MonoBehaviour
    {
        [SerializeField] private List<CharacterScriptable> _characters;
        [SerializeField] private List<Vector2Int> _spawnPositions;
        [SerializeField] private List<Dialogue.DialogueGraphRuntime> _characterTutorialDialogue;

        [SerializeField] private GameObject _motivationBar;
        [SerializeField] private Dialogue.DialogueGraphRuntime _motivationTutorialDialogue;

        [SerializeField] private CapsuleCollider _apresentadorCollider;
        [SerializeField] private Dialogue.DialogueGraphRuntime _apresentadorTutorialDialogue;

        private CharacterController _currentCharacter;
        private List<CharacterController> _spawnedCharacters = new List<CharacterController>();
        private bool _wasCharacterCreated = false;
        private bool _hasCharacterActed = false;
        private bool _wasMapRotated = false;

        private void Start()
        {
            StartCoroutine(TutorialCoroutine());
        }

        private void OnDisable()
        {
            ResetValues();
        }

        private IEnumerator TutorialCoroutine()
        {
            _apresentadorCollider.enabled = false;
            GameManager.Instance.SetCurrentParty(_characters.ToArray());
            yield return null;
            ActionsManager.Instance.OnCombatStart?.Invoke();

            ActionsManager.Instance.OnCharacterCreated += OnCharacterCreated;
            for (var i = 0; i < _characters.Count; i++)
            {
                CharacterController previousCharacter = _currentCharacter;
                CharacterScriptable character = _characters[i];
                Vector2Int spawnPosition = _spawnPositions[i];
                if (MapManager.Instance.IsPositionOccupied(spawnPosition))
                {
                    spawnPosition.x = (spawnPosition.x + 2) % Map.Columns;
                }
                CombatManager.Instance.PlaceCharacter(spawnPosition);
                yield return new WaitUntil(() => _wasCharacterCreated);

                if(i == 0)
                    yield return TutorialDialogue(_characterTutorialDialogue[i]);

                ActionsManager.Instance.OnActionEnd += OnCharacterActed;
                yield return new WaitUntil(() => _hasCharacterActed);
                ActionsManager.Instance.OnActionEnd -= OnCharacterActed;


                _hasCharacterActed = false;
                _wasCharacterCreated = false;

                yield return new WaitForSeconds(1f);
            }
            ActionsManager.Instance.OnCharacterCreated -= OnCharacterCreated;

            CombatCameraDirector.Instance.Focus(CombatManager.Apresentador.transform);
            
            _motivationBar.SetActive(true);
            yield return TutorialDialogue(_motivationTutorialDialogue);
            yield return new WaitForSeconds(1f);


            ActionsManager.Instance.OnApresentadorUIClose += OnMapRotated;
            _apresentadorCollider.enabled = true;
            yield return TutorialDialogue(_apresentadorTutorialDialogue);
            yield return new WaitUntil(() => _wasMapRotated);
            ActionsManager.Instance.OnApresentadorUIClose -= OnMapRotated;

            ResetValues();
            yield return new WaitForSeconds(1f);
            GameManager.ChangeScene(ScenesEnum.Management);
        }

        private void OnCharacterCreated(CharacterController character)
        {
            _wasCharacterCreated = true;
            _currentCharacter = character;
            _spawnedCharacters.Add(character);
            CombatCameraDirector.Instance.Focus(_currentCharacter.transform);
        }

        private void OnCharacterActed()
        {
            _hasCharacterActed = true;
        }

        private void RemoveCharacter(CharacterController character)
        {
            CombatManager.Instance.RemoveCharacter(character);
            character.TileObject.CurrentTile.SetTileObject(null);
            character.gameObject.SetActive(false);
        }

        private void OnMapRotated()
        {
            _wasMapRotated = true;
        }

        private IEnumerator TutorialDialogue(Dialogue.DialogueGraphRuntime dialogue)
        {
            DialogueController.Instance.DialogueSetup(dialogue.Entry.Dialogue);
            DialogueController.Instance.DialogueStart();
            yield return new WaitUntil(() => !DialogueController.Instance.IsRunning);
        }

        private void ResetValues()
        {
            GameManager.Instance.SetCurrentParty(new CharacterScriptable[CombatConstants.MAX_CHARACTERS_COUNT]);
        }
    }
}
