using RPG.Combat;
using System.Linq;
using UnityEngine;

namespace RPG
{
    public class CharacterAffectionHandler : MonoBehaviour
    {
        [SerializeField] private CharacterScriptable _characterInfo;

        #region Properties

        public int AffectionLevel { get { return GameManager.CharactersAffectionLevel[GameManager.AvailableCharacters.ToList().IndexOf(_characterInfo)]; } }

        #endregion

        public float GetMotivationBonus()
        {
            return AffectionLevel * 0.1f;
        }

        public float GetDamageBonus()
        {
            return 1 + AffectionLevel * 0.5f;
        }
    }
}
