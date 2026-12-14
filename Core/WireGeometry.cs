using System;
using System.Collections.Generic;

namespace WireTypePainter
{
    internal enum WireSegKind
    {
        Line = 0,
        Bezier = 1,
        Arc = 2
    }

    /// <summary>
    /// Отрезок пути без GDI+. Линия: A,B → C,D. Безье: четыре точки A..H.
    /// Дуга: прямоугольник A,B,C,D и углы E,F, как у AddArc.
    /// </summary>
    internal struct WireSeg
    {
        public WireSegKind Kind;
        public float A, B, C, D, E, F, G, H;

        public static WireSeg Line(float x0, float y0, float x1, float y1)
        {
            var s = new WireSeg();
            s.Kind = WireSegKind.Line;
            s.A = x0; s.B = y0; s.C = x1; s.D = y1;
            return s;
        }

        public static WireSeg Bezier(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3)
        {
            var s = new WireSeg();
            s.Kind = WireSegKind.Bezier;
            s.A = x0; s.B = y0; s.C = x1; s.D = y1; s.E = x2; s.F = y2; s.G = x3; s.H = y3;
            return s;
        }

        public static WireSeg Arc(float x, float y, float w, float h, float start, float sweep)
        {
            var s = new WireSeg();
            s.Kind = WireSegKind.Arc;
            s.A = x; s.B = y; s.C = w; s.D = h; s.E = start; s.F = sweep;
            return s;
        }
    }

    /// <summary>
    /// Форма провода по WiresRenderer (MIT, Copyright (c) 2021 ArchiDog1998).
    /// https://github.com/Ted-Jin-Lab/WiresRenderer
    /// </summary>
    internal static class WireGeometry
    {
        private const float Tolerance = 0.001f;

        public static List<WireSeg> Build(float rightX, float rightY, float leftX, float leftY, ShapeNumbers shape)
        {
            shape.Clamp();
            switch (shape.Style)
            {
                case 0: return ConnectRatioBezier(rightX, rightY, leftX, leftY, shape.BezierRatioX, shape.BezierRatioY);
                case 2: return ConnectLine(rightX, rightY, leftX, leftY, shape.LineExtend, shape.LineRadius);
                default: return ConnectElectric(rightX, rightY, leftX, leftY, shape.ElectricExtend, shape.ElectricMulty, shape.ElectricRadius1, shape.ElectricRadius2);
            }
        }

        private static List<WireSeg> ConnectRatioBezier(float rightX, float rightY, float leftX, float leftY, float ratioX, float ratioY)
        {
            float movement = Math.Max(ratioX * Math.Abs(rightX - leftX), ratioY * Math.Abs(rightY - leftY));
            if (movement < 8f) movement = 8f;
            var list = new List<WireSeg>(1);
            list.Add(WireSeg.Bezier(rightX, rightY, rightX + movement, rightY, leftX - movement, leftY, leftX, leftY));
            return list;
        }

        private static List<WireSeg> ConnectLengthBezier(float rightX, float rightY, float leftX, float leftY, float movement)
        {
            if (movement < 0f) movement = 0f;
            var list = new List<WireSeg>(1);
            list.Add(WireSeg.Bezier(rightX, rightY, rightX + movement, rightY, leftX - movement, leftY, leftX, leftY));
            return list;
        }

        private static List<WireSeg> ConnectLine(float rightX, float rightY, float leftX, float leftY, float extend, float radius)
        {
            return ConnectPolylineUnTrim(rightX, rightY, leftX, leftY, extend, extend, radius, radius);
        }

        private static List<WireSeg> ConnectPolyline(float rightX, float rightY, float leftX, float leftY, float multy, float extend, float radius)
        {
            // Pitch = доля горизонтального зазора. Midpoints не перекрещиваем.
            float gap = leftX - rightX;
            float distance;
            if (gap > Tolerance)
            {
                float maxStep = gap * 0.5f - Tolerance;
                if (maxStep < 0f) maxStep = 0f;
                distance = gap * multy;
                if (distance < 0f) distance = 0f;
                if (distance > maxStep) distance = maxStep;
                if (extend > distance) extend = distance;
            }
            else
            {
                // Нода заведена за ноду: вылет наружу, fillet не обнуляем.
                distance = extend < 0f ? 0f : extend;
            }
            return ConnectPolylineTrim(rightX, rightY, leftX, leftY, distance, distance, extend, extend, radius, radius, false);
        }

        private static List<WireSeg> ConnectElectric(float rightX, float rightY, float leftX, float leftY, float extend, float multy, float radiusRight, float radiusLeft)
        {
            float distanceLeft = FromRatioToTan(multy) * radiusLeft + extend;
            float distanceRight;
            if (leftX <= rightX)
                distanceRight = distanceLeft;
            else
            {
                float horizon = Math.Abs(rightX - leftX);
                float vertical = Math.Abs(rightY - leftY);
                distanceRight = Math.Max(distanceLeft, horizon - distanceLeft - vertical * multy);
            }
            return ConnectPolylineTrim(rightX, rightY, leftX, leftY, distanceRight, distanceLeft, extend, extend, radiusRight, radiusLeft, true);
        }

