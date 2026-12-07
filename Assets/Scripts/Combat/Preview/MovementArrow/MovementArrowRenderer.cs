using System.Collections.Generic;
using UnityEngine;

namespace RPG.Combat.Preview
{
    [RequireComponent(typeof(LineRenderer))]
    public class MovementArrowRenderer : MonoBehaviour
    {
        [SerializeField] private LineRenderer _lineRenderer;

        private List<Vector3> _pointBuffer = new List<Vector3>();
        private Vector3[] _positions = new Vector3[64];
        private Material _material;
        private Gradient _gradient;
        private GradientColorKey[] _colorKeys = new GradientColorKey[2];
        private GradientAlphaKey[] _alphaKeys = new GradientAlphaKey[2];

        #region Properties

        public LineRenderer LineRenderer { get { return _lineRenderer; } }

        #endregion

        private void Awake()
        {
            Init();
        }

        private void OnDestroy()
        {
            if (_material != null)
            {
                Destroy(_material);
            }
        }

        private void Init()
        {
            if (_lineRenderer == null)
                _lineRenderer = GetComponent<LineRenderer>();

            if (_material == null && _lineRenderer != null && _lineRenderer.sharedMaterial != null)
                _material = _lineRenderer.material;

            if (_gradient == null)
            {
                _gradient = new Gradient();
                _alphaKeys[0] = new GradientAlphaKey(1f, 0f);
                _alphaKeys[1] = new GradientAlphaKey(1f, 1f);
            }
        }

        public void RenderChain(MovementArrowChain chain, int minSamples = 24, int maxSamples = 96, float samplesPerMeter = 8f)
        {
            if (chain == null || chain.Segments.Count == 0)
            {
                Hide();
                return;
            }

            Init();
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;
            _lineRenderer.useWorldSpace = true;
            _lineRenderer.textureMode = LineTextureMode.Tile;

            _pointBuffer.Clear();

            for (int segIndex = chain.Segments.Count - 1; segIndex >= 0; segIndex--)
            {
                ParabolaSegment segment = chain.Segments[segIndex];
                if (segment.GroundPoints.Count < 2) continue;

                float arcLength = segment.EstimateArcLength();
                int steps = Mathf.Clamp(Mathf.CeilToInt(arcLength * samplesPerMeter), minSamples, maxSamples);
                int startStep = segIndex == chain.Segments.Count - 1 ? steps : steps - 1;

                for (int step = startStep; step >= 0; step--)
                {
                    float t = (float)step / steps;
                    _pointBuffer.Add(segment.Evaluate(t));
                }
            }

            int pointCount = _pointBuffer.Count;
            if (pointCount < 2)
            {
                Hide();
                return;
            }

            if (_positions.Length < pointCount)
            {
                _positions = new Vector3[Mathf.NextPowerOfTwo(pointCount)];
            }

            for (int i = 0; i < pointCount; i++)
            {
                _positions[i] = _pointBuffer[i];
            }

            SetColors(chain);

            _lineRenderer.positionCount = pointCount;
            _lineRenderer.SetPositions(_positions);
            _lineRenderer.enabled = true;

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (_lineRenderer != null)
                _lineRenderer.enabled = false;

            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        private void SetColors(MovementArrowChain chain)
        {
            Color headColor = chain.HeadOutlineColor;
            headColor.a = 1f;

            Color tailColor = chain.TailOutlineColor;
            tailColor.a = 1f;

            Color bodyColor = chain.BodyColor;
            bodyColor.a = 1f;

            _colorKeys[0] = new GradientColorKey(headColor, 0f);
            _colorKeys[1] = new GradientColorKey(tailColor, 1f);
            _gradient.SetKeys(_colorKeys, _alphaKeys);

            _lineRenderer.colorGradient = _gradient;
            _lineRenderer.widthMultiplier = chain.WidthMultiplier;

            if (_material != null)
            {
                _material.SetColor("_BodyColor", bodyColor);
            }
        }
    }
}
