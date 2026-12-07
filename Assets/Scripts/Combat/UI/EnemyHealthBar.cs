
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.Combat.UI
{
    public class EnemyHealthBar : MonoBehaviour
    {
        [SerializeField] private Slider _currentHealthSlider;
        [SerializeField] private Slider _previousHealthSlider;
        [SerializeField] private Slider _damagePreviewSlider;

        private float _delay = 0.5f;
        private float _currentHealthValue = 1f;

        public void UpdateHealth(float value)
        {
            _currentHealthValue = value;

            HideDamagePreview();

            _currentHealthSlider.DOKill();
            _previousHealthSlider.DOKill();

            _currentHealthSlider.DOValue(value, 0.2f);
            _previousHealthSlider.DOValue(value, 0.2f).SetDelay(_delay);
        }

        public void ShowDamagePreview(float predictedHealth)
        {
            _damagePreviewSlider.gameObject.SetActive(true);

            _damagePreviewSlider.value = _currentHealthValue;

            _currentHealthSlider.DOKill();
            _currentHealthSlider.value = Mathf.Clamp01(predictedHealth);
        }

        public void HideDamagePreview()
        {
            _damagePreviewSlider.gameObject.SetActive(false);

            _currentHealthSlider.DOKill();
            _currentHealthSlider.value = _currentHealthValue;
        }
    }
}