        private delegate void Adjust(float radiusRight, float radiusLeft, float rightMx, float rightMy, float leftMx, float leftMy,
            out float outRadiusRight, out float outRadiusLeft, out float outRightMx, out float outRightMy, out float outLeftMx, out float outLeftMy);

        private static List<WireSeg> ConnectPolylineTrim(float rightX, float rightY, float leftX, float leftY,
            float distanceRight, float distanceLeft, float distanceRightLeast, float distanceLeftLeast,
            float radiusRight, float radiusLeft, bool adjustRightRadius)
        {
            return ConnectPolylineBasic(rightX, rightY, leftX, leftY, distanceRight, distanceLeft, radiusRight, radiusLeft,
                delegate (float rR, float rL, float pRMx, float pRMy, float pLMx, float pLMy,
                    out float oR, out float oL, out float oRMx, out float oRMy, out float oLMx, out float oLMy)
                {
                    ChangeRadiusAndPointM(ref rR, ref rL, ref pRMx, ref pRMy, ref pLMx, ref pLMy,
                        rightX, rightY, leftX, leftY, distanceRightLeast, distanceLeftLeast, adjustRightRadius);
                    oR = rR; oL = rL; oRMx = pRMx; oRMy = pRMy; oLMx = pLMx; oLMy = pLMy;
                });
        }

        private static List<WireSeg> ConnectPolylineUnTrim(float rightX, float rightY, float leftX, float leftY,
            float distanceRight, float distanceLeft, float radiusRight, float radiusLeft)
        {
            return ConnectPolylineBasic(rightX, rightY, leftX, leftY, distanceRight, distanceLeft, radiusRight, radiusLeft,
                delegate (float rR, float rL, float pRMx, float pRMy, float pLMx, float pLMy,
                    out float oR, out float oL, out float oRMx, out float oRMy, out float oLMx, out float oLMy)
                {
                    ChangeRadius(ref rR, ref rL, pRMx, pRMy, pLMx, pLMy, false);
                    oR = rR; oL = rL; oRMx = pRMx; oRMy = pRMy; oLMx = pLMx; oLMy = pLMy;
                });
        }

        private static List<WireSeg> ConnectPolylineBasic(float rightX, float rightY, float leftX, float leftY,
            float distanceRight, float distanceLeft, float radiusRight, float radiusLeft, Adjust changes)
        {
            var path = new List<WireSeg>(4);
            if (Math.Abs(rightY - leftY) < Tolerance && leftX > rightX + Tolerance)
            {
                path.Add(WireSeg.Line(rightX, rightY, leftX, leftY));
                return path;
            }

            distanceRight = Math.Max(distanceRight, 0f);
            distanceLeft = Math.Max(distanceLeft, 0f);
            float rightMx = rightX + distanceRight;
            float rightMy = rightY;
            float leftMx = leftX - distanceLeft;
            float leftMy = leftY;

            if (radiusRight <= 0f && radiusLeft <= 0f)
            {
                path.Add(WireSeg.Line(rightX, rightY, rightMx, rightMy));
                path.Add(WireSeg.Line(rightMx, rightMy, leftMx, leftMy));
                path.Add(WireSeg.Line(leftMx, leftMy, leftX, leftY));
                return path;
            }

            float oR, oL, oRMx, oRMy, oLMx, oLMy;
            changes(radiusRight, radiusLeft, rightMx, rightMy, leftMx, leftMy, out oR, out oL, out oRMx, out oRMy, out oLMx, out oLMy);

            path.Add(WireSeg.Line(rightX, rightY, oRMx, oRMy));
            if (oR > 0.5f || oL > 0.5f)
                AddArc(path, oR, oL, oRMx, oRMy, oLMx, oLMy, rightY >= leftY);
            else
                path.Add(WireSeg.Line(oRMx, oRMy, oLMx, oLMy));
            path.Add(WireSeg.Line(oLMx, oLMy, leftX, leftY));
            return path;
        }

