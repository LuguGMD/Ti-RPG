using RPG.Combat;
using UnityEngine;

namespace RPG.Save
{
    [System.Serializable]
    public class GameManagerData
    {
        public int Coins = 1;
        public string[] CompletedChallenges;
        public string[] CompletedLevels;
        public int[] CharactersAffectionLevel = new int[5];
    }
}
