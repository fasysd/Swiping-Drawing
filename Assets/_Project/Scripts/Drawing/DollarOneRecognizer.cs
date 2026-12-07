using System;
using System.Collections.Generic;
using UnityEngine;

namespace Swiping.Drawing
{
    public struct GestureMatchResult
    {
        public GestureTemplateSO Template;
        public float Score;
    }

    public static class DollarOneRecognizer
    {
        public const int NumPoints = 64;
        public const float SquareSize = 250f;
        private static readonly float Diagonal = Mathf.Sqrt(SquareSize * SquareSize + SquareSize * SquareSize);
        private static readonly float HalfDiagonal = 0.5f * Diagonal;
        private static readonly float AngleRangeRad = 45f * Mathf.Deg2Rad;
        private static readonly float AnglePrecisionRad = 2f * Mathf.Deg2Rad;
        private static readonly float Phi = 0.5f * (-1f + Mathf.Sqrt(5f));

        public static List<GestureMatchResult> Recognize(
            IReadOnlyList<Vector2> rawCandidatePoints,
            IReadOnlyList<GestureTemplateSO> templates,
            float minAccuracyScore = 0.75f)
        {
            List<GestureMatchResult> results = new List<GestureMatchResult>();

            // Bước 1: Kiểm tra dữ liệu đầu vào hợp lệ
            if (rawCandidatePoints == null || rawCandidatePoints.Count < 2 || templates == null || templates.Count == 0)
            {
                return results;
            }

            // Bước 2: Tính đường chéo bounding box và khoảng hở đầu-cuối của nét vẽ gốc để kiểm tra Đóng/Mở
            float rawDiagonal = ComputeBoundingDiagonal(rawCandidatePoints);
            if (rawDiagonal <= 0.001f)
            {
                return results;
            }

            float endGap = Vector2.Distance(rawCandidatePoints[0], rawCandidatePoints[rawCandidatePoints.Count - 1]);
            float endGapRatio = endGap / rawDiagonal;

            // Bước 3: Chuẩn hóa nét vẽ theo 2 chiều (thuận và đảo ngược) để người chơi vẽ thuận/nghịch kim đồng hồ đều khớp
            List<Vector2> normalizedForward = Normalize(rawCandidatePoints);
            List<Vector2> reversedRaw = new List<Vector2>(rawCandidatePoints.Count);
            for (int i = rawCandidatePoints.Count - 1; i >= 0; i--)
            {
                reversedRaw.Add(rawCandidatePoints[i]);
            }

            List<Vector2> normalizedReversed = Normalize(reversedRaw);

            // Bước 4: So khớp lần lượt với từng GestureTemplateSO
            for (int i = 0; i < templates.Count; i++)
            {
                GestureTemplateSO template = templates[i];
                if (template == null)
                {
                    continue;
                }

                // Kiểm tra quy tắc hình khép kín
                if (template.RequireClosedShape && endGapRatio > template.MaxClosedGapRatio)
                {
                    continue;
                }

                IReadOnlyList<Vector2> templatePoints = template.GetNormalizedPoints();
                if (templatePoints == null || templatePoints.Count != NumPoints)
                {
                    continue;
                }

                float distForward = DistanceAtBestAngle(normalizedForward, templatePoints, -AngleRangeRad, AngleRangeRad, AnglePrecisionRad);
                float distReversed = DistanceAtBestAngle(normalizedReversed, templatePoints, -AngleRangeRad, AngleRangeRad, AnglePrecisionRad);
                float bestDistance = Mathf.Min(distForward, distReversed);

                float score = 1f - bestDistance / HalfDiagonal;
                if (score >= minAccuracyScore)
                {
                    results.Add(new GestureMatchResult
                    {
                        Template = template,
                        Score = score
                    });
                }
            }

            // Bước 5: Sắp xếp danh sách kết quả khớp giảm dần theo độ chính xác
            results.Sort((a, b) => b.Score.CompareTo(a.Score));
            return results;
        }

        public static List<Vector2> Normalize(IReadOnlyList<Vector2> rawPoints)
        {
            // Bước 1: Lấy mẫu lại thành 64 điểm cách đều
            List<Vector2> points = Resample(rawPoints, NumPoints);

            // Bước 2: Xoay về góc chuẩn theo tâm khối
            float indicativeAngle = IndicativeAngle(points);
            points = RotateBy(points, -indicativeAngle);

            // Bước 3: Co giãn về khung vuông 250x250
            points = ScaleTo(points, SquareSize);

            // Bước 4: Tịnh tiến tâm khối về gốc tọa độ (0, 0)
            points = TranslateTo(points, Vector2.zero);
            return points;
        }

