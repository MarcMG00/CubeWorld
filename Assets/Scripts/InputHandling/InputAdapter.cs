using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CubeWorld.InputHandling
{
    public enum GameKey
    {
        Interact,   // E
        Inventory,  // Q (abre/cierra el inventario)
        Cancel,     // Escape
        Jump,       // Barra espaciadora
        ResetCamera, // R
        EdgeGuard,  // C (no caerse de los bordes)
    }

    /// <summary>
    /// Único sitio del juego que lee teclado y ratón.
    /// Unity tiene dos sistemas de entrada (el antiguo "Input Manager" y el nuevo "Input System").
    /// Según cómo esté configurado tu proyecto se usa uno u otro automáticamente,
    /// así el resto del código no tiene que preocuparse. Si mañana quieres mando de Switch,
    /// solo hay que tocar este archivo.
    /// </summary>
    public static class InputAdapter
    {
#if ENABLE_INPUT_SYSTEM
        public static Vector2 MousePosition =>
            Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

        public static bool LeftClickDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool LeftHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool RightClickDown => Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        public static bool RightHeld => Mouse.current != null && Mouse.current.rightButton.isPressed;

        /// <summary>+1 / -1 por "muesca" de rueda (0 si no se mueve).</summary>
        public static float ScrollDelta
        {
            get
            {
                if (Mouse.current == null) return 0f;
                float y = Mouse.current.scroll.ReadValue().y;
                return Mathf.Abs(y) < 0.01f ? 0f : Mathf.Sign(y);
            }
        }

        public static Vector2 Move()
        {
            var k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
                    - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
                    - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        public static bool GetKeyDown(GameKey key)
        {
            var k = Keyboard.current;
            if (k == null) return false;
            switch (key)
            {
                case GameKey.Interact: return k.eKey.wasPressedThisFrame;
                case GameKey.Inventory: return k.qKey.wasPressedThisFrame;
                case GameKey.Cancel: return k.escapeKey.wasPressedThisFrame;
                case GameKey.Jump: return k.spaceKey.wasPressedThisFrame;
                case GameKey.ResetCamera: return k.rKey.wasPressedThisFrame;
                case GameKey.EdgeGuard: return k.cKey.wasPressedThisFrame;
                default: return false;
            }
        }
#else
        public static Vector2 MousePosition => Input.mousePosition;
        public static bool LeftClickDown => Input.GetMouseButtonDown(0);
        public static bool LeftHeld => Input.GetMouseButton(0);
        public static bool RightClickDown => Input.GetMouseButtonDown(1);
        public static bool RightHeld => Input.GetMouseButton(1);

        public static float ScrollDelta
        {
            get
            {
                float y = Input.mouseScrollDelta.y;
                return Mathf.Abs(y) < 0.01f ? 0f : Mathf.Sign(y);
            }
        }

        public static Vector2 Move()
        {
            float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        public static bool GetKeyDown(GameKey key)
        {
            switch (key)
            {
                case GameKey.Interact: return Input.GetKeyDown(KeyCode.E);
                case GameKey.Inventory: return Input.GetKeyDown(KeyCode.Q);
                case GameKey.Cancel: return Input.GetKeyDown(KeyCode.Escape);
                case GameKey.Jump: return Input.GetKeyDown(KeyCode.Space);
                case GameKey.ResetCamera: return Input.GetKeyDown(KeyCode.R);
                case GameKey.EdgeGuard: return Input.GetKeyDown(KeyCode.C);
                default: return false;
            }
        }
#endif
    }
}
