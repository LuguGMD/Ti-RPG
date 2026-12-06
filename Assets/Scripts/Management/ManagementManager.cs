using Lugu.Singleton;
using UnityEngine;

namespace RPG.Management
{
    public class ManagementManager : SingletonMono<ManagementManager>
    {
        private bool _isInteractionRunning = false;
        private int affectionIncreasesCount = 0;

        public readonly static int MaxAffectionIncreasesCount = 3;

        #region Properties

        public static bool IsInteractionRunning { get { return Instance._isInteractionRunning; } }
        public static int AffectionIncreasesCount { get { return Instance.affectionIncreasesCount; } }

        #endregion

        private void OnEnable()
        {
            ActionsManager.Instance.OnDialogueStart += StartInteraction;
            ActionsManager.Instance.OnDialogueEnd += EndInteraction;
            ActionsManager.Instance.OnUpgradePanelOpen += StartInteraction;
            ActionsManager.Instance.OnUpgradePanelClose += EndInteraction;
            ActionsManager.Instance.OnCharacterAffectionIncreased += OnCharacterAffectionIncreased;
        }

        private void OnDisable()
        {
            ActionsManager.Instance.OnDialogueStart -= StartInteraction;
            ActionsManager.Instance.OnDialogueEnd -= EndInteraction;
            ActionsManager.Instance.OnUpgradePanelOpen -= StartInteraction;
            ActionsManager.Instance.OnUpgradePanelClose -= EndInteraction;
            ActionsManager.Instance.OnCharacterAffectionIncreased -= OnCharacterAffectionIncreased;
        }

        private void StartInteraction()
        {
            _isInteractionRunning = true;
        }

        private void EndInteraction()
        {
            _isInteractionRunning = false;
        }

        private void OnCharacterAffectionIncreased()
        {
            affectionIncreasesCount++;
        }
    }
}
