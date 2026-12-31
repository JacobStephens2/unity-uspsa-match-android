using UnityEngine;

namespace Shooter
{
    /// <summary>
    /// Moves the pistol the player sees: a kick and a slide cycle for each shot,
    /// a dip out of view and back while reloading, and up to the eye for aiming.
    /// </summary>
    public class PistolView : MonoBehaviour
    {
        public Gun gun;
        public Transform slide;
        public Vector3 aimedPos = new Vector3(0f, -0.060f, 0.42f); // the tops of the sights level with the eye

        Vector3 _restPos;
        Quaternion _restRot;
        int _shots;
        float _kick; // 1 at the shot, back to 0

        void Awake()
        {
            _restPos = transform.localPosition;
            _restRot = transform.localRotation;
        }

        void LateUpdate()
        {
            if (gun == null) return;
            if (gun.ShotsFired != _shots)
            {
                _shots = gun.ShotsFired;
                _kick = 1f;
            }
            _kick = Mathf.MoveTowards(_kick, 0f, Time.deltaTime * 7f);

            float dip = Mathf.Sin(gun.ReloadProgress * Mathf.PI);
            float aim = gun.Sights;
            transform.localPosition = Vector3.Lerp(_restPos, aimedPos, aim)
                + new Vector3(0f, Mathf.Lerp(0.012f, 0.004f, aim) * _kick - 0.16f * dip, -0.045f * _kick);
            transform.localRotation = Quaternion.Slerp(_restRot, Quaternion.identity, aim)
                * Quaternion.Euler(Mathf.Lerp(-9f, -4f, aim) * _kick + 28f * dip, 0f, -14f * dip);
            if (slide != null) slide.localPosition = new Vector3(0f, 0f, -0.045f * _kick);
        }
    }
}
