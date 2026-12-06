using JetBrains.Annotations;
using UnityEngine;

namespace RPG.Save
{
    public class GameManagerAdapter : SaveAdapter<GameManager>
    {
        public override void ClassToData(GameManager classSave)
        {
            GameManagerData dataSave = SaveManager.SaveData.GameManagerData;
            dataSave.Coins = GameManager.Coins;

            dataSave.CompletedChallenges = GameManager.CompletedChallenges.ToArray();
            dataSave.CompletedLevels = GameManager.CompletedLevels.ToArray();
            dataSave.CharactersAffectionLevel = GameManager.CharactersAffectionLevel;
        }

        public override void DataToClass(GameManager classSave)
        {
            GameManagerData dataSave = SaveManager.SaveData.GameManagerData;
            classSave.SetCoins(dataSave.Coins);

            if(dataSave.CompletedChallenges != null)
            {
                foreach(string challengeKey in dataSave.CompletedChallenges) 
                { 
                    GameManager.Instance.CompleteChallenge(challengeKey);
                }
            }

            if (dataSave.CompletedLevels != null)
            {
                foreach (string challengeKey in dataSave.CompletedLevels)
                {
                    GameManager.Instance.CompleteLevel(challengeKey);
                }
            }

            if(dataSave.CharactersAffectionLevel != null)
            {
                for (int i = 0; i < dataSave.CharactersAffectionLevel.Length; i++)
                {
                    GameManager.Instance.SetCharacterAffectionLevel(i, dataSave.CharactersAffectionLevel[i]);
                }
            }
        }
    }
}
