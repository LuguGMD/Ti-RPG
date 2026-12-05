using UnityEngine;
using UnityEngine.UI;

namespace RPG
{
    public class AffectionLevelIcon : MonoBehaviour
    {
        [SerializeField] private Sprite _activeIcon;
        [SerializeField] private Sprite _inactiveIcon;
        private Image _image;

        private void Awake()
        {
            _image = GetComponent<Image>();
        }

        public void SetActive(bool active)
        {
            _image.sprite = active ? _activeIcon : _inactiveIcon;
        }
    }
}
