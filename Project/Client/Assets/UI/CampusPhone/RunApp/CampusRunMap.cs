using UnityEngine;
using UnityEngine.UIElements;

namespace CampusPhoneUI
{
    public sealed class CampusRunMap : VisualElement
    {
        public enum Stage { Home, Ready, Running, Result }

        public new class UxmlFactory : UxmlFactory<CampusRunMap, UxmlTraits> { }

        public new class UxmlTraits : VisualElement.UxmlTraits
        {
            private readonly UxmlEnumAttributeDescription<Stage> _stage = new UxmlEnumAttributeDescription<Stage> { name = "stage" };

            public override void Init(VisualElement element, IUxmlAttributes attributes, CreationContext context)
            {
                base.Init(element, attributes, context);
                ((CampusRunMap)element).SetStage(_stage.GetValueFromBag(attributes, context));
            }
        }

        private static readonly Color Park = new Color32(220, 235, 215, 255);
        private static readonly Color Block = new Color32(222, 224, 215, 255);
        private static readonly Color RoadEdge = new Color32(216, 220, 209, 255);
        private static readonly Color RouteColor = new Color32(12, 151, 101, 255);
        private static readonly Color PlannedColor = new Color32(111, 179, 154, 255);

        private static readonly Vector2[] NorthRoad = { new Vector2(0, 86), new Vector2(65, 69), new Vector2(200, 69), new Vector2(316, 69), new Vector2(360, 59) };
        private static readonly Vector2[] SouthRoad = { new Vector2(0, 216), new Vector2(65, 206), new Vector2(316, 206), new Vector2(360, 224) };
        private static readonly Vector2[] WestRoad = { new Vector2(58, 0), new Vector2(65, 69), new Vector2(65, 206), new Vector2(54, 280) };
        private static readonly Vector2[] EastRoad = { new Vector2(330, 0), new Vector2(316, 69), new Vector2(316, 206), new Vector2(335, 280) };
        private static readonly Vector2[] CampusWalk = { new Vector2(65, 137), new Vector2(121, 130), new Vector2(200, 130), new Vector2(213, 206), new Vector2(208, 280) };
        private static readonly Vector2[] LibraryWalk = { new Vector2(200, 0), new Vector2(200, 69), new Vector2(200, 130) };
        private static readonly Vector2[] Route = { new Vector2(65, 174), new Vector2(65, 69), new Vector2(316, 69), new Vector2(316, 206), new Vector2(65, 206), new Vector2(65, 174) };
        private static readonly Vector2[] Traveled = { new Vector2(65, 174), new Vector2(65, 69), new Vector2(128, 69) };
        private static readonly Vector2[] Checkpoints = { new Vector2(65, 174), new Vector2(200, 69), new Vector2(316, 150) };
        private static readonly Vector2[] Trees =
        {
            new Vector2(17, 32), new Vector2(29, 46), new Vector2(41, 29), new Vector2(82, 194), new Vector2(104, 194),
            new Vector2(155, 194), new Vector2(181, 194), new Vector2(222, 100), new Vector2(222, 123), new Vector2(222, 155),
            new Vector2(298, 188), new Vector2(279, 188), new Vector2(229, 218), new Vector2(248, 219), new Vector2(273, 219)
        };
        private static readonly Rect[] Buildings =
        {
            new Rect(88, 94, 42, 20), new Rect(143, 94, 40, 20), new Rect(101, 147, 28, 35), new Rect(150, 147, 38, 35),
            new Rect(81, 20, 36, 25), new Rect(126, 27, 49, 22), new Rect(223, 20, 53, 23), new Rect(284, 20, 19, 23),
            new Rect(82, 224, 42, 22), new Rect(140, 224, 50, 23), new Rect(238, 229, 48, 25), new Rect(13, 104, 27, 41)
        };

        private readonly VisualElement _markers = new VisualElement { pickingMode = PickingMode.Ignore };
        private Stage _stage;
        private bool _scoring = true;

        public CampusRunMap()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            AddName("图书馆", 139f, 104f);
            AddName("田径场", 263f, 138f);
            AddName("西门", 29f, 175f);
            AddName("教学楼", 149f, 235f);
            AddName("临江路", 262f, 250f);
            _markers.AddToClassList("run-map-markers");
            Add(_markers);
        }

        public void SetScoring(bool scoring)
        {
            _scoring = scoring;
            _markers.EnableInClassList("is-hidden", !scoring);
            MarkDirtyRepaint();
        }

