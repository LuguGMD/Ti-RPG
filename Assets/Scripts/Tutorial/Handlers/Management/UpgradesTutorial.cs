using UnityEngine;

namespace RPG.Tutorial.Handlers
{
    public class UpgradesTutorial : TutorialHandler
    {
        private void Start()
        {
            CheckCompletion();
        }

        public override void SubscribeCallbacks()
        {
            ActionsManager.Instance.OnCoinsAmountChanged += CheckCompletion;
        }

        public override void UnsubscribeCallbacks()
        {
            ActionsManager.Instance.OnCoinsAmountChanged -= CheckCompletion;
        }

        private void CheckCompletion()
        {
            if (GameManager.Coins >= 1)
            {
                Show();
            }
        }
    }
}
