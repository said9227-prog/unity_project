using System.Collections.Generic;
using UnityEngine;

namespace TankCommander
{
    /// <summary>Static helpers that apply direct and splash damage between teams.</summary>
    public static class DamageSystem
    {
        static readonly Collider[] buffer = new Collider[32];
        static readonly HashSet<TankHealth> seen = new HashSet<TankHealth>();

        /// <summary>Applies full damage to the tank owning the collider. Returns the tank hit (or null).</summary>
        public static TankHealth ApplyDirect(Collider collider, float damage, bool fromPlayer)
        {
            if (collider == null) return null;
            var h = collider.GetComponentInParent<TankHealth>();
            if (h == null || h.IsDead || h.isPlayer == fromPlayer) return null;
            h.TakeDamage(damage);
            return h;
        }

        /// <summary>Splash damage with linear falloff (25% minimum at the edge).</summary>
        public static void ApplyRadial(Vector3 point, float radius, float maxDamage, bool fromPlayer, TankHealth exclude)
        {
            int n = Physics.OverlapSphereNonAlloc(point, radius, buffer, ~0, QueryTriggerInteraction.Ignore);
            seen.Clear();
            for (int i = 0; i < n; i++)
            {
                var h = buffer[i].GetComponentInParent<TankHealth>();
                if (h == null || h == exclude || h.IsDead || h.isPlayer == fromPlayer) continue;
                if (!seen.Add(h)) continue;
                float d = Vector3.Distance(point, buffer[i].ClosestPoint(point));
                float falloff = 1f - Mathf.Clamp01(d / radius);
                h.TakeDamage(maxDamage * (0.25f + 0.75f * falloff));
            }
        }
    }
}