        private static List<Vector2> Resample(IReadOnlyList<Vector2> inputPoints, int targetCount)
        {
            float pathLength = PathLength(inputPoints);
            float interval = pathLength / Mathf.Max(1, targetCount - 1);
            float accumulated = 0f;

            List<Vector2> src = new List<Vector2>(inputPoints);
            List<Vector2> dst = new List<Vector2>(targetCount) { src[0] };

            if (interval <= 0.00001f)
            {
                while (dst.Count < targetCount)
                {
                    dst.Add(src[0]);
                }

                return dst;
            }

            for (int i = 1; i < src.Count; i++)
            {
                float d = Vector2.Distance(src[i - 1], src[i]);
                if (accumulated + d >= interval)
                {
                    float t = (interval - accumulated) / d;
                    Vector2 q = Vector2.Lerp(src[i - 1], src[i], t);
                    dst.Add(q);
                    src.Insert(i, q);
                    accumulated = 0f;
                }
                else
                {
                    accumulated += d;
                }
            }

            while (dst.Count < targetCount)
            {
                dst.Add(src[src.Count - 1]);
            }

            return dst;
        }

        private static float IndicativeAngle(IReadOnlyList<Vector2> points)
        {
            Vector2 c = Centroid(points);
            return Mathf.Atan2(c.y - points[0].y, c.x - points[0].x);
        }

        private static List<Vector2> RotateBy(IReadOnlyList<Vector2> points, float radians)
        {
            Vector2 c = Centroid(points);
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            List<Vector2> rotated = new List<Vector2>(points.Count);

            for (int i = 0; i < points.Count; i++)
            {
                float dx = points[i].x - c.x;
                float dy = points[i].y - c.y;
                rotated.Add(new Vector2(
                    dx * cos - dy * sin + c.x,
                    dx * sin + dy * cos + c.y));
            }

            return rotated;
        }

        private static List<Vector2> ScaleTo(IReadOnlyList<Vector2> points, float size)
        {
            Rect box = BoundingBox(points);
            float width = Mathf.Max(box.width, 0.001f);
            float height = Mathf.Max(box.height, 0.001f);
            List<Vector2> scaled = new List<Vector2>(points.Count);

            for (int i = 0; i < points.Count; i++)
            {
                scaled.Add(new Vector2(
                    points[i].x * (size / width),
                    points[i].y * (size / height)));
            }

            return scaled;
        }

        private static List<Vector2> TranslateTo(IReadOnlyList<Vector2> points, Vector2 targetCenter)
        {
            Vector2 c = Centroid(points);
            List<Vector2> translated = new List<Vector2>(points.Count);

            for (int i = 0; i < points.Count; i++)
            {
                translated.Add(points[i] + targetCenter - c);
            }

            return translated;
        }

        private static float DistanceAtBestAngle(
            IReadOnlyList<Vector2> points,
            IReadOnlyList<Vector2> template,
            float fromAngle,
            float toAngle,
            float threshold)
        {
            float x1 = Phi * fromAngle + (1f - Phi) * toAngle;
            float f1 = DistanceAtAngle(points, template, x1);
            float x2 = (1f - Phi) * fromAngle + Phi * toAngle;
            float f2 = DistanceAtAngle(points, template, x2);

            while (Mathf.Abs(toAngle - fromAngle) > threshold)
            {
                if (f1 < f2)
                {
                    toAngle = x2;
                    x2 = x1;
                    f2 = f1;
                    x1 = Phi * fromAngle + (1f - Phi) * toAngle;
                    f1 = DistanceAtAngle(points, template, x1);
                }
                else
                {
                    fromAngle = x1;
                    x1 = x2;
                    f1 = f2;
                    x2 = (1f - Phi) * fromAngle + Phi * toAngle;
                    f2 = DistanceAtAngle(points, template, x2);
                }
            }

            return Mathf.Min(f1, f2);
        }

        private static float DistanceAtAngle(IReadOnlyList<Vector2> points, IReadOnlyList<Vector2> template, float radians)
        {
            List<Vector2> rotated = RotateBy(points, radians);
            return PathDistance(rotated, template);
        }

        private static float PathDistance(IReadOnlyList<Vector2> a, IReadOnlyList<Vector2> b)
        {
            int count = Mathf.Min(a.Count, b.Count);
            float sum = 0f;
            for (int i = 0; i < count; i++)
            {
                sum += Vector2.Distance(a[i], b[i]);
            }

            return sum / count;
        }

        private static float PathLength(IReadOnlyList<Vector2> points)
        {
            float len = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                len += Vector2.Distance(points[i - 1], points[i]);
            }

            return len;
        }

        private static Vector2 Centroid(IReadOnlyList<Vector2> points)
        {
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < points.Count; i++)
            {
                sum += points[i];
            }

            return sum / points.Count;
        }

        private static Rect BoundingBox(IReadOnlyList<Vector2> points)
        {
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;

            for (int i = 0; i < points.Count; i++)
            {
                Vector2 p = points[i];
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static float ComputeBoundingDiagonal(IReadOnlyList<Vector2> points)
        {
            Rect box = BoundingBox(points);
            return Mathf.Sqrt(box.width * box.width + box.height * box.height);
        }
    }
}
