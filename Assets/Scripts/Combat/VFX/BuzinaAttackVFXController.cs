using UnityEngine;
using DG.Tweening;
using System.Collections;

namespace RPG
{
    public class BuzinaAttackVFXController : MonoBehaviour
    {
        [SerializeField] float fadeInDuration = 0.1f;
        [SerializeField] float fadeInDelay = 0.2f;
        [SerializeField] float fadeOutDuration = 0.4f;

        [SerializeField] ParticleSystem specsParticleSystem;
        [SerializeField] Renderer[] windConeRenderers;

        Sequence windFadeInSequence;

        public void Play()
        {
            windFadeInSequence = DOTween.Sequence();

            windFadeInSequence.Append(windConeRenderers[0].material.DOFloat(1, "_FadeIn", fadeInDuration))
                .AppendInterval(fadeInDelay)
                .Append(windConeRenderers[1].material.DOFloat(1, "_FadeIn", fadeInDuration))
                .AppendInterval(fadeInDelay)
                .Append(windConeRenderers[2].material.DOFloat(1, "_FadeIn", fadeInDuration));

            ParticleSystem.EmissionModule emission = specsParticleSystem.emission;

            StartCoroutine("IncreaseEmissionOverTime");
            windFadeInSequence.Play();
        }

        public void Stop()
        {
            windFadeInSequence.Kill();

            windConeRenderers[0].material.DOFloat(1, "_FadeOut", fadeOutDuration);
            windConeRenderers[1].material.DOFloat(1, "_FadeOut", fadeOutDuration);
            windConeRenderers[2].material.DOFloat(1, "_FadeOut", fadeOutDuration);

            StopCoroutine("IncreaseEmissionOverTime");
            GetComponent<ParticleSystem>().Stop(true);
        }

        IEnumerator IncreaseEmissionOverTime()
        {
            float t = 0;
            var emission = specsParticleSystem.emission;

            while(t <= 1f)
            {
                emission.rateOverTime = Mathf.Lerp(5, 20, t);

                t += Time.deltaTime;
                yield return null;
            }
        }
    }
}
