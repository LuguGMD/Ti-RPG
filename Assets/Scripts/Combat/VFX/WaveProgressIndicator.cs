using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
using RPG.Combat.Wave;

namespace RPG.Combat
{
    public class WaveProgressIndicator : MonoBehaviour
    {
        [SerializeField] private List<SplineContainer> _audienceLines = new();

        [Header("Materiais de progresso")]
        [SerializeField] private Material _winningMaterial;  // personagens > inimigos
        [SerializeField] private Material _drawMaterial;     // personagens == inimigos
        [SerializeField] private Material _losingMaterial;   // personagens < inimigos

        [Header("Transição")]
        [SerializeField, Min(0.01f)] private float _transitionDuration = 1.2f;
        [SerializeField, Min(0.01f)] private float _recolorDuration = 0.5f;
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
            {
                _currentLine = PickNextLine();

                if (_currentLine == null)
                    return;

                _currentLine.Begin(_transitionDuration, _recolorDuration);
            }

            if (!_currentLine.Tick(Time.deltaTime))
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
                line.SetWanted(false, null, instant: true);

            _currentLine = null;
            _gapTimer = 0f;
        }

        #endregion

        private void OnTurnPassed() => Refresh(instant: false);

        private void Refresh(bool instant)
        {
            int activeCount = GetActiveLinesCount();
            Material progressMaterial = GetCurrentProgressMaterial();

            for (int i = 0; i < _lines.Count; i++)
                _lines[i].SetWanted(i < activeCount, progressMaterial, instant);

            if (instant)
            {
                _currentLine = null;
                _gapTimer = 0f;
            }
        }

        private Material GetCurrentProgressMaterial()
        {
            if (CombatManager.Instance == null)
                return _drawMaterial;

            int characters = CombatManager.RemainingCharacters.Count;
            int enemies = CombatManager.RemainingEnemies.Count;

            Material result;

            if (characters > enemies)
                result = _winningMaterial;
            else if (characters < enemies)
                result = _losingMaterial;
            else
                result = _drawMaterial;

            return result != null ? result : _drawMaterial;
        }

