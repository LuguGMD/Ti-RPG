
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI
{
    public class UpgradeLockAnimator : MonoBehaviour
    {
        [Header("Animação")]
        [SerializeField, Min(0f)] private float _shakeDuration = 0.35f;
        [SerializeField, Min(0f)] private float _shakeStrength = 12f;
        [SerializeField, Min(1)] private int _vibrato = 20;
        [SerializeField, Min(0f)] private float _disappearDuration = 0.3f;

        private RectTransform _rectTransform;
        private Image _image;
        private Sequence _sequence;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _image = GetComponent<Image>();
        }

        public void PlayUnlockAnimation()
        {
            _sequence?.Kill();

            _rectTransform.DOKill();
            _image.DOKill();

            _rectTransform.localRotation = Quaternion.identity;
            _rectTransform.localScale = Vector3.one;

            Color color = _image.color;
            color.a = 1f;
            _image.color = color;

            _image.enabled = true;

            _sequence = DOTween.Sequence();

            _sequence.Append(
                _rectTransform.DOShakeRotation(
                    _shakeDuration,
                    new Vector3(0f, 0f, _shakeStrength),
                    _vibrato,
                    0f
                )
            );

            _sequence.Append(
                _rectTransform.DOScale(0f, _disappearDuration)
                    .SetEase(Ease.InBack)
            );

            _sequence.Join(
                _image.DOFade(0f, _disappearDuration)
            );

            _sequence.OnComplete(() =>
            {
                _image.enabled = false;
            });
        }

        private void OnDestroy()
        {
            _sequence?.Kill();
            transform.DOKill();
        }
    }
}