        private void SetStage(Stage stage)
        {
            _stage = stage;
            _markers.Clear();
            int count = stage == Stage.Result ? 1 : Checkpoints.Length;
            for(int i = 0; i < count; i++)
            {
                bool passed = (stage == Stage.Running || stage == Stage.Result) && i == 0;
                Label point = new Label(passed ? "✓" : (i + 1).ToString()) { pickingMode = PickingMode.Ignore };
                point.AddToClassList("run-map-pin");
                point.EnableInClassList("run-map-pin-passed", passed);
                Position(point, Checkpoints[i].x, Checkpoints[i].y);
                _markers.Add(point);
            }
        }

        private void AddName(string value, float x, float y)
        {
            Label label = new Label(value) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("run-map-name");
            Position(label, x, y);
            Add(label);
        }

        private static void Position(VisualElement element, float x, float y)
        {
            element.style.left = Length.Percent(x / 3.6f);
            element.style.top = Length.Percent(y / 2.8f);
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            Vector2 scale = new Vector2(contentRect.width / 360f, contentRect.height / 280f);
            if(scale.x <= 0f || scale.y <= 0f) return;

            Fill(painter, new Rect(211, 78, 98, 116), Park, scale);
            Fill(painter, new Rect(69, 185, 134, 18), Park, scale);
            Fill(painter, new Rect(2, 14, 49, 62), Park, scale);
            Fill(painter, new Rect(219, 210, 94, 66), Park, scale);
            foreach(Rect block in Buildings)
                Fill(painter, block, Block, scale);

            foreach(Vector2 tree in Trees)
                Dot(painter, tree, 3f, new Color32(187, 213, 178, 255), scale);
            RoundedField(painter, new Rect(231, 94, 64, 86), 26f, new Color32(212, 183, 170, 255), scale);
            RoundedField(painter, new Rect(239, 102, 48, 70), 18f, new Color32(174, 212, 164, 255), scale);
            Fill(painter, new Rect(239, 135, 48, 2), new Color32(213, 234, 206, 255), scale);

            Road(painter, NorthRoad, 13f, scale);
            Road(painter, SouthRoad, 13f, scale);
            Road(painter, WestRoad, 12f, scale);
            Road(painter, EastRoad, 11f, scale);
            Road(painter, CampusWalk, 6f, scale);
            Road(painter, LibraryWalk, 6f, scale);

            if(_scoring && _stage != Stage.Result)
                Stroke(painter, Route, PlannedColor, 4f, scale);
            if(_stage == Stage.Running || _stage == Stage.Result)
                Stroke(painter, Traveled, RouteColor, 5f, scale);
            if(_stage == Stage.Running)
            {
                Dot(painter, Traveled[Traveled.Length - 1], 7f, Color.white, scale);
                Dot(painter, Traveled[Traveled.Length - 1], 4.5f, new Color32(64, 133, 235, 255), scale);
            }
        }

        private static void Road(Painter2D painter, Vector2[] points, float width, Vector2 scale)
        {
            Stroke(painter, points, RoadEdge, width + 2f, scale);
            Stroke(painter, points, Color.white, width, scale);
        }

        private static void Stroke(Painter2D painter, Vector2[] points, Color color, float width, Vector2 scale)
        {
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.lineJoin = LineJoin.Round;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            painter.MoveTo(Vector2.Scale(points[0], scale));
            for(int i = 1; i < points.Length; i++)
                painter.LineTo(Vector2.Scale(points[i], scale));
            painter.Stroke();
        }

        private static void Fill(Painter2D painter, Rect rectangle, Color color, Vector2 scale)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(Vector2.Scale(rectangle.min, scale));
            painter.LineTo(Vector2.Scale(new Vector2(rectangle.xMax, rectangle.yMin), scale));
            painter.LineTo(Vector2.Scale(rectangle.max, scale));
            painter.LineTo(Vector2.Scale(new Vector2(rectangle.xMin, rectangle.yMax), scale));
            painter.ClosePath();
            painter.Fill();
        }

        private static void Dot(Painter2D painter, Vector2 position, float radius, Color color, Vector2 scale)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(Vector2.Scale(position, scale), radius, 0f, 360f);
            painter.Fill();
        }

        private static void RoundedField(Painter2D painter, Rect field, float radius, Color color, Vector2 scale)
        {
            Vector2 min = Vector2.Scale(field.min, scale);
            Vector2 max = Vector2.Scale(field.max, scale);
            float corner = radius * Mathf.Min(scale.x, scale.y);
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(new Vector2(min.x + corner, min.y));
            painter.ArcTo(new Vector2(max.x, min.y), max, corner);
            painter.ArcTo(max, new Vector2(min.x, max.y), corner);
            painter.ArcTo(new Vector2(min.x, max.y), min, corner);
            painter.ArcTo(min, new Vector2(max.x, min.y), corner);
            painter.ClosePath();
            painter.Fill();
        }
    }
}
