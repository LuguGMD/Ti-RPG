using System.Collections.Generic;
using UnityEngine;

namespace RPG.Combat.Preview
{
    public struct ParabolaSegment
    {
        public Vector3 Start;
        public Vector3 End;
        public float ArcHeight;

        public ParabolaSegment(Vector3 start, Vector3 end, float arcHeight)
        {
            Start = start;
            End = end;
            ArcHeight = arcHeight;
        }

        public Vector3 Evaluate(float t)
        {
            Vector3 position = Vector3.Lerp(Start, End, t);
            position.y += 4f * ArcHeight * t * (1f - t);
            return position;
        }

        public float EstimateArcLength()
        {
            const int subdivisions = 6;
            float length = 0f;
            Vector3 previous = Start;

            for (int i = 1; i <= subdivisions; i++)
            {
                Vector3 current = Evaluate((float)i / subdivisions);
                length += Vector3.Distance(previous, current);
                previous = current;
            }

            return length;
        }
    }

    public class MovementArrowChain
    {
        public readonly List<ParabolaSegment> Segments = new List<ParabolaSegment>(4);
        public Color HeadOutlineColor = Color.white;
        public Color TailOutlineColor = Color.white;
        public Color BodyColor = new Color(0.95f, 0.95f, 0.95f, 1f);
        public float WidthMultiplier = 1f;
        public bool IsSecondaryInteraction = false;

        public void Clear()
        {
            Segments.Clear();
            IsSecondaryInteraction = false;
        }
    }
}
