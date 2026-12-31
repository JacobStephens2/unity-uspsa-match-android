using UnityEngine;
using UnityEngine.EventSystems;

namespace Shooter
{
    /// <summary>
    /// Unified input for desktop (keyboard + mouse) and mobile (touch).
    /// Mobile: left half = floating move-joystick, right half = look-drag,
    /// on-screen FIRE button calls <see cref="QueueFire"/>, RELOAD button
    /// calls <see cref="QueueReload"/>. Exposes Move / Look / Fire / Reload.
    /// </summary>
    public class GameInput : MonoBehaviour
    {
        public static GameInput Instance { get; private set; }

        [Header("Tuning")]
        public float mouseLookSpeed = 0.6f; // about 0.12 degrees a pixel
        public float touchLookSpeed = 50f; // half the degrees turned by a drag as long as the screen is high
        [Range(0.05f, 0.4f)] public float joystickRadiusFraction = 0.15f;

        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool Fire { get; private set; }     // true for one frame per trigger pull
        public bool Reload { get; private set; }   // true for one frame

        /// <summary>
        /// Aiming down the sights. Hold the right button, or click it to switch aiming on
        /// and off (a trackpad can't hold the right button and click the left one).
        /// </summary>
        public bool Aim { get; private set; }

        const float TapTime = 0.25f; // a shorter right click switches aiming on or off

        /// <summary>Whether the player is on a touch screen, going by what they last used.</summary>
        public bool UsingTouch { get; private set; }

        static bool _wantsMouse; // false while a menu needs the pointer
        bool _fireQueued;
        bool _reloadQueued;
        bool _wasAiming;
        float _aimPressedAt;
        int _moveFinger = -1;
        Vector2 _moveStart;
        int _lookFinger = -1;
        Vector2 _lookLast;

#if UNITY_WEBGL && !UNITY_EDITOR
        // Unity's web player counts mouse movement in the screen's own pixels, so a Retina screen would turn twice as fast.
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern float PagePixelRatio();
#else
        static float PagePixelRatio() => 1f;
#endif

        void Awake()
        {
            Instance = this;
            Input.simulateMouseWithTouches = false; // so a mouse click is always a real mouse
            UsingTouch = Application.isMobilePlatform;
#if UNITY_WEBGL && !UNITY_EDITOR
            // Report the mouse as free once the browser lets go of it.
            WebGLInput.stickyCursorLock = false;
#endif
        }

        /// <summary>Called by the on-screen Fire button (mobile).</summary>
        public void QueueFire() => _fireQueued = true;

        /// <summary>Called by the on-screen Reload button (mobile).</summary>
        public void QueueReload() => _reloadQueued = true;

        public void LowerSights() => Aim = false;

        void Update()
        {
            if (Input.touchCount > 0) UsingTouch = true;
            else if (Input.GetMouseButtonDown(0)) UsingTouch = false;

            if (UsingTouch) ReadTouch();
            else ReadDesktop();

            Reload = _reloadQueued || Input.GetKeyDown(KeyCode.R);
            _fireQueued = _reloadQueued = false;
        }

        void ReadDesktop()
        {
            Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (Move.sqrMagnitude > 1f) Move = Move.normalized;
            Look = Vector2.zero;
            Fire = false;

            // A browser lets go of the mouse when the player presses Esc. The
            // click that takes it back shouldn't also fire.
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Aim = false;
                if (_wantsMouse && Input.GetMouseButtonDown(0)) CaptureMouse();
                return;
            }
            Look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * (mouseLookSpeed / PagePixelRatio());
            Fire = Input.GetMouseButtonDown(0);

            if (Input.GetMouseButtonDown(1))
            {
                _wasAiming = Aim;
                Aim = true;
                _aimPressedAt = Time.unscaledTime;
            }
            if (Input.GetMouseButtonUp(1) && (_wasAiming || Time.unscaledTime - _aimPressedAt > TapTime)) Aim = false;
        }

        public static void CaptureMouse()
        {
            _wantsMouse = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public static void ReleaseMouse()
        {
            _wantsMouse = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void ReadTouch()
        {
            Aim = false;
            float halfW = Screen.width * 0.5f;
            float radius = Screen.height * joystickRadiusFraction;
            Vector2 move = Vector2.zero;
            Vector2 look = Vector2.zero;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);

                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId))
                {
                    if (t.fingerId == _moveFinger) _moveFinger = -1;
                    if (t.fingerId == _lookFinger) _lookFinger = -1;
                    continue;
                }

                bool ending = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;

                if (t.position.x < halfW)
                {
                    if (_moveFinger == -1 && t.phase == TouchPhase.Began)
                    {
                        _moveFinger = t.fingerId;
                        _moveStart = t.position;
                    }
                    if (t.fingerId == _moveFinger)
                    {
                        if (ending) _moveFinger = -1;
                        else
                        {
                            Vector2 d = (t.position - _moveStart) / radius;
                            if (d.sqrMagnitude > 1f) d = d.normalized;
                            move = d;
                        }
                    }
                }
                else
                {
                    if (_lookFinger == -1 && t.phase == TouchPhase.Began)
                    {
                        _lookFinger = t.fingerId;
                        _lookLast = t.position;
                    }
                    if (t.fingerId == _lookFinger)
                    {
                        if (ending) _lookFinger = -1;
                        else
                        {
                            look += (t.position - _lookLast) * (touchLookSpeed / Screen.height);
                            _lookLast = t.position;
                        }
                    }
                }
            }

            Move = move;
            Look = look;
            Fire = _fireQueued;
        }
    }
}
