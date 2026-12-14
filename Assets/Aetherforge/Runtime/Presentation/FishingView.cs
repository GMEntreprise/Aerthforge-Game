using Aetherforge.Domain.Activities;
using Aetherforge.Interaction;
using UnityEngine.UIElements;

namespace Aetherforge.Presentation
{
    /// <summary>
    /// The fishing gauge, above the prompts: what is happening, the line's tension in colour and in words
    /// (never colour alone), and how close the fish is.
    /// </summary>
    public sealed class FishingView
    {
        private readonly UiKit _kit;
        private readonly FishingController _fishing;
        private readonly VisualElement _panel, _gauge, _fill, _progress;
        private readonly Label _state, _tension;

        public FishingView(UiKit kit, VisualElement root, FishingController fishing)
        {
            _kit = kit;
            _fishing = fishing;
            _panel = Add<VisualElement>(root, "fishing");
            _panel.name = "fishing";
            _state = Add<Label>(_panel, "fishing-state");
            _gauge = Add<VisualElement>(_panel, "fishing-gauge");
            _fill = Add<VisualElement>(_gauge, "fishing-fill");
            _tension = Add<Label>(_panel, "fishing-tension");
            _progress = Add<VisualElement>(_panel, "fishing-progress");
            UiKit.SetVisible(_panel, false);
        }

        public string Text => UiKit.IsVisible(_panel) ? _state.text + " " + _tension.text : string.Empty;

        private static T Add<T>(VisualElement parent, string style) where T : VisualElement, new()
        {
            var element = new T { pickingMode = PickingMode.Ignore };
            element.AddToClassList(style);
            parent.Add(element);
            return element;
        }

        public void Update()
        {
            FishingSession session = _fishing != null && _fishing.IsActive ? _fishing.Session : null;
            UiKit.SetVisible(_panel, session != null && session.Phase != FishingPhase.Idle);
            if (session == null) return;
            FishingPhase phase = session.Phase;
            _state.text = phase switch
            {
                FishingPhase.Waiting => _kit["fishing.waiting"],
                FishingPhase.Bite => _kit["fishing.bite"],
                _ => string.Empty
            };
            // While reeling the prompt already says what to do: the gauge speaks alone.
            UiKit.SetShown(_state, _state.text.Length > 0);
            bool reeling = phase == FishingPhase.Reeling;
            UiKit.SetShown(_gauge, reeling);
            UiKit.SetShown(_tension, reeling);
            UiKit.SetShown(_progress, reeling);
            if (!reeling) return;
            _fill.style.width = Length.Percent(session.Tension * 100f);
            bool high = session.Tension > 0.75f;
            _fill.EnableInClassList("high", high);
            string level = high ? "fishing.tension.high" : session.Tension < 0.25f ? "fishing.tension.low" : "fishing.tension.good";
            _tension.text = _kit["fishing.tension"] + " : " + _kit[level];
            _progress.style.width = Length.Percent(session.Progress * 100f);
        }
    }
}