        private AudienceLine PickNextLine()
        {
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i].NeedsRecolor)
                    return _lines[i];
            }

            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i].NeedsActivate)
                    return _lines[i];
            }

            for (int i = _lines.Count - 1; i >= 0; i--)
            {
                if (_lines[i].NeedsDeactivate)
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
                    _lines.Add(new AudienceLine(spline));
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
            private enum Kind { None, Activate, Recolor, Deactivate }

            private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
            private static readonly int ColorId = Shader.PropertyToID("_Color");

            private readonly MeshRenderer[] _renderers;
            private readonly Material[] _originalMaterials;
            private readonly Color[] _originalColors;
            private readonly Color[] _shownColors;
            private readonly Color[] _startColors;
            private readonly Color[] _endColors;
            private readonly MaterialPropertyBlock _block = new();

            private bool _lit;
            private Material _litMaterial;

            private bool _wantLit;
            private Material _wantMaterial;

            private Kind _running = Kind.None;
            private Material _runningMaterial;
            private float _t;
            private float _duration;
            private int _colorProperty;
            private bool _progressApplied;

            private bool IsRunning => _running != Kind.None;

            public bool NeedsActivate => !IsRunning && _wantLit && !_lit;
            public bool NeedsRecolor => !IsRunning && _wantLit && _lit && _wantMaterial != _litMaterial;
            public bool NeedsDeactivate => !IsRunning && !_wantLit && _lit;

            public AudienceLine(SplineContainer container)
            {
                _renderers = container.GetComponentsInChildren<MeshRenderer>();

                int count = _renderers.Length;
                _originalMaterials = new Material[count];
                _originalColors = new Color[count];
                _shownColors = new Color[count];
                _startColors = new Color[count];
                _endColors = new Color[count];

                for (int i = 0; i < count; i++)
                {
                    Material[] shared = _renderers[i].sharedMaterials;
                    Material original = shared.Length > 0 ? shared[0] : null;

                    _originalMaterials[i] = original;
                    _originalColors[i] = ReadColor(original, Color.white);
                    _shownColors[i] = _originalColors[i];
                }
            }

            public void SetWanted(bool active, Material material, bool instant)
            {
                _wantLit = active;
                _wantMaterial = active ? material : null;

                if (instant)
                    ApplyInstant();
            }

            public bool Begin(float fadeDuration, float recolorDuration)
            {
                if (NeedsActivate)
                {
                    _running = Kind.Activate;
                    _runningMaterial = _wantMaterial;
                    _duration = fadeDuration;

                    Prepare(_runningMaterial);
                    SwapMaterial(_runningMaterial);
                    FillEnd(_progressColor);
                }
                else if (NeedsRecolor)
                {
                    _running = Kind.Recolor;
                    _runningMaterial = _wantMaterial;
                    _duration = recolorDuration;

                    Prepare(_runningMaterial);
                    SwapMaterial(_runningMaterial);
                    FillEnd(_progressColor);
                }
                else if (NeedsDeactivate)
                {
                    _running = Kind.Deactivate;
                    _runningMaterial = _litMaterial;
                    _duration = fadeDuration;

                    Prepare(_runningMaterial);
                    System.Array.Copy(_originalColors, _endColors, _endColors.Length);
                }
                else
                {
                    return false;
                }

                System.Array.Copy(_shownColors, _startColors, _startColors.Length);
                _t = 0f;
                Evaluate(0f);
                return true;
            }

            public bool Tick(float deltaTime)
            {
                if (!IsRunning)
                    return false;

                _t = Mathf.MoveTowards(_t, 1f, deltaTime / _duration);
                Evaluate(_t);

                if (_t < 1f)
                    return true;

                Finish();
                return false;
            }

            private void Finish()
            {
                if (_running == Kind.Deactivate)
                {
                    RestoreOriginals();
                    _lit = false;
                    _litMaterial = null;
                }
                else
                {
                    _lit = true;
                    _litMaterial = _runningMaterial;
                }

                _running = Kind.None;
                _runningMaterial = null;
            }

            private void ApplyInstant()
            {
                _running = Kind.None;
                _runningMaterial = null;

                if (_wantLit)
                {
                    Prepare(_wantMaterial);
                    SwapMaterial(_wantMaterial);
                    FillEnd(_progressColor);
                    System.Array.Copy(_endColors, _startColors, _startColors.Length);
                    Evaluate(1f);

                    _lit = true;
                    _litMaterial = _wantMaterial;
                }
                else
                {
                    RestoreOriginals();
                    _lit = false;
                    _litMaterial = null;
                }
            }

            private void Evaluate(float t)
            {
                float smooth = Mathf.SmoothStep(0f, 1f, t);

                for (int i = 0; i < _renderers.Length; i++)
                {
                    Color color = Color.Lerp(_startColors[i], _endColors[i], smooth);
                    _shownColors[i] = color;

                    _block.Clear();
                    _block.SetColor(_colorProperty, color);
                    _renderers[i].SetPropertyBlock(_block, 0);
                }
            }

            private Color _progressColor;

            private void Prepare(Material material)
            {
                _colorProperty = material.HasProperty(BaseColorId) ? BaseColorId : ColorId;
                _progressColor = ReadColor(material, Color.white);
            }

            private void FillEnd(Color color)
            {
                for (int i = 0; i < _endColors.Length; i++)
                    _endColors[i] = color;
            }

            private void SwapMaterial(Material material)
            {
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

            private void RestoreOriginals()
            {
                System.Array.Copy(_originalColors, _shownColors, _shownColors.Length);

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

            private static Color ReadColor(Material material, Color fallback)
            {
                if (material == null)
                    return fallback;

                if (material.HasProperty(BaseColorId))
                    return material.GetColor(BaseColorId);

                if (material.HasProperty(ColorId))
                    return material.GetColor(ColorId);

                return fallback;
            }
        }
    }
}