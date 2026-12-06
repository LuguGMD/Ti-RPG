using RPG.Dialogue;
using UnityEngine;

namespace RPG.Management.Interaction
{
    public class UpgradeStand : MonoBehaviour, IInteractable
    {
        [SerializeField] private RectTransform _progressionCanvas;
        [SerializeField] private DialogueGraphRuntime[] _dialogues;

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
            if (_graphPicked == null)
            {
                if (GameManager.CompletedLevels.Contains("Level01"))
                {
                    _graphPicked = _dialogues[1];
                }
                else
                {
                    _graphPicked = _dialogues[0];
                }
            }
            else if (_graphPicked != _dialogues[0])
            {
                _graphPicked = _dialogues[0];
            }
        }

        public void StartDialogue()
        {
            if (!DialogueController.Instance.IsRunning && !_isTalking)
            {
                _isTalking = true;
                DialogueController.Instance.DialogueSetup(_graphPicked.Entry.Dialogue);
                DialogueController.Instance.DialogueStart();
            }
        }

        private void OnDialogueEnd()
        {
            Invoke(nameof(HardCoded), 0.01f);
        }

        private void HardCoded()
        {
            OpenUpgradePanel();
        }

        private void OpenUpgradePanel()
        {
            _progressionCanvas.gameObject.SetActive(true);
            ActionsManager.Instance.OnUpgradePanelOpen?.Invoke();

        }

        public void CloseUpgradePanel()
        {
            _progressionCanvas.gameObject.SetActive(false);
            ActionsManager.Instance.OnUpgradePanelClose?.Invoke();
            _isTalking = false;
        }
    }
}
