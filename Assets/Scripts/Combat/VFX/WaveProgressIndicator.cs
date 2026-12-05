using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
using RPG.Combat.Wave;

namespace RPG.Combat
{
    public class WaveProgressIndicator : MonoBehaviour
    {
        [SerializeField] private List<SplineContainer> _audienceLines = new();
        [SerializeField] private Material _progressMaterial;

        [Header("Transição")]
        [SerializeField, Min(0.01f)] private float _transitionDuration = 1.2f;
        [SerializeField, Min(0f)] private float _delayBetweenLines = 0.1f;

        private readonly List<AudienceLine> _lines = new();
        private AudienceLine _currentLine;
        private float _gapTimer;

        private void Start()
        {
            if (_audienceLines.Count == 0)
                _audienceLines = FindAudienceLines();

            BuildLines();
            Refresh(instant: true);
        }

        private void OnEnable()
        {
            if (ActionsManager.Instance != null)
                ActionsManager.Instance.OnTurnPassed += OnTurnPassed;
        }

        private void OnDisable()
        {
            if (ActionsManager.Instance != null)
                ActionsManager.Instance.OnTurnPassed -= OnTurnPassed;
        }

        private void Update()
        {
            if (_gapTimer > 0f)
            {
                _gapTimer -= Time.deltaTime;
                return;
            }

            if (_currentLine == null)
                _currentLine = PickNextLine();

            if (_currentLine == null)
                return;

            bool stillAnimating = _currentLine.Tick(Time.deltaTime, _transitionDuration);

            if (!stillAnimating)
            {
                _currentLine = null;
                _gapTimer = _delayBetweenLines;
            }
        }

        #region Public API

        public float GetWaveProgressPercentage()
        {
            if (WaveManager.Instance == null || GameManager.SelectedLevel == null)
                return 0f;

            WaveInfo[] waves = GameManager.SelectedLevel.Waves;
            if (waves == null || waves.Length == 0)
                return 0f;

            return (float)WaveManager.Instance.GetSpawnedWavesCount() / waves.Length;
        }

        public int GetActiveLinesCount()
        {
            int total = _lines.Count;
            int active = Mathf.FloorToInt(GetWaveProgressPercentage() * total);
            return Mathf.Clamp(active, 0, total);
        }

        public void ResetMaterials()
        {
            foreach (AudienceLine line in _lines)
                line.SetTarget(false, instant: true);

            _currentLine = null;
            _gapTimer = 0f;
        }

        #endregion

        private void OnTurnPassed() => Refresh(instant: false);

        private void Refresh(bool instant)
        {
            int activeCount = GetActiveLinesCount();

            for (int i = 0; i < _lines.Count; i++)
                _lines[i].SetTarget(i < activeCount, instant);

            if (instant)
            {
                _currentLine = null;
                _gapTimer = 0f;
            }
        }

        private AudienceLine PickNextLine()
        {
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i].IsActivating)
                    return _lines[i];
            }

            for (int i = _lines.Count - 1; i >= 0; i--)
            {
                if (_lines[i].IsDeactivating)
                    return _lines[i];
            }

            return null;
        }

        private void BuildLines()
        {
            _lines.Clear();

            foreach (SplineContainer spline in _audienceLines)
            {
                if (spline != null)
                    _lines.Add(new AudienceLine(spline, _progressMaterial));
            }
        }

        private static List<SplineContainer> FindAudienceLines()
        {
            var result = new List<SplineContainer>();

            foreach (SplineContainer spline in FindObjectsByType<SplineContainer>(FindObjectsSortMode.None))
            {
                if (spline.name.Contains("NPCSpline") || spline.name.Contains("Audience"))
                    result.Add(spline);
            }

            result.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return result;
        }

        private sealed class AudienceLine
        {
            private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
            private static readonly int ColorId = Shader.PropertyToID("_Color");  

            private readonly MeshRenderer[] _renderers;
            private readonly Material[] _originalMaterials;
            private readonly Color[] _originalColors;
            private readonly Material _progressMaterial;
            private readonly Color _progressColor;
            private readonly int _colorProperty;
            private readonly MaterialPropertyBlock _block = new();

            private float _current;  
            private float _target;
            private bool _progressApplied;

            public bool IsActivating => _target > _current;
            public bool IsDeactivating => _target < _current;

            public AudienceLine(SplineContainer container, Material progressMaterial)
            {
                _progressMaterial = progressMaterial;
                _colorProperty = ResolveColorProperty(progressMaterial);
                _progressColor = ReadColor(progressMaterial, Color.white);

                _renderers = container.GetComponentsInChildren<MeshRenderer>();
                _originalMaterials = new Material[_renderers.Length];
                _originalColors = new Color[_renderers.Length];

                for (int i = 0; i < _renderers.Length; i++)
                {
                    Material[] shared = _renderers[i].sharedMaterials;
                    Material original = shared.Length > 0 ? shared[0] : null;

                    _originalMaterials[i] = original;
                    _originalColors[i] = ReadColor(original, Color.white);
                }
            }

            public void SetTarget(bool active, bool instant)
            {
                _target = active ? 1f : 0f;

                if (instant)
                {
                    _current = _target;
                    Apply();
                }
            }

            public bool Tick(float deltaTime, float duration)
            {
                if (Mathf.Approximately(_current, _target))
                    return false;

                _current = Mathf.MoveTowards(_current, _target, deltaTime / duration);
                Apply();

                return !Mathf.Approximately(_current, _target);
            }

            private void Apply()
            {
                if (_current <= 0f)
                {
                    RestoreOriginals();
                    return;
                }

                if (!_progressApplied)
                    SwapMaterial(_progressMaterial);

                float t = Mathf.SmoothStep(0f, 1f, _current);

                for (int i = 0; i < _renderers.Length; i++)
                {
                    _block.Clear();
                    _block.SetColor(_colorProperty, Color.Lerp(_originalColors[i], _progressColor, t));
                    _renderers[i].SetPropertyBlock(_block, 0);
                }
            }

            private void RestoreOriginals()
            {
                if (!_progressApplied)
                    return;

                _progressApplied = false;

                for (int i = 0; i < _renderers.Length; i++)
                {
                    _renderers[i].SetPropertyBlock(null, 0);

                    if (_originalMaterials[i] == null)
                        continue;

                    Material[] materials = _renderers[i].sharedMaterials;
                    if (materials.Length == 0)
                        continue;

                    materials[0] = _originalMaterials[i];
                    _renderers[i].sharedMaterials = materials;
                }
            }

            private void SwapMaterial(Material material)
            {
                if (material == null)
                    return;

                _progressApplied = true;

                for (int i = 0; i < _renderers.Length; i++)
                {
                    Material[] materials = _renderers[i].sharedMaterials;
                    if (materials.Length == 0)
                        continue;

                    materials[0] = material;
                    _renderers[i].sharedMaterials = materials;
                }
            }

            private static int ResolveColorProperty(Material material)
            {
                if (material != null && material.HasProperty(BaseColorId))
                    return BaseColorId;

                return ColorId;
            }

            private Color ReadColor(Material material, Color fallback)
            {
                return material != null && material.HasProperty(_colorProperty)
                    ? material.GetColor(_colorProperty)
                    : fallback;
            }
        }
    }
}