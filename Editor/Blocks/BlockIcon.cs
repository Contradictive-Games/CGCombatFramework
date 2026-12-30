using UnityEngine;
using UnityEngine.UIElements;

namespace CG.CombatFramework.Editor
{
    public sealed class BlockIcon : VisualElement
    {
        private static readonly CustomStyleProperty<Color> accentProperty = new("--cg-accent");
        private static readonly CustomStyleProperty<string> glyphProperty = new("--cg-glyph");

        private Color color = new(0.55f, 0.58f, 0.62f);
        private string glyph = string.Empty;
        private string forcedGlyph;
        private string styleClass;
        private Color? tint;
        private IconLook icon;
        private bool hasImage;

        public BlockIcon()
        {
            AddToClassList("cg-icon");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnStyleResolved);
        }

        public void SetCategory(BlockCategory category)
        {
            forcedGlyph = null;
            ClearStyle();
            ClearLook();
            BlockCategories.Apply(this, category);
            MarkDirtyRepaint();
        }

        public void SetStyle(string className)
        {
            forcedGlyph = null;
            BlockCategories.Clear(this);
            ClearStyle();
            ClearLook();
            styleClass = className;
            if(!string.IsNullOrEmpty(className)) AddToClassList(className);
            MarkDirtyRepaint();
        }

        public void SetTint(Color? value)
        {
            tint = value;
            MarkDirtyRepaint();
        }

        public void SetIcon(string value) => ApplyIcon(Looks.Icon(value));

        internal void SetLook(Look look)
        {
            tint = look.Color;
            ApplyIcon(look.Icon);
        }

        private void ApplyIcon(IconLook value)
        {
            icon = value;
            bool image = value != null && value.Form == IconForm.Image;
            if(image) style.backgroundImage = value.ToBackground();
            else if(hasImage) style.backgroundImage = StyleKeyword.Null;
            hasImage = image;
            MarkDirtyRepaint();
        }

        private void ClearLook()
        {
            tint = null;
            if(icon != null) ApplyIcon(null);
        }

        private void ClearStyle()
        {
            if(styleClass != null) RemoveFromClassList(styleClass);
            styleClass = null;
        }

        public void SetGlyph(string name, BlockCategory category)
        {
            BlockCategories.Apply(this, category);
            forcedGlyph = name;
            MarkDirtyRepaint();
        }

