using System.Collections.Generic;
using Aetherforge.Domain.Activities;
using Aetherforge.Domain.World;
using Aetherforge.Settings;
using Aetherforge.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aetherforge.Presentation
{
    /// <summary>
    /// Bottom left of the screen: a round minimap of the real valley, the current place, the day and hour, the weather
    /// and the tracked objective. Everything is read from the game state; markers come from a fixed pool.
    /// </summary>
    public sealed class WorldStatusView
    {
        private const float Diameter = 200f, RadiusMetres = 42f;

        private readonly UiKit _kit;
        private readonly MapProjection _projection;
        private readonly Transform _player, _view;
        private readonly ObjectiveLocator _objective;
        private readonly VillageResident[] _residents;
        private readonly VisualElement _root, _map, _markers, _arrow, _north;
        private readonly Label _place, _time, _weather, _goal, _goalText;
        private readonly List<VisualElement> _pool = new List<VisualElement>();
        private int _used;
        private float _nextText;

        public WorldStatusView(UiKit kit, VisualElement parent, Texture2D map, MapProjection projection, Transform player, Transform view, ObjectiveLocator objective, VillageResident[] residents)
        {
            _kit = kit;
            _projection = projection;
            _player = player;
            _view = view;
            _objective = objective;
            _residents = residents ?? new VillageResident[0];

            _root = new VisualElement { name = "world-status", pickingMode = PickingMode.Ignore };
            _root.AddToClassList("world-status");
            var dial = new VisualElement { name = "minimap", pickingMode = PickingMode.Ignore };
            dial.AddToClassList("minimap");
            _map = new VisualElement { pickingMode = PickingMode.Ignore };
            _map.AddToClassList("minimap-map");
            _map.style.backgroundImage = new StyleBackground(map);
            float size = Diameter * projection.Size / (2f * RadiusMetres);
            _map.style.width = _map.style.height = size;
            _markers = new VisualElement { pickingMode = PickingMode.Ignore };
            _markers.AddToClassList("minimap-markers");
            _arrow = new VisualElement { name = "minimap-player", pickingMode = PickingMode.Ignore };
            _arrow.AddToClassList("minimap-player");
            _north = new Label("N") { pickingMode = PickingMode.Ignore };
            _north.AddToClassList("minimap-north");
            dial.Add(_map);
            dial.Add(_markers);
            dial.Add(_arrow);
            dial.Add(_north);

            var lines = new VisualElement { pickingMode = PickingMode.Ignore };
            lines.AddToClassList("status-lines");
            _place = Line(lines, "status-place");
            _time = Line(lines, "status-time");
            _weather = Line(lines, "status-weather");
            _goal = Line(lines, "status-goal");
            _goalText = Line(lines, "status-goal-text");
            _root.Add(lines);
            _root.Add(dial);
            parent.Add(_root);
        }

        public VisualElement Root => _root;
        /// <summary>Texts shown, for verification.</summary>
        public string PlaceText => _place.text;
        public string TimeText => _time.text;
        public string WeatherText => _weather.text;
        public string GoalText => _goal.text;
        public int MarkerCount => _used;

        private static Label Line(VisualElement parent, string name)
        {
            var label = new Label { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList("status-line");
            label.AddToClassList(name);
            parent.Add(label);
            return label;
        }

        public void Update()
        {
            var state = _kit.Game.State;
            bool rotate = _kit.Game.Settings.IsOn(SettingId.MinimapRotation);
            Vector3 at = _player.position;
            float heading = _view.eulerAngles.y;

            // The map slides so that the player stays in the middle, and turns with the camera when asked.
            MapPoint uv = _projection.ToMap(at.x, at.z);
            float size = _map.resolvedStyle.width > 0f ? _map.resolvedStyle.width : Diameter * _projection.Size / (2f * RadiusMetres);
            float px = uv.X * size, py = (1f - uv.Z) * size;
            _map.style.left = Diameter * 0.5f - px;
            _map.style.top = Diameter * 0.5f - py;
            _map.style.transformOrigin = new TransformOrigin(px, py, 0f);
            _map.style.rotate = new Rotate(rotate ? -heading : 0f);
            _arrow.style.rotate = new Rotate(rotate ? _player.eulerAngles.y - heading : _player.eulerAngles.y);
            Place(_north, _projection.Relative(at.x, at.z, at.x, at.z + 10000f, heading, rotate, RadiusMetres, out _), 0.9f);

            _used = 0;
            Vector3? goal = _objective != null ? _objective.Where(state) : null;
            if (goal.HasValue) Marker("marker-quest", goal.Value, heading, rotate, true);
            if (state.Locations.Waypoint is MapPoint waypoint) Marker("marker-waypoint", new Vector3(waypoint.X, 0f, waypoint.Z), heading, rotate, true);
            foreach (PlaceDefinition known in state.Locations.Visible)
            {
                if (known.Kind == PlaceKind.Region || !state.Locations.IsDiscovered(known.Id)) continue;
                Marker(known.Kind == PlaceKind.Fishing ? "marker-fishing" : known.Kind == PlaceKind.Building ? "marker-building" : "marker-place",
                    new Vector3(known.Centre.X, 0f, known.Centre.Z), heading, rotate, false);
            }
            foreach (VillageResident resident in _residents)
                if (resident != null && !resident.IsHidden) Marker("marker-person", resident.transform.position, heading, rotate, false);
            for (int i = _used; i < _pool.Count; i++) UiKit.SetVisible(_pool[i], false);

            if (Time.unscaledTime < _nextText) return;
            _nextText = Time.unscaledTime + 0.25f;
            string current = state.Locations.Current;
            _place.text = _kit[(current ?? "place.bethel") + ".name"];
            _time.text = string.Format(_kit["hud.day"], state.Clock.Day, state.Clock.Time);
            _weather.text = _kit["weather." + state.Weather.Current];
            var quest = QuestTracking.Current(state);
            bool tracked = quest != null && _kit.Game.Settings.IsOn(SettingId.QuestTracker);
            UiKit.SetVisible(_goal, tracked && goal.HasValue || state.Locations.Waypoint.HasValue);
            UiKit.SetVisible(_goalText, tracked);
            if (tracked && goal.HasValue) _goal.text = string.Format(_kit["hud.objective"], Mathf.RoundToInt(Flat(goal.Value - at)));
            else if (state.Locations.Waypoint is MapPoint mark) _goal.text = string.Format(_kit["hud.waypoint"], Mathf.RoundToInt(Flat(new Vector3(mark.X, 0f, mark.Z) - at)));
            if (tracked) _goalText.text = _kit[quest.Id + ".step." + state.Quests.StepOf(quest.Id)];
        }

        private static float Flat(Vector3 offset) => new Vector2(offset.x, offset.z).magnitude;

        /// <summary>A pooled marker; quest and waypoint stay pinned to the rim when far, other markers disappear.</summary>
        private void Marker(string kind, Vector3 world, float heading, bool rotate, bool pinned)
        {
            Vector3 at = _player.position;
            MapPoint p = _projection.Relative(at.x, at.z, world.x, world.z, heading, rotate, RadiusMetres, out bool clipped);
            if (clipped && !pinned) return;
            if (_used == _pool.Count)
            {
                var created = new VisualElement { pickingMode = PickingMode.Ignore };
                created.AddToClassList("marker");
                _markers.Add(created);
                _pool.Add(created);
            }
            VisualElement marker = _pool[_used++];
            if (!marker.ClassListContains(kind))
            {
                marker.ClearClassList();
                marker.AddToClassList("marker");
                marker.AddToClassList(kind);
            }
            marker.EnableInClassList("marker-pinned", clipped);
            UiKit.SetVisible(marker, true);
            Place(marker, p, 0.92f);
        }

        private static void Place(VisualElement element, MapPoint p, float inset)
        {
            element.style.left = Diameter * 0.5f + p.X * Diameter * 0.5f * inset;
            element.style.top = Diameter * 0.5f - p.Z * Diameter * 0.5f * inset;
        }
    }
}
