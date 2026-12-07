using RPG.Camera;
using RPG.Dialogue;
using RPG.Combat;
using RPG.Management.Interaction;
using Unity.Cinemachine;
using UnityEngine;
using RPG.Save;
using RPG.Management;
using CharacterScriptable = RPG.Combat.CharacterScriptable;

namespace RPG.Dialogue
{
    public class DialogueEntry : MonoBehaviour, IInteractable
    {
        [SerializeField] private DialogueGraphRuntime[] _dialogues;
        [SerializeField] private CinemachineCamera _camera;
        [SerializeField] private CharacterScriptable _characterInfo;

        private bool _hasIncresedAffection = false;

        private DialogueGraphRuntime _graphPicked;
        private bool _isTalking = false;


        private void OnEnable()
        {
            ActionsManager.Instance.OnDialogueEnd += OnDialogueEnd;
        }

        private void OnDisable()
        {
            ActionsManager.Instance.OnDialogueEnd -= OnDialogueEnd;
        }

        public void Interact()
        {
            PickDialogue();
            StartDialogue();
        }

        private void PickDialogue()
        {
            if (ManagementManager.AffectionIncreasesCount < ManagementManager.MaxAffectionIncreasesCount && !_hasIncresedAffection)
            {
                int affectionLevel = GameManager.Instance.GetCharacterAffectionLevel(_characterInfo);
                _graphPicked = _dialogues[(affectionLevel + 1) % _dialogues.Length];
                _hasIncresedAffection = true;
            }
            else
            {
                _graphPicked = _dialogues[0];
            }
        }

        public void StartDialogue()
        {
            if (!DialogueController.Instance.IsRunning)
            {
                _isTalking = true;
                DialogueController.Instance.DialogueSetup(_graphPicked.Entry.Dialogue);
                DialogueController.Instance.DialogueStart();
                if (_camera != null)
                {
                    CameraManager.Instance.SwitchCamera(_camera);
                }
            }
        }

        private void OnDialogueEnd()
        {
            if (_isTalking)
            {
                if (_camera != null)
                {
                    CameraManager.Instance.DisableCamera(_camera);
                }

                if (ManagementManager.AffectionIncreasesCount < ManagementManager.MaxAffectionIncreasesCount)
                {
                    int affectionLevel = GameManager.Instance.GetCharacterAffectionLevel(_characterInfo);
                    if (affectionLevel < ManagementManager.MaxAffectionIncreasesCount)
                    {
                        GameManager.Instance.IncreaseCharacterAffectionLevel(_characterInfo);
                    }
                }

                _isTalking = false;
            }
        }
    }
}
