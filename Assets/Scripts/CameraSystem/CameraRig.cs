using CubeWorld.Core;
using CubeWorld.InputHandling;
using UnityEngine;

namespace CubeWorld.CameraSystem
{
    /// <summary>
    /// Cámara estilo Unrailed: alta, inclinada, con poco ángulo de visión y siguiendo al personaje.
    ///
    /// Girar (se puede hacer andando; al soltar se queda el ángulo):
    ///  - clic DERECHO mantenido + mover el ratón: siempre;
    ///  - clic izquierdo en un sitio donde no puedes actuar (fuera de tu radio, en el vacío):
    ///    PlayerInteraction llama a BeginDrag().
    /// La cámara puede bajar casi hasta el suelo para ver la parte de abajo de los cubos;
    /// nunca atraviesa la plataforma.
    /// La tecla R vuelve a la vista por defecto. La rueda del ratón hace zoom.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        private const float MaxPitch = 85f;
        private const float MinDistance = 8f, MaxDistance = 50f;

        private GameContext _ctx;
        private Camera _cam;
        private Transform _target;
        private Vector3 _focus;

        private bool _pressing;       // clic mantenido que puede convertirse en giro
        private bool _rightButton;    // el giro va con el botón derecho
        private Vector2 _pressStart, _lastMouse;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float Distance { get; private set; }

        /// <summary>Hay un clic de giro en curso (aunque todavía no se haya movido el ratón).</summary>
        public bool IsDragging => _pressing;

        public void Init(GameContext ctx, Camera cam, Transform target)
        {
            _ctx = ctx;
            _cam = cam;
            _target = target;
            _cam.fieldOfView = ctx.Config.cameraFieldOfView;
            ResetView();
            _focus = FocusPoint();
            Apply();
        }

        /// <summary>Empieza un posible giro con el clic actual.</summary>
        public void BeginDrag(Vector2 mousePosition) => BeginDrag(mousePosition, false);

        private void BeginDrag(Vector2 mousePosition, bool rightButton)
        {
            _pressing = true;
            _rightButton = rightButton;
            _pressStart = mousePosition;
            _lastMouse = mousePosition;
        }

        public void ResetView()
        {
            SetView(_ctx.Config.cameraYaw, _ctx.Config.cameraPitch, _ctx.Config.cameraDistance);
        }

        public void SetView(float yaw, float pitch, float distance)
        {
            Yaw = yaw;
            Pitch = Mathf.Clamp(pitch, _ctx.Config.cameraMinPitch, MaxPitch);
            Distance = Mathf.Clamp(distance, MinDistance, MaxDistance);
        }

        private void LateUpdate()
        {
            if (_ctx == null) return;
            Vector2 mouse = InputAdapter.MousePosition;
            bool overUI = _ctx.Hud != null && _ctx.Hud.IsPointerOverUI(mouse);

            // Mientras se compra en la tienda, la cámara tampoco se toca.
            bool frozen = _ctx.Hud != null && _ctx.Hud.ShopOpen;
            if (frozen) _pressing = false;

            if (!frozen && InputAdapter.GetKeyDown(GameKey.ResetCamera)) ResetView();

            if (!frozen && !_pressing && InputAdapter.RightClickDown && !overUI) BeginDrag(mouse, true);

            if (_pressing)
            {
                bool held = _rightButton ? InputAdapter.RightHeld : InputAdapter.LeftHeld;
                if (!held)
                {
                    _pressing = false;
                }
                else if (_rightButton || (mouse - _pressStart).magnitude >= _ctx.Config.cameraDragThreshold)
                {
                    Vector2 delta = mouse - _lastMouse;
                    float s = _ctx.Config.cameraRotateSensitivity;
                    SetView(Yaw + delta.x * s, Pitch - delta.y * s, Distance);
                }
                _lastMouse = mouse;
            }

            float scroll = InputAdapter.ScrollDelta;
            if (!frozen && scroll != 0f && !overUI) SetView(Yaw, Pitch, Distance - scroll * 2f);

            float follow = 1f - Mathf.Exp(-8f * Time.deltaTime);
            _focus = Vector3.Lerp(_focus, FocusPoint(), follow);
            Apply();
        }

        private Vector3 FocusPoint() => _target.position + Vector3.up * 0.8f;

        private void Apply()
        {
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 position = _focus - rot * Vector3.forward * Distance;

            // Si la cámara quedaría bajo la plataforma, se queda a ras de suelo mirando al personaje
            // (así se ve la parte de abajo de los cubos que tienes encima).
            float minY = _ctx.Config.cameraMinHeight;
            if (position.y < minY)
            {
                position.y = minY;
                rot = Quaternion.LookRotation(_focus - position, Vector3.up);
            }
            _cam.transform.SetPositionAndRotation(position, rot);
        }
    }
}
