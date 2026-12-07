using RPG.Level;
using RPG.UI;
using UnityEngine;

namespace RPG.UI
{
    public class PlayTutorialButton : UIButtonHandler
    {
        [SerializeField] private LevelScriptable _tutorialLevel;

        protected override void OnClick()
        {
            ActionsManager.Instance.OnLevelSelected?.Invoke(_tutorialLevel);
            GameManager.ChangeScene(ScenesEnum.Tutorial);
        }
    }
}
