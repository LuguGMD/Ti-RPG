using RPG.Save;
using UnityEngine;

namespace RPG.UI
{
    public class ResetSaveButton : PlayButton
    {
        protected override void OnClick()
        {
            SaveManager.ResetSave();

            SaveManager.SaveData.IsFirstTime = false;

            SaveManager.Instance.LoadAll();
            GameManager.ChangeScene(ScenesEnum.Tutorial);
        }
    }
}
