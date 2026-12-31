using UnityEngine;
using UnityEngine.UI;

namespace Shooter
{
    /// <summary>
    /// First-person shooter rig. Frozen before the buzzer and after the stage
    /// ends; in between it walks, looks, fires, and reloads via the gun.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Refs")]
        public Transform cameraPivot;
        public GameInput input;
        public Gun gun;

        [Header("Movement")]
        public float moveSpeed = 6f;
        public float gravity = -20f;

        [Header("Look")]
        public float lookSensitivity = 2.0f;
        public float minPitch = -80f;
        public float maxPitch = 80f;

        [Header("Sights")]
        public Camera view;
        public Graphic crosshair;      // the pistol's own sights take over from it
        public float aimZoom = 1.35f;  // how much closer things look
        public float aimTime = 0.14f;  // seconds to bring the sights up
        public float aimPace = 0.55f;  // walking speed while aiming

        CharacterController _cc;
        float _pitch;
        float _verticalVel;
        bool _frozen = true;   // start frozen until the buzzer
        float _aim;            // 0 at the hip .. 1 at the eye
        float _hipView;        // field of view without the zoom

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (input == null) input = FindAnyObjectByType<GameInput>();
            if (gun == null) gun = GetComponentInChildren<Gun>();
            if (view != null) _hipView = view.fieldOfView;
        }

        public void Freeze(bool frozen)
        {
            _frozen = frozen;
            if (frozen && input != null) input.LowerSights();
        }

        /// <summary>Bring the sights up or down, with the zoom, and swap them for the crosshair.</summary>
        void RaiseSights()
        {
            if (gun == null || view == null) return;
            bool up = !_frozen && input != null && input.Aim && !gun.Reloading;
            float aim = Mathf.MoveTowards(_aim, up ? 1f : 0f, Time.deltaTime / aimTime);
            if (aim == _aim) return;
            _aim = aim;
            gun.Sights = Mathf.SmoothStep(0f, 1f, aim);
            view.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(_hipView * 0.5f * Mathf.Deg2Rad) / Zoom);
            if (crosshair != null) crosshair.enabled = aim < 0.5f;
        }

        float Zoom => gun == null ? 1f : Mathf.Lerp(1f, aimZoom, gun.Sights);

        void Update()
        {
            RaiseSights();
            if (_frozen || input == null) return;

            // Look
            Vector2 look = input.Look * lookSensitivity / Zoom;
            transform.Rotate(Vector3.up, look.x, Space.Self);
            _pitch = Mathf.Clamp(_pitch - look.y, minPitch, maxPitch);
            if (cameraPivot != null)
                cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            // Move
            Vector2 m = input.Move;
            Vector3 wish = transform.right * m.x + transform.forward * m.y;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            if (_cc.isGrounded) _verticalVel = -2f;
            _verticalVel += gravity * Time.deltaTime;
            float speed = moveSpeed * (gun == null ? 1f : Mathf.Lerp(1f, aimPace, gun.Sights));
            _cc.Move((wish * speed + Vector3.up * _verticalVel) * Time.deltaTime);

            // Shoot / reload
            if (gun != null)
            {
                if (input.Fire) gun.PullTrigger();
                if (input.Reload) gun.Reload();
            }
        }
    }
}
