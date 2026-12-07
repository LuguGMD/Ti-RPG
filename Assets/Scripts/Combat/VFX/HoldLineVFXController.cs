using DG.Tweening;
using RPG.Combat.Grid;
using UnityEngine;

namespace RPG
{
    public class HoldLineVFXController : MonoBehaviour
    {
        [SerializeField] Transform smokeParticleSystem;
        [SerializeField] GameObject[] holdLineBarriers;
        [SerializeField] Vector2 powerMinMaxValues = new Vector2(2.87f, 20f);
        [SerializeField] float fadeInDuration = 0.3f;
        [SerializeField] float fadeOutDuration = 0.3f;
        [SerializeField] float brigthnessMaxValue = 10f;
        [SerializeField] float blinkDuration = 0.2f;
        int currentLineIndex;

        private void OnEnable()
        {
            ActionsManager.Instance.OnTryRotateLineStuck += Blink;
        }

        private void OnDisable()
        {
            ActionsManager.Instance.OnTryRotateLineStuck -= Blink;
        }

        public void Play(Transform enemy, int lineIndex)
        {
            currentLineIndex = lineIndex;

            smokeParticleSystem.position = enemy.position;
            smokeParticleSystem.rotation = enemy.rotation;

            transform.parent = MapManager.RowGameObjects[currentLineIndex].transform;


            for(int i = currentLineIndex; i <= currentLineIndex + 1; i++)
            {
                float randomRotation = Random.Range(0, 360);

                holdLineBarriers[i].transform.rotation = Quaternion.Euler(0,randomRotation,0);
                holdLineBarriers[i].SetActive(true);
                FadeIn(holdLineBarriers[i].GetComponent<Renderer>().material);
            }
        }

        public void Stop()
        {
            FadeOut();
            Destroy(gameObject, fadeOutDuration + 0.1f);
        }

        void FadeIn(Material barrierMaterial)
        {
            barrierMaterial.DOFloat(powerMinMaxValues.x, "_Power", fadeInDuration);
        }

        void FadeOut()
        {
            for (int i = currentLineIndex; i <= currentLineIndex + 1; i++)
            {
                Material barrierMaterial = holdLineBarriers[i].GetComponent<Renderer>().material;
                barrierMaterial.DOFloat(powerMinMaxValues.y, "_Power", fadeOutDuration);
            }
        }

        void Blink(int lineIndex)
        {
            for (int i = lineIndex; i<= lineIndex +1; i++)
            {
                Material barrierMaterial = holdLineBarriers[i].GetComponent<Renderer>().material;
                barrierMaterial.DOKill(true);
                barrierMaterial.DOFloat(brigthnessMaxValue, "_Brightness", blinkDuration).SetLoops(2,LoopType.Yoyo);
                barrierMaterial.DOFloat(powerMinMaxValues.x - 0.3f, "_Power", blinkDuration).SetLoops(2, LoopType.Yoyo);
            }
        }
    }
}
