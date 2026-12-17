using UnityEngine;
using UnityEngine.UIElements;

namespace Memora
{
    /// <summary>Small line icons drawn in code (no image files needed).</summary>
    public class MemoraIcon : VisualElement
    {
        readonly string kind;
        readonly Color color;

        public MemoraIcon(string kind, Color color, float size = 56f)
        {
            this.kind = kind;
            this.color = color;
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float s = Mathf.Min(contentRect.width, contentRect.height);
            if (s <= 1f) return;
            float u = s / 24f;
            p.lineWidth = 2f * u;
            p.strokeColor = color;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            switch (kind)
            {
                case "home":
                    Poly(p, u, false, 3, 11, 12, 3.5f, 21, 11);
                    Poly(p, u, false, 5.5f, 9.5f, 5.5f, 20.5f, 18.5f, 20.5f, 18.5f, 9.5f);
                    break;
                case "grid":
                    Poly(p, u, true, 4, 4, 10.5f, 4, 10.5f, 10.5f, 4, 10.5f);
                    Poly(p, u, true, 13.5f, 4, 20, 4, 20, 10.5f, 13.5f, 10.5f);
                    Poly(p, u, true, 4, 13.5f, 10.5f, 13.5f, 10.5f, 20, 4, 20);
                    Poly(p, u, true, 13.5f, 13.5f, 20, 13.5f, 20, 20, 13.5f, 20);
                    break;
                case "camera":
                    Poly(p, u, true, 3, 8, 7.5f, 8, 9, 5.5f, 15, 5.5f, 16.5f, 8, 21, 8, 21, 19, 3, 19);
                    Circle(p, u, 12, 13.5f, 3.8f);
                    break;
                case "pin":
                    Circle(p, u, 12, 9.5f, 5.5f);
                    Poly(p, u, false, 8.2f, 13.6f, 12, 21, 15.8f, 13.6f);
                    Circle(p, u, 12, 9.5f, 1.8f);
                    break;
                case "sliders":
                    Poly(p, u, false, 3, 7, 21, 7);
                    Poly(p, u, false, 3, 12, 21, 12);
                    Poly(p, u, false, 3, 17, 21, 17);
                    Circle(p, u, 8, 7, 2.2f);
                    Circle(p, u, 15.5f, 12, 2.2f);
                    Circle(p, u, 10, 17, 2.2f);
                    break;
                case "user":
                    Circle(p, u, 12, 8, 4);
                    p.BeginPath();
                    p.MoveTo(new Vector2(4 * u, 21 * u));
                    p.BezierCurveTo(new Vector2(4 * u, 16.5f * u), new Vector2(7.5f * u, 14.5f * u), new Vector2(12 * u, 14.5f * u));
                    p.BezierCurveTo(new Vector2(16.5f * u, 14.5f * u), new Vector2(20 * u, 16.5f * u), new Vector2(20 * u, 21 * u));
                    p.Stroke();
                    break;
                case "cube":
                    Poly(p, u, true, 12, 3, 20, 7.5f, 20, 16.5f, 12, 21, 4, 16.5f, 4, 7.5f);
                    Poly(p, u, false, 4, 7.5f, 12, 12, 20, 7.5f);
                    Poly(p, u, false, 12, 12, 12, 21);
                    break;
                case "video":
                    Poly(p, u, true, 3, 7, 15, 7, 15, 17, 3, 17);
                    Poly(p, u, true, 15, 10.5f, 21, 7.5f, 21, 16.5f, 15, 13.5f);
                    break;
            }
        }

        static void Poly(Painter2D p, float u, bool close, params float[] xy)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(xy[0] * u, xy[1] * u));
            for (int i = 2; i < xy.Length; i += 2) p.LineTo(new Vector2(xy[i] * u, xy[i + 1] * u));
            if (close) p.ClosePath();
            p.Stroke();
        }

        static void Circle(Painter2D p, float u, float cx, float cy, float r)
        {
            p.BeginPath();
            p.Arc(new Vector2(cx * u, cy * u), r * u, new Angle(0f, AngleUnit.Degree), new Angle(360f, AngleUnit.Degree));
            p.Stroke();
        }
    }
}
