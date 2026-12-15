using Aetherforge.Domain.Activities;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aetherforge.Presentation
{
    /// <summary>
    /// The gesture wheel (phase 2.8.3): the gestures round a circle, the one under the aim lit in antique gold.
    /// Purely a view of <see cref="GestureWheel"/>; the HUD opens it, feeds it the aim and closes it.
    /// </summary>
    public sealed class GestureWheelView
    {
        private const float Radius = 178f;
        private readonly UiKit _kit;
        private readonly VisualElement _root;
        private readonly Label _centre;
        private readonly Label[] _labels;

        public GestureWheel Wheel { get; } = new GestureWheel(GestureWheel.All);

        public GestureWheelView(UiKit kit, VisualElement parent)
        {
            _kit = kit;
            _root = new VisualElement { name = "gesture-wheel", pickingMode = PickingMode.Ignore };
            _root.AddToClassList("gesture-wheel");
            var ring = new VisualElement { pickingMode = PickingMode.Ignore };
            ring.AddToClassList("gesture-ring");
            _root.Add(ring);
            _centre = new Label { pickingMode = PickingMode.Ignore };
            _centre.AddToClassList("gesture-centre");
            _root.Add(_centre);
            _labels = new Label[Wheel.Items.Count];
            for (int i = 0; i < _labels.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / _labels.Length;
                var label = new Label { name = "gesture-" + Wheel.Items[i], pickingMode = PickingMode.Ignore };
                label.AddToClassList("gesture-item");
                label.style.left = Radius * Mathf.Sin(angle);
                label.style.top = -Radius * Mathf.Cos(angle);
                _labels[i] = label;
                _root.Add(label);
            }
            UiKit.SetVisible(_root, false);
            parent.Add(_root);
        }

        public bool IsOpen => Wheel.IsOpen;
        /// <summary>The gesture shown as chosen, for verification.</summary>
        public Gesture? Highlighted => Wheel.Highlighted;

        public void Open()
        {
            Wheel.Open();
            for (int i = 0; i < _labels.Length; i++) _labels[i].text = _kit["gesture." + Wheel.Items[i]];
            Refresh();
            UiKit.SetVisible(_root, true);
        }

        public void Aim(Vector2 delta, bool absolute)
        {
            Wheel.Aim(delta.x, delta.y, absolute);
            Refresh();
        }

        public Gesture? Close()
        {
            Gesture? chosen = Wheel.Close();
            UiKit.SetVisible(_root, false);
            return chosen;
        }

        public void Cancel()
        {
            Wheel.Cancel();
            UiKit.SetVisible(_root, false);
        }

        private void Refresh()
        {
            Gesture? lit = Wheel.Highlighted;
            for (int i = 0; i < _labels.Length; i++) _labels[i].EnableInClassList("gesture-item-lit", lit == Wheel.Items[i]);
            _centre.text = lit.HasValue ? _kit["gesture." + lit.Value] : _kit["gesture.title"];
        }
    }
}
