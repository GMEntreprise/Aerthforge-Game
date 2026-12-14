using System.Collections.Generic;
using Aetherforge.Domain.World;
using Aetherforge.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aetherforge.Presentation
{
    /// <summary>
    /// The full map of the valley: the same picture and projection as the minimap, larger, with names. Drag or arrows to
    /// pan, wheel or triggers to zoom, click or Enter to set a waypoint, and the filters of what is shown.
    /// A waypoint is only a mark: it never moves the player.
    /// </summary>
    public sealed class MapScreen
    {
        private readonly UiKit _kit;
        private readonly MapProjection _projection;
        private readonly Transform _player;
        private readonly ObjectiveLocator _objective;
        private readonly VillageResident[] _residents;
        private readonly VisualElement _panel, _frame, _map, _markers;
        private readonly Button _clear;
        private readonly List<VisualElement> _pool = new List<VisualElement>();
        private readonly Dictionary<string, bool> _filters = new Dictionary<string, bool> { ["places"] = true, ["people"] = true, ["fishing"] = true };
        private int _used;
        private float _zoom = 1f;
        private Vector2 _centre = new Vector2(0.5f, 0.5f);
        private Vector2? _dragFrom;
        private bool _dragged;

        public MapScreen(UiKit kit, VisualElement root, Texture2D map, MapProjection projection, Transform player, ObjectiveLocator objective, VillageResident[] residents)
        {
            _kit = kit;
            _projection = projection;
            _player = player;
            _objective = objective;
            _residents = residents ?? new VillageResident[0];

            _panel = new VisualElement { name = "map-screen" };
            _panel.AddToClassList("map-screen");
            _panel.AddToClassList("hidden");
            var title = new Label(kit["map.title"]);
            title.AddToClassList("map-title");
            _panel.Add(title);

            _frame = new VisualElement { name = "map-frame" };
            _frame.AddToClassList("map-frame");
            _map = new VisualElement { name = "map-image", pickingMode = PickingMode.Ignore };
            _map.AddToClassList("map-image");
            _map.style.backgroundImage = new StyleBackground(map);
            _markers = new VisualElement { pickingMode = PickingMode.Ignore };
            _markers.AddToClassList("map-markers");
            var cross = new VisualElement { pickingMode = PickingMode.Ignore };
            cross.AddToClassList("map-cross");
            _frame.Add(_map);
            _frame.Add(_markers);
            _frame.Add(cross);
            _frame.focusable = true;
            _panel.Add(_frame);

            var bar = new VisualElement();
            bar.AddToClassList("map-bar");
            kit.Button(bar, "map.centre", CentreOnPlayer).name = "map-centre";
            _clear = kit.Button(bar, "map.waypoint_clear", () => kit.Game.State.Locations.Waypoint = null);
            _clear.name = "map-clear";
            foreach (string filter in new[] { "places", "people", "fishing" })
            {
                Button toggle = kit.Button(bar, "map.filter." + filter, () => Toggle(filter));
                toggle.name = "map-filter-" + filter;
                toggle.AddToClassList("map-filter");
                toggle.AddToClassList("selected");
            }
            var legend = new VisualElement();
            legend.AddToClassList("map-legend");
            foreach ((string kind, string key) in new[] { ("marker-player", "map.legend.player"), ("marker-quest", "map.legend.quest"), ("marker-waypoint", "map.legend.waypoint"),
                         ("marker-person", "map.filter.people"), ("marker-fishing", "map.filter.fishing") })
            {
                var swatch = new VisualElement();
                swatch.AddToClassList("marker");
                swatch.AddToClassList(kind);
                swatch.AddToClassList("legend-swatch");
                legend.Add(swatch);
                var label = new Label(kit[key]);
                label.AddToClassList("legend-label");
                legend.Add(label);
            }
            bar.Add(legend);
            _panel.Add(bar);
            root.Add(_panel);

            _frame.RegisterCallback<PointerDownEvent>(e => { _dragFrom = e.localPosition; _dragged = false; _frame.CapturePointer(e.pointerId); });
            _frame.RegisterCallback<PointerMoveEvent>(Drag);
            _frame.RegisterCallback<PointerUpEvent>(Release);
            _frame.RegisterCallback<WheelEvent>(e => { Zoom(-Mathf.Sign(e.delta.y) * 0.25f); e.StopPropagation(); });
            _frame.RegisterCallback<NavigationMoveEvent>(e => { Pan(new Vector2(e.move.x, -e.move.y) * 0.04f / _zoom); e.StopPropagation(); });
            _frame.RegisterCallback<NavigationSubmitEvent>(e => SetWaypoint(_centre));
        }

        public bool IsOpen => UiKit.IsVisible(_panel);
        public float Zoom1 => _zoom;
        public int MarkerCount => _used;

        public void Show()
        {
            UiKit.SetVisible(_panel, true);
            CentreOnPlayer();
            _frame.Focus();
        }

        public void Hide() => UiKit.SetVisible(_panel, false);

        public void Zoom(float amount) => _zoom = Mathf.Clamp(_zoom * (1f + amount), 1f, 5f);

        public void Pan(Vector2 delta) => _centre = Clamp(_centre + delta);

        public void CentreOnPlayer()
        {
            MapPoint uv = _projection.ToMap(_player.position.x, _player.position.z);
            _centre = Clamp(new Vector2(uv.X, uv.Z));
        }

        /// <summary>A waypoint on the ground at this map position (0..1).</summary>
        public void SetWaypoint(Vector2 map)
        {
            MapPoint world = _projection.ToWorld(new MapPoint(map.x, map.y));
            _kit.Game.State.Locations.Waypoint = world;
            _kit.Play(_kit.Sounds.Confirm);
        }

        private Vector2 Clamp(Vector2 centre)
        {
            float half = 0.5f / _zoom;
            return new Vector2(Mathf.Clamp(centre.x, half, 1f - half), Mathf.Clamp(centre.y, half, 1f - half));
        }

        private void Toggle(string filter)
        {
            _filters[filter] = !_filters[filter];
            _panel.Q<Button>("map-filter-" + filter).EnableInClassList("selected", _filters[filter]);
        }

        private float Side => Mathf.Min(_frame.resolvedStyle.width, _frame.resolvedStyle.height);

        private void Drag(PointerMoveEvent e)
        {
            if (!_dragFrom.HasValue || Side <= 0f) return;
            Vector2 delta = (Vector2)e.localPosition - _dragFrom.Value;
            if (delta.magnitude > 4f) _dragged = true;
            if (!_dragged) return;
            float scale = 1f / (Side * _zoom);
            Pan(new Vector2(-delta.x * scale, delta.y * scale));
            _dragFrom = e.localPosition;
        }

        private void Release(PointerUpEvent e)
        {
            _frame.ReleasePointer(e.pointerId);
            if (_dragFrom.HasValue && !_dragged) SetWaypoint(ToMap(e.localPosition));
            _dragFrom = null;
        }

        /// <summary>From a point in the frame to the map.</summary>
        public Vector2 ToMap(Vector2 local)
        {
            float side = Side;
            Vector2 offset = local - new Vector2(_frame.resolvedStyle.width, _frame.resolvedStyle.height) * 0.5f;
            return new Vector2(_centre.x + offset.x / (side * _zoom), _centre.y - offset.y / (side * _zoom));
        }

        private Vector2 ToFrame(float x, float z)
        {
            MapPoint uv = _projection.ToMap(x, z);
            float side = Side;
            return new Vector2(_frame.resolvedStyle.width * 0.5f + (uv.X - _centre.x) * side * _zoom, _frame.resolvedStyle.height * 0.5f - (uv.Z - _centre.y) * side * _zoom);
        }

        public void Update()
        {
            if (!IsOpen || Side <= 0f) return;
            float side = Side * _zoom;
            _map.style.width = _map.style.height = side;
            _map.style.left = _frame.resolvedStyle.width * 0.5f - _centre.x * side;
            _map.style.top = _frame.resolvedStyle.height * 0.5f - (1f - _centre.y) * side;
            var state = _kit.Game.State;
            UiKit.SetVisible(_clear, state.Locations.Waypoint.HasValue);

            _used = 0;
            Marker("marker-player", _player.position, null, _player.eulerAngles.y);
            Vector3? goal = _objective != null ? _objective.Where(state) : null;
            if (goal.HasValue) Marker("marker-quest", goal.Value, null);
            if (state.Locations.Waypoint is MapPoint waypoint) Marker("marker-waypoint", new Vector3(waypoint.X, 0f, waypoint.Z), null);
            foreach (PlaceDefinition place in state.Locations.Visible)
            {
                if (place.Kind == PlaceKind.Region || !state.Locations.IsDiscovered(place.Id)) continue;
                bool fishing = place.Kind == PlaceKind.Fishing;
                if (fishing && !_filters["fishing"] || !fishing && !_filters["places"]) continue;
                Marker(fishing ? "marker-fishing" : place.Kind == PlaceKind.Building ? "marker-building" : "marker-place", new Vector3(place.Centre.X, 0f, place.Centre.Z), _kit[place.NameKey]);
            }
            if (_filters["people"])
                foreach (VillageResident resident in _residents)
                    if (resident != null && !resident.IsHidden && state.Greetings.HasMet(resident.Id)) Marker("marker-person", resident.transform.position, _kit.Game.Texts.Get(resident.NameKey));
            for (int i = _used; i < _pool.Count; i++) UiKit.SetVisible(_pool[i], false);
        }

        private void Marker(string kind, Vector3 world, string label, float? rotation = null)
        {
            if (_used == _pool.Count)
            {
                var created = new VisualElement { pickingMode = PickingMode.Ignore };
                var text = new Label { pickingMode = PickingMode.Ignore };
                text.AddToClassList("map-label");
                created.Add(text);
                _markers.Add(created);
                _pool.Add(created);
            }
            VisualElement marker = _pool[_used++];
            marker.ClearClassList();
            marker.AddToClassList("marker");
            marker.AddToClassList("map-marker");
            marker.AddToClassList(kind);
            var name = (Label)marker[0];
            name.text = label ?? string.Empty;
            UiKit.SetVisible(name, label != null);
            Vector2 at = ToFrame(world.x, world.z);
            marker.style.left = at.x;
            marker.style.top = at.y;
            marker.style.rotate = new Rotate(rotation ?? 0f);
            UiKit.SetVisible(marker, at.x >= 0f && at.y >= 0f && at.x <= _frame.resolvedStyle.width && at.y <= _frame.resolvedStyle.height);
        }
    }
}