        private static void AddArc(List<WireSeg> path, float radiusRight, float radiusLeft,
            float rightMx, float rightMy, float leftMx, float leftMy, bool rightPtOnBottom)
        {
            float dirX, dirY, round;
            if (rightPtOnBottom)
            {
                dirX = leftMx - rightMx;
                dirY = (leftMy + radiusLeft) - (rightMy - radiusRight);
                round = RoundAngle(dirX, dirY, radiusRight, radiusLeft, true);
                if (radiusRight > 0f)
                    path.Add(WireSeg.Arc(rightMx - radiusRight, rightMy - 2f * radiusRight, 2f * radiusRight, 2f * radiusRight, 90f, -round));
                if (radiusLeft > 0f)
                    path.Add(WireSeg.Arc(leftMx - radiusLeft, leftMy, 2f * radiusLeft, 2f * radiusLeft, -90f - round, round));
            }
            else
            {
                dirX = leftMx - rightMx;
                dirY = (leftMy - radiusLeft) - (rightMy + radiusRight);
                round = RoundAngle(dirX, dirY, radiusRight, radiusLeft, false);
                if (radiusRight > 0f)
                    path.Add(WireSeg.Arc(rightMx - radiusRight, rightMy, 2f * radiusRight, 2f * radiusRight, -90f, round));
                if (radiusLeft > 0f)
                    path.Add(WireSeg.Arc(leftMx - radiusLeft, leftMy - 2f * radiusLeft, 2f * radiusLeft, 2f * radiusLeft, 90f + round, -round));
            }
        }

        private static float RoundAngle(float dirX, float dirY, float radiusRight, float radiusLeft, bool negateAtan)
        {
            double centerDegree = Math.Abs(dirX) < Tolerance
                ? 90
                : (negateAtan ? -1 : 1) * ToDegrees(Math.Atan(dirY / dirX));
            if (dirX < 0) centerDegree += 180;

            double hyp = Math.Sqrt(dirX * dirX + dirY * dirY);
            double arg = hyp < Tolerance ? 1.0 : (radiusRight + radiusLeft) / hyp;
            if (arg > 1.0) arg = 1.0;
            if (arg < -1.0) arg = -1.0;
            return (float)(centerDegree + ToDegrees(Math.Asin(arg)));
        }

        private static void ChangeRadiusAndPointM(ref float radiusRight, ref float radiusLeft,
            ref float rightMx, ref float rightMy, ref float leftMx, ref float leftMy,
            float rightX, float rightY, float leftX, float leftY,
            float distanceRightLeast, float distanceLeftLeast, bool adjustRightRadius)
        {
            ChangePointM(ref rightMx, ref rightMy, ref leftMx, ref leftMy, radiusRight, radiusLeft);
            CheckPointM(ref rightMx, ref rightMy, ref leftMx, ref leftMy, rightX, rightY, leftX, leftY, distanceRightLeast, distanceLeftLeast);
            ChangeRadius(ref radiusRight, ref radiusLeft, rightMx, rightMy, leftMx, leftMy, adjustRightRadius);
        }

        private static void ChangePointM(ref float rightMx, ref float rightMy, ref float leftMx, ref float leftMy, float radiusRight, float radiusLeft)
        {
            float dy = leftMy - rightMy;
            if (Math.Abs(dy) < Tolerance) return;
            float tanOrg = (leftMx - rightMx) / dy;
            float tan = FromRatioToTan(tanOrg);
            rightMx -= tan * radiusRight;
            leftMx += tan * radiusLeft;
        }

        private static void CheckPointM(ref float rightMx, ref float rightMy, ref float leftMx, ref float leftMy,
            float rightX, float rightY, float leftX, float leftY, float distanceRightLeast, float distanceLeftLeast)
        {
            if (rightMx < rightX + distanceRightLeast)
            {
                rightMx = rightX + distanceRightLeast;
                rightMy = rightY;
            }
            if (leftMx > leftX - distanceLeftLeast)
            {
                leftMx = leftX - distanceLeftLeast;
                leftMy = leftY;
            }
        }

        private static void ChangeRadius(ref float radiusRight, ref float radiusLeft,
            float rightMx, float rightMy, float leftMx, float leftMy, bool adjustRightRadius)
        {
            if (adjustRightRadius)
                radiusRight = Math.Min(radiusRight, Math.Max(radiusLeft, leftMx - rightMx - radiusLeft));

            float radiusAddition = GetMaxRadiusAddition(rightMx, rightMy, leftMx, leftMy);
            if (radiusRight + radiusLeft <= radiusAddition) return;
            if (radiusRight + radiusLeft < Tolerance) return;
            float ratio = radiusAddition / (radiusRight + radiusLeft);
            if (ratio < 0f) ratio = 0f;
            radiusRight *= ratio;
            radiusLeft *= ratio;
        }

        private static float GetMaxRadiusAddition(float rightX, float rightY, float leftX, float leftY)
        {
            double u = Math.Abs(rightX - leftX);
            double v = Math.Abs(rightY - leftY);
            if (v < Tolerance) return (float)u;
            float value = (float)((u * u + v * v) / v / 4.0) * 2f - Tolerance;
            return value < 0f ? 0f : value;
        }

        private static float FromRatioToTan(float ratio)
        {
            return (float)Math.Tan((Math.PI / 2.0 - Math.Atan(Math.Abs(ratio))) / 2.0);
        }

        private static double ToDegrees(double radians)
        {
            return radians * (180.0 / Math.PI);
        }
    }
}
