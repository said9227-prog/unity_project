using UnityEngine;

namespace TankCommander
{
    /// <summary>Main gun: ammo, reload timer, pooled projectile launch, muzzle flash and recoil.</summary>
    public class TankWeaponSystem : MonoBehaviour
    {
        public bool isPlayer;
        public bool infiniteAmmo;
        public GameObject projectilePrefab;
        public GameObject explosionPrefab;
        public int maxAmmo = 40;
        public float reloadTime = 2.5f;
        public float muzzleSpeed = 75f;
        public float damage = 45f;
        public float spreadDegrees = 0f;

        public int Ammo { get; private set; }
        public float ReloadProgress { get; private set; }
        public bool IsReloading { get { return ReloadProgress < 1f; } }
        public bool Ready { get { return ReloadProgress >= 1f && (infiniteAmmo || Ammo > 0); } }
        public event System.Action Fired;

        Transform barrel, muzzle;
        Vector3 barrelRest;
        float recoil;
        float reloadStart;

        void Awake()
        {
            barrel = transform.Find("Turret/Barrel");
            muzzle = transform.Find("Turret/Barrel/Muzzle");
            if (barrel != null) barrelRest = barrel.localPosition;
            Ammo = maxAmmo;
            ReloadProgress = 1f;
        }

        void Start()
        {
            ObjectPool.Prewarm(projectilePrefab, isPlayer ? 6 : 3);
            ObjectPool.Prewarm(explosionPrefab, isPlayer ? 6 : 3);
        }

        public void Configure(int ammo, float reloadSeconds, float damagePerShell)
        {
            maxAmmo = ammo;
            Ammo = ammo;
            reloadTime = reloadSeconds;
            damage = damagePerShell;
        }

        void Update()
        {
            if (ReloadProgress < 1f)
                ReloadProgress = Mathf.Clamp01((Time.time - reloadStart) / Mathf.Max(0.01f, reloadTime));

            if (recoil > 0f) recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 2.5f);
            if (barrel != null) barrel.localPosition = barrelRest + new Vector3(0f, 0f, -recoil);

            if (isPlayer)
            {
                var mc = MobileControls.Instance;
                if (mc != null && mc.FireHeld) TryFire();
            }
        }

        public bool TryFire()
        {
            if (!Ready || projectilePrefab == null || muzzle == null) return false;

            if (!infiniteAmmo) Ammo--;
            ReloadProgress = 0f;
            reloadStart = Time.time;
            recoil = 0.35f;

            Vector3 dir = muzzle.forward;
            if (spreadDegrees > 0f)
                dir = Quaternion.Euler(Random.Range(-spreadDegrees, spreadDegrees), Random.Range(-spreadDegrees, spreadDegrees), 0f) * dir;

            var go = ObjectPool.Get(projectilePrefab, muzzle.position, Quaternion.LookRotation(dir));
            var p = go.GetComponent<ProjectileController>();
            if (p != null)
            {
                if (explosionPrefab != null) p.explosionPrefab = explosionPrefab;
                p.Launch(muzzle.position, dir, muzzleSpeed, damage, transform, isPlayer);
            }

            ExplosionController.Spawn(explosionPrefab, muzzle.position + dir * 0.6f, muzzle.rotation,
                ExplosionController.Kind.MuzzleFlash, 0.8f);
            ProceduralAudio.PlayAt(ProceduralAudio.Cannon, muzzle.position, isPlayer ? 1f : 0.9f);
            ProceduralAudio.PlayAt(ProceduralAudio.Reload, transform.position, 0.5f);

            if (Fired != null) Fired();
            return true;
        }
    }
}
