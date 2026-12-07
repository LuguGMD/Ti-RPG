using System.Collections.Generic;
using UnityEngine;

namespace RPG.Combat.Preview
{
    public class ParabolaSegment
    {
        public readonly List<Vector3> GroundPoints = new List<Vector3>(6);
        public float ArcHeight;

        public bool IsMultiTileCurve => GroundPoints.Count > 2;

        public void SetTwoPoints(Vector3 start, Vector3 end, float arcHeight)
        {
            GroundPoints.Clear();
            GroundPoints.Add(start);
            GroundPoints.Add(end);
            ArcHeight = arcHeight;
        }

        public void SetPoints(List<Vector3> points, float arcHeight)
        {
            GroundPoints.Clear();
            for (int i = 0; i < points.Count; i++)
            {
                GroundPoints.Add(points[i]);
            }
            ArcHeight = arcHeight;
        }

        public Vector3 Evaluate(float t)
        {
            t = Mathf.Clamp01(t);
            Vector3 position = EvaluateGroundPath(t);
            position.y += 4f * ArcHeight * t * (1f - t);
            return position;
        }

        public float EstimateGroundLength()
        {
            int count = GroundPoints.Count;
            if (count < 2)
            {
                return 0f;
            }

            float length = 0f;
            for (int i = 1; i < count; i++)
            {
                length += Vector3.Distance(GroundPoints[i - 1], GroundPoints[i]);
            }
            return length;
        }

        public float EstimateArcLength()
        {
            int count = GroundPoints.Count;
            if (count < 2)
            {
                return 0f;
            }

            int subdivisions = Mathf.Max(6, (count - 1) * 6);
            float length = 0f;
            Vector3 previous = Evaluate(0f);

            for (int i = 1; i <= subdivisions; i++)
            {
                Vector3 current = Evaluate((float)i / subdivisions);
                length += Vector3.Distance(previous, current);
                previous = current;
            }

            return length;
        }

        private Vector3 EvaluateGroundPath(float t)
        {
            int count = GroundPoints.Count;
            if (count == 0)
            {
                return Vector3.zero;
            }

            if (count == 1)
            {
                return GroundPoints[0];
            }

            if (count == 2)
            {
                return Vector3.Lerp(GroundPoints[0], GroundPoints[1], t);
            }

            int segmentCount = count - 1;
            if (t >= 1f)
            {
                return GroundPoints[segmentCount];
            }

            float scaled = t * segmentCount;
            int idx = Mathf.Min(Mathf.FloorToInt(scaled), segmentCount - 1);
            float u = scaled - idx;

            Vector3 p1 = GroundPoints[idx];
            Vector3 p2 = GroundPoints[idx + 1];
            Vector3 p0 = idx > 0 ? GroundPoints[idx - 1] : (p1 + (p1 - p2));
            Vector3 p3 = (idx + 2 < count) ? GroundPoints[idx + 2] : (p2 + (p2 - p1));

            float u2 = u * u;
            float u3 = u2 * u;

            return 0.5f * (
                (2f * p1)
                + (-p0 + p2) * u
                + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2
                + (-p0 + 3f * p1 - 3f * p2 + p3) * u3
            );
        }
    }

    public class MovementArrowChain
    {
        public readonly List<ParabolaSegment> Segments = new List<ParabolaSegment>(4);
        private readonly List<ParabolaSegment> _segmentPool = new List<ParabolaSegment>(4);
        private int _poolCursor = 0;

        public Color HeadOutlineColor = Color.white;
        public Color TailOutlineColor = Color.white;
        public Color BodyColor = Color.white;
        public float WidthMultiplier = 1f;
        public bool IsSecondaryInteraction = false;

        public void Clear()
        {
            Segments.Clear();
            _poolCursor = 0;
            IsSecondaryInteraction = false;
        }

        public ParabolaSegment AddSegment()
        {
            ParabolaSegment segment;
            if (_poolCursor < _segmentPool.Count)
            {
                segment = _segmentPool[_poolCursor++];
                segment.GroundPoints.Clear();
                segment.ArcHeight = 0f;
            }
            else
            {
                segment = new ParabolaSegment();
                _segmentPool.Add(segment);
                _poolCursor++;
            }

            Segments.Add(segment);
            return segment;
        }
    }
}
