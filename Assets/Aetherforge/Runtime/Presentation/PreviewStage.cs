using Aetherforge.Character;
using Aetherforge.Domain.Inventory;
using Aetherforge.Session;
using Aetherforge.Settings;
using UnityEngine;

namespace Aetherforge.Presentation
{
    public enum PreviewFraming { Full, Upper, Face, Back }
    public enum PreviewGait { Idle, Walk, Run, Guard }

    /// <summary>
    /// Turntable showing a character. Only a view: it has no input, no inventory and no sound,
    /// and neither draws nor animates while closed.
    /// </summary>
    public sealed class PreviewStage : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed"), Grounded = Animator.StringToHash("Grounded"), CycleRate = Animator.StringToHash("CycleRate");

        private static readonly int Combat = Animator.StringToHash("Combat");

        [SerializeField] private Camera _camera;
        [SerializeField] private CharacterView _view;
        [SerializeField] private Transform _turntable;
        /// <summary>Neutral studio light, then outdoor light when there is one.</summary>
        [SerializeField] private GameObject[] _lights;
        [SerializeField] private Vector2 _zoomRange = new Vector2(0.55f, 1.6f);
        /// <summary>Height aimed at and distance for the whole figure: leaves room for the controls below it.</summary>
        [SerializeField] private Vector2 _figure = new Vector2(0.93f, 4.1f);
        [SerializeField] private float _turnOffset;
        /// <summary>Sideways room left for the interface, as a fraction of the screen.</summary>
        [SerializeField] private float _sideShift;

        private float _yaw, _yawTarget, _zoom = 1f, _zoomTarget = 1f, _height = 1f, _distance = 4f, _speed;
        private PreviewFraming _framing;
        private PreviewGait _gait;
        private bool _snap = true;
        private RuntimeAnimatorController _guardController;
        private bool _hasCombat;
        private AnimationClip _bowGuard;
        private bool _bowGuardResolved;

        public CharacterView View => _view;
        public Camera Lens => _camera;

        /// <summary>Image drawn by the camera when it does not own the screen.</summary>
        public RenderTexture Target => _camera.targetTexture;
        public bool IsOpen { get; private set; }
        public float Yaw => _yawTarget;
        public float Zoom => _zoomTarget;
        public PreviewFraming Framing => _framing;
        public bool IsOutdoor { get; private set; }
        public PreviewGait Gait => _gait;
        public bool AutoPreviewGuard { get; set; }

        private void Awake()
        {
            if (!IsOpen) _camera.enabled = _camera.targetTexture == null;
        }

        /// <summary>Shows a look; realistic false shows the modular body (the creator dresses it).</summary>
        public void Open(CharacterLook look, bool realistic = true)
        {
            _view.UseRealistic = realistic;
            if (!IsOpen)
            {
                IsOpen = true;
                _snap = true;
                gameObject.SetActive(true);
                _camera.enabled = true;
            }
            _view.Apply(look);
            bool bow = look.TryGet(EquipmentSlot.MainHand, out ItemId main) && StartingWeapons.IsBow(main);
            if (bow && !_bowGuardResolved)
            {
                _bowGuard = Resources.Load<AnimationClip>("Postures/GardeArc");
                _bowGuardResolved = true;
            }
            _view.Body.SetPreviewGuard(bow ? _bowGuard : null);
            _view.Body.Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            if (_snap) Place();
        }

        /// <summary>
        /// Builds the mirror character and draws it once while the scene loads: done on first opening
        /// instead, it stalled the game for half a second.
        /// </summary>
        public void Prewarm(CharacterLook look)
        {
            if (Target == null || IsOpen) return;
            Open(look);
            _camera.Render();
            Close();
        }

        public void Close()
        {
            IsOpen = false;
            _camera.enabled = false;
            gameObject.SetActive(false);
        }

        public void Turn(float degrees) => _yawTarget += degrees;
        public void ZoomBy(float amount) => _zoomTarget = Mathf.Clamp(_zoomTarget * (1f - amount), _zoomRange.x, _zoomRange.y);
        public void SetGait(PreviewGait gait) => _gait = gait;

        public void Frame(PreviewFraming framing)
        {
            if (framing == PreviewFraming.Back || _framing == PreviewFraming.Back) _yawTarget = Mathf.Round(_yawTarget / 360f) * 360f + (framing == PreviewFraming.Back ? 180f : 0f);
            _framing = framing;
            _zoomTarget = 1f;
        }

        public void ResetView()
        {
            _framing = PreviewFraming.Full;
            _yawTarget = Mathf.Round(_yawTarget / 360f) * 360f;
            _zoomTarget = 1f;
        }

        public void SetOutdoor(bool outdoor)
        {
            IsOutdoor = outdoor;
            for (int i = 0; i < _lights.Length; i++) _lights[i].SetActive(i == (outdoor ? 1 : 0));
        }

        private void LateUpdate()
        {
            if (IsOpen && _view.Body != null) Place();
        }

        private void Place()
        {
            float blend = _snap || GameContext.Current.Settings.IsOn(SettingId.ReducedMotion) ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 9f);
            _snap = false;
            _yaw = Mathf.Lerp(_yaw, _yawTarget, blend);
            _zoom = Mathf.Lerp(_zoom, _zoomTarget, blend);
            _turntable.localRotation = Quaternion.Euler(0f, _yaw + _turnOffset, 0f);

            float scale = _view.transform.localScale.y, height, distance;
            switch (_framing)
            {
                case PreviewFraming.Face: height = 1.66f * scale; distance = 1.05f; break;
                case PreviewFraming.Upper: height = 1.38f * scale; distance = 2.1f; break;
                default: height = _figure.x * scale; distance = _figure.y; break;
            }
            _height = Mathf.Lerp(_height, height, blend);
            _distance = Mathf.Lerp(_distance, distance, blend);
            Transform lens = _camera.transform;
            Vector3 target = _turntable.position + Vector3.up * _height;
            float reach = _distance * _zoom, side = reach * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * _camera.aspect * _sideShift;
            lens.position = target + transform.forward * reach + transform.right * side + Vector3.up * (reach * 0.04f);
            lens.rotation = Quaternion.LookRotation(target + transform.right * side - lens.position);
        }

        private void Update()
        {
            if (!IsOpen || _view.Body == null) return;
            Animator animator = _view.Body.Animator;
            float targetSpeed = _gait == PreviewGait.Walk ? 2.2f : _gait == PreviewGait.Run ? 4.5f : 0f;
            _speed = Mathf.MoveTowards(_speed, targetSpeed, Time.unscaledDeltaTime * 7f);
            animator.SetBool(Grounded, true);
            if (_guardController != animator.runtimeAnimatorController)
            {
                _guardController = animator.runtimeAnimatorController;
                _hasCombat = System.Array.Exists(animator.parameters, parameter => parameter.nameHash == Combat);
            }
            if (_hasCombat)
            {
                CharacterLook look = _view.Look;
                bool armed = look.TryGet(EquipmentSlot.MainHand, out _) || look.TryGet(EquipmentSlot.OffHand, out _);
                animator.SetBool(Combat, armed && (_gait == PreviewGait.Guard || Target != null));
            }
            animator.SetFloat(Speed, _speed);
            animator.SetFloat(CycleRate, _speed > 0.3f ? 1f / _view.transform.localScale.y : 1f);
        }
    }
}