        private void OnStyleResolved(CustomStyleResolvedEvent evt)
        {
            if(evt.customStyle.TryGetValue(accentProperty, out Color accent)) color = accent;
            if(evt.customStyle.TryGetValue(glyphProperty, out string name)) glyph = name.Trim('"', '\'');
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            float size = Mathf.Min(rect.width, rect.height);
            if(size <= 0f) return;

            var painter = context.painter2D;
            var center = rect.center;
            float radius = size * 0.5f;
            var paint = tint ?? color;
            painter.fillColor = paint;
            painter.strokeColor = paint;
            painter.lineWidth = Mathf.Max(1f, size * 0.13f);
            painter.lineJoin = LineJoin.Round;
            painter.lineCap = LineCap.Round;

            Vector2 At(float x, float y) => center + new Vector2(x, y) * radius;

            void Shape(params float[] points)
            {
                painter.BeginPath();
                painter.MoveTo(At(points[0], points[1]));
                for(int i = 2; i < points.Length; i += 2)
                {
                    painter.LineTo(At(points[i], points[i + 1]));
                }
                painter.ClosePath();
                painter.Fill();
            }

            void Line(float x1, float y1, float x2, float y2)
            {
                painter.BeginPath();
                painter.MoveTo(At(x1, y1));
                painter.LineTo(At(x2, y2));
                painter.Stroke();
            }

            void Circle(float scale, bool fill)
            {
                painter.BeginPath();
                painter.Arc(center, radius * scale, 0f, 360f);
                if(fill) painter.Fill();
                else painter.Stroke();
            }

            if(icon != null)
            {
                switch(icon.Form)
                {
                    case IconForm.Image:
                        return;
                    case IconForm.Fill:
                        icon.Shape.Draw(painter, new Rect(center.x - radius, center.y - radius, size, size), false);
                        return;
                    case IconForm.Stroke:
                        float inner = size - painter.lineWidth;
                        icon.Shape.Draw(painter, new Rect(center.x - inner * 0.5f, center.y - inner * 0.5f, inner, inner), true);
                        return;
                }
            }

            switch(icon?.Glyph ?? forcedGlyph ?? glyph)
            {
                case "action":
                    Shape(0f, -1f, 0.28f, -0.28f, 1f, 0f, 0.28f, 0.28f, 0f, 1f, -0.28f, 0.28f, -1f, 0f, -0.28f, -0.28f);
                    break;
                case "delivery":
                    Shape(-0.6f, -0.85f, 0.85f, 0f, -0.6f, 0.85f);
                    break;
                case "targeting":
                    Circle(0.55f, false);
                    Line(0f, -1f, 0f, -0.3f);
                    Line(0f, 1f, 0f, 0.3f);
                    Line(-1f, 0f, -0.3f, 0f);
                    Line(1f, 0f, 0.3f, 0f);
                    break;
                case "condition":
                    painter.BeginPath();
                    painter.MoveTo(At(0f, -0.85f));
                    painter.LineTo(At(0.85f, 0f));
                    painter.LineTo(At(0f, 0.85f));
                    painter.LineTo(At(-0.85f, 0f));
                    painter.ClosePath();
                    painter.Stroke();
                    break;
                case "scaler":
                    Shape(-0.85f, 0.85f, -0.85f, 0.25f, -0.4f, 0.25f, -0.4f, 0.85f);
                    Shape(-0.22f, 0.85f, -0.22f, -0.25f, 0.22f, -0.25f, 0.22f, 0.85f);
                    Shape(0.4f, 0.85f, 0.4f, -0.85f, 0.85f, -0.85f, 0.85f, 0.85f);
                    break;
                case "gate":
                    Shape(-0.7f, -0.05f, 0.7f, -0.05f, 0.7f, 0.9f, -0.7f, 0.9f);
                    painter.BeginPath();
                    painter.Arc(At(0f, -0.05f), radius * 0.42f, 180f, 360f);
                    painter.Stroke();
                    break;
                case "firemode":
                    Shape(0.2f, -1f, -0.65f, 0.15f, -0.05f, 0.15f, -0.25f, 1f, 0.65f, -0.2f, 0.05f, -0.2f);
                    break;
                case "damagestep":
                    Shape(0f, -0.95f, 0.8f, -0.62f, 0.72f, 0.12f, 0f, 0.95f, -0.72f, 0.12f, -0.8f, -0.62f);
                    break;
                case "regen":
                    painter.lineWidth = Mathf.Max(1.5f, size * 0.26f);
                    Line(0f, -0.72f, 0f, 0.72f);
                    Line(-0.72f, 0f, 0.72f, 0f);
                    break;
                case "behavior":
                    Shape(0f, -0.95f, 0.82f, -0.48f, 0.82f, 0.48f, 0f, 0.95f, -0.82f, 0.48f, -0.82f, -0.48f);
                    break;
                case "trigger":
                    Circle(0.75f, false);
                    Circle(0.3f, true);
                    break;
                case "unit":
                    painter.BeginPath();
                    painter.Arc(At(0f, -0.45f), radius * 0.38f, 0f, 360f);
                    painter.Fill();
                    painter.BeginPath();
                    painter.Arc(At(0f, 1f), radius * 0.85f, 180f, 360f);
                    painter.Fill();
                    break;
                case "tag":
                    Shape(-0.9f, -0.55f, 0.35f, -0.55f, 0.9f, 0f, 0.35f, 0.55f, -0.9f, 0.55f);
                    break;
                case "faction":
                    Line(-0.7f, -0.9f, -0.7f, 0.95f);
                    Shape(-0.6f, -0.9f, 0.85f, -0.55f, -0.6f, -0.1f);
                    break;
                case "stat":
                    Line(-0.8f, 0.85f, 0.85f, 0.85f);
                    Shape(-0.75f, 0.7f, -0.75f, 0.1f, -0.35f, 0.1f, -0.35f, 0.7f);
                    Shape(-0.2f, 0.7f, -0.2f, -0.35f, 0.2f, -0.35f, 0.2f, 0.7f);
                    Shape(0.35f, 0.7f, 0.35f, -0.85f, 0.75f, -0.85f, 0.75f, 0.7f);
                    break;
                case "resource":
                    Shape(0f, -0.95f, 0.55f, -0.1f, 0.62f, 0.3f, 0.45f, 0.7f, 0f, 0.92f, -0.45f, 0.7f, -0.62f, 0.3f, -0.55f, -0.1f);
                    break;
                case "damage":
                    Shape(0f, -1f, 0.22f, -0.4f, 0.85f, -0.6f, 0.45f, -0.05f, 0.95f, 0.45f, 0.3f, 0.4f, 0.2f, 1f, -0.2f, 0.45f, -0.85f, 0.7f, -0.5f, 0.05f, -0.95f, -0.45f, -0.25f, -0.4f);
                    break;
                case "pipeline":
                    Shape(-0.9f, -0.8f, 0.9f, -0.8f, 0.2f, 0.05f, 0.2f, 0.9f, -0.2f, 0.9f, -0.2f, 0.05f);
                    break;
                case "slot":
                    painter.BeginPath();
                    painter.MoveTo(At(-0.75f, -0.75f));
                    painter.LineTo(At(0.75f, -0.75f));
                    painter.LineTo(At(0.75f, 0.75f));
                    painter.LineTo(At(-0.75f, 0.75f));
                    painter.ClosePath();
                    painter.Stroke();
                    Circle(0.22f, true);
                    break;
                case "profile":
                    Line(-0.75f, -0.6f, 0.75f, -0.6f);
                    Line(-0.75f, 0f, 0.75f, 0f);
                    Line(-0.75f, 0.6f, 0.3f, 0.6f);
                    break;
                case "modifier":
                    Shape(0f, -0.95f, 0.8f, 0f, 0.3f, 0f, 0.3f, 0.9f, -0.3f, 0.9f, -0.3f, 0f, -0.8f, 0f);
                    break;
                case "test":
                    Shape(-0.55f, -0.85f, 0.85f, 0f, -0.55f, 0.85f);
                    Line(-0.85f, -0.85f, -0.85f, 0.85f);
                    break;
                case "data":
                    painter.lineWidth = Mathf.Max(1.5f, size * 0.2f);
                    Line(-0.7f, -0.66f, 0.7f, -0.66f);
                    Line(-0.7f, 0f, 0.7f, 0f);
                    Line(-0.7f, 0.66f, 0.7f, 0.66f);
                    break;
                default:
                    Circle(0.42f, true);
                    break;
            }
        }
    }
}
