using UnityEngine;

namespace Shooter
{
    /// <summary>
    /// Hitscan pistol with a magazine and reload. Only fires while
    /// <see cref="Active"/> (set by the match once the buzzer sounds). Raycasts
    /// from the camera centre and reports impacts to paper / steel targets.
    /// </summary>
    public class Gun : MonoBehaviour
    {
        [Header("Aim")]
        public Camera aimCamera;

        [Header("Ballistics")]
        public float range = 120f;
        public float fireRate = 10f;           // fastest shots per second; one shot per trigger pull
        public LayerMask hitMask = ~0;
        public float hipSpread = 0.4f;         // degrees a shot can stray without the sights; none with them

        [Header("Magazine")]
        public int magCapacity = 10;
        public float reloadTime = 1.3f;

        [Header("Feedback")]
        public Light muzzleFlash;
        public Transform muzzle;
        public GameObject flashMesh;
        public LineRenderer tracer;
        public float tracerTime = 0.04f;

        public bool Active { get; set; }
        public int Ammo { get; private set; }
        public bool Reloading { get; private set; }
        public int MagCapacity => magCapacity;
        public int ShotsFired { get; private set; }

        /// <summary>How far the sights are up: 0 at the hip, 1 at the eye.</summary>
        public float Sights { get; set; }

        /// <summary>0 when not reloading, otherwise how far through it is (0..1).</summary>
        public float ReloadProgress =>
            Reloading ? Mathf.Clamp01(1f - (_reloadDoneAt - Time.time) / reloadTime) : 0f;

        float _nextShot;
        float _reloadDoneAt;
        float _tracerOffAt;
        float _flashOffAt;
        AudioSource _sfx;

        void Awake()
        {
            if (aimCamera == null) aimCamera = GetComponentInChildren<Camera>();
            if (aimCamera == null) aimCamera = Camera.main;
            Ammo = magCapacity;
            if (tracer != null) tracer.enabled = false;
            if (muzzleFlash != null) muzzleFlash.enabled = false;
            if (flashMesh != null) flashMesh.SetActive(false);

            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f; // 2D — always audible
        }

        /// <summary>One pull, one shot.</summary>
        public void PullTrigger()
        {
            if (!Active || Reloading || Ammo <= 0 || Time.time < _nextShot) return;
            _nextShot = Time.time + 1f / Mathf.Max(0.01f, fireRate);
            Shoot();
        }

        public void Reload()
        {
            if (Reloading || Ammo >= magCapacity) return;
            Reloading = true;
            _reloadDoneAt = Time.time + reloadTime;
        }

        void Update()
        {
            if (Reloading && Time.time >= _reloadDoneAt)
            {
                Reloading = false;
                Ammo = magCapacity;
            }

            if (tracer != null && tracer.enabled && Time.time >= _tracerOffAt) tracer.enabled = false;
            if (muzzleFlash != null && muzzleFlash.enabled && Time.time >= _flashOffAt)
            {
                muzzleFlash.enabled = false;
                if (flashMesh != null) flashMesh.SetActive(false);
            }
        }

        void Shoot()
        {
            Ammo--;
            ShotsFired++;
            if (_sfx != null)
            {
                _sfx.pitch = Random.Range(0.94f, 1.07f);
                _sfx.PlayOneShot(ProcAudio.Gunshot, 0.45f);
            }
            if (aimCamera == null) return;

            Vector3 origin = aimCamera.transform.position;
            Vector3 dir = aimCamera.transform.forward;
            // A touch screen has no right button, so its shots don't stray.
            if (GameInput.Instance == null || !GameInput.Instance.UsingTouch)
            {
                Vector2 stray = Random.insideUnitCircle * (Mathf.Tan(hipSpread * Mathf.Deg2Rad) * (1f - Sights));
                dir = (dir + aimCamera.transform.right * stray.x + aimCamera.transform.up * stray.y).normalized;
            }
            Vector3 end = origin + dir * range;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                var paper = hit.collider.GetComponentInParent<PaperTarget>();
                if (paper != null)
                {
                    paper.RegisterHit(hit.point);
                }
                else
                {
                    var steel = hit.collider.GetComponentInParent<SteelTarget>();
                    if (steel != null) steel.Hit();
                    else
                    {
                        var enemy = hit.collider.GetComponentInParent<Enemy>();
                        if (enemy != null) enemy.TakeHit(hit.point);
                    }
                }
            }

            ShowTracer(origin, end);
            ShowMuzzleFlash();
        }

        void ShowTracer(Vector3 from, Vector3 to)
        {
            if (tracer == null) return;
            tracer.positionCount = 2;
            tracer.SetPosition(0, muzzle != null ? muzzle.position : from);
            tracer.SetPosition(1, to);
            tracer.enabled = true;
            _tracerOffAt = Time.time + tracerTime;
        }

        void ShowMuzzleFlash()
        {
            if (muzzleFlash == null) return;
            muzzleFlash.enabled = true;
            if (flashMesh != null) flashMesh.SetActive(true);
            _flashOffAt = Time.time + tracerTime;
        }
    }
}
