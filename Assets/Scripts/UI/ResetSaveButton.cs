using RPG.Level;
using RPG.Save;
using UnityEngine;

namespace RPG.UI
{
    public class ResetSaveButton : PlayButton
    {
        [SerializeField] private LevelScriptable _tutorialLevel;

        protected override void OnClick()
        {
            SaveManager.ResetSave();

            SaveManager.SaveData.IsFirstTime = false;

            SaveManager.Instance.LoadAll();
            ActionsManager.Instance.OnLevelSelected?.Invoke(_tutorialLevel);
            GameManager.ChangeScene(ScenesEnum.Tutorial);
        }
    }
}
