using System.Collections.Generic;
using UnityEngine;

namespace RPG.Combat.Preview
{
    [RequireComponent(typeof(LineRenderer))]
    public class MovementArrowRenderer : MonoBehaviour
    {
        // ArrowLineRenderer.shadergraph computes Alpha via Step(0.1, OutputColor.b),
        // so keeping the blue channel slightly above 0.1 prevents yellow/green/orange outlines from clipping.
        private const float MinShaderVisibleBlue = 0.11f;
        private static readonly int BodyColorShaderId = Shader.PropertyToID("_BodyColor");

        [SerializeField] private LineRenderer _lineRenderer;

        private readonly List<Vector3> _pointBuffer = new List<Vector3>(64);
        private Vector3[] _positionsArray = new Vector3[64];
        private MaterialPropertyBlock _propertyBlock;
        private Gradient _gradient;
        private readonly GradientColorKey[] _colorKeys = new GradientColorKey[2];
        private readonly GradientAlphaKey[] _alphaKeys = new GradientAlphaKey[2];

        public LineRenderer LineRenderer => _lineRenderer;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_lineRenderer == null)
            {
                _lineRenderer = GetComponent<LineRenderer>();
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            if (_gradient == null)
            {
                _gradient = new Gradient();
                _alphaKeys[0] = new GradientAlphaKey(1f, 0f);
                _alphaKeys[1] = new GradientAlphaKey(1f, 1f);
            }
        }

        public void PrepareForWorldSpace()
        {
            EnsureInitialized();
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;
            _lineRenderer.useWorldSpace = true;
            _lineRenderer.textureMode = LineTextureMode.Tile;
        }

        public void RenderChain(
            MovementArrowChain chain,
            int minSamplesPerSegment = 20,
            int maxSamplesPerSegment = 56,
            float samplesPerMeter = 7f)
        {
            if (chain == null || chain.Segments.Count == 0)
            {
                Hide();
                return;
            }

            PrepareForWorldSpace();
            _pointBuffer.Clear();

            // ArrowLineRenderer places UV.x = 0 (the arrowhead tip) at index 0 and the tail at the last index.
            // Sample from the final destination backward to the character/entity origin.
            for (int segIndex = chain.Segments.Count - 1; segIndex >= 0; segIndex--)
            {
                ParabolaSegment segment = chain.Segments[segIndex];
                float arcLength = segment.EstimateArcLength();
                int steps = Mathf.Clamp(
                    Mathf.CeilToInt(arcLength * samplesPerMeter),
                    minSamplesPerSegment,
                    maxSamplesPerSegment
                );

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

            if (_positionsArray.Length < pointCount)
            {
                _positionsArray = new Vector3[Mathf.NextPowerOfTwo(pointCount)];
            }

            for (int i = 0; i < pointCount; i++)
            {
                _positionsArray[i] = _pointBuffer[i];
            }

            ApplyVisualStyle(chain);

            _lineRenderer.positionCount = pointCount;
            _lineRenderer.SetPositions(_positionsArray);
            _lineRenderer.enabled = true;

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }

        public void Hide()
        {
            if (_lineRenderer != null)
            {
                _lineRenderer.enabled = false;
            }

            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void ApplyVisualStyle(MovementArrowChain chain)
        {
            Color headColor = EnsureShaderVisibleColor(chain.HeadOutlineColor);
            Color tailColor = EnsureShaderVisibleColor(chain.TailOutlineColor);
            Color bodyColor = EnsureShaderVisibleColor(chain.BodyColor);

            _colorKeys[0] = new GradientColorKey(headColor, 0f);
            _colorKeys[1] = new GradientColorKey(tailColor, 1f);
            _gradient.SetKeys(_colorKeys, _alphaKeys);

            _lineRenderer.colorGradient = _gradient;
            _lineRenderer.widthMultiplier = chain.WidthMultiplier;

            _lineRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(BodyColorShaderId, bodyColor);
            _lineRenderer.SetPropertyBlock(_propertyBlock);
        }

        private static Color EnsureShaderVisibleColor(Color color)
        {
            if (color.b < MinShaderVisibleBlue)
            {
                color.b = MinShaderVisibleBlue;
            }
            color.a = 1f;
            return color;
        }
    }
}
