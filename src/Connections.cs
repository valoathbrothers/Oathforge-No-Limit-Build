using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace OathforgeNoLimitBuild
{
    internal static class VehicleSupport
    {
        private static Type host;

        // Use the same parent marker as ValheimRAFT's support prefix. Do not
        // load an optional assembly or depend on one particular ship prefab.
        internal static bool Detect()
        {
            host = null;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name != "ValheimVehicles") continue;
                var candidate = assembly.GetType("ValheimVehicles.Interfaces.IPieceActivatorHost", false);
                if (candidate == null || !candidate.IsInterface) continue;
                host = candidate;
                Connections.Clear();
                return true;
            }
            return false;
        }

        internal static bool Manages(Component part) => host != null && part.GetComponentInParent(host, true);
    }

    // Wear and highlight checks run on Unity's main thread. Reuse the search
    // buffers and walk iteratively so a long bridge cannot overflow the stack.
    internal static class Connections
    {
        private sealed class Identity : IEqualityComparer<WearNTear>
        {
            public bool Equals(WearNTear a, WearNTear b) => ReferenceEquals(a, b);
            public int GetHashCode(WearNTear item) => RuntimeHelpers.GetHashCode(item);
        }

        private static readonly Identity Keys = new Identity();
        private static readonly HashSet<WearNTear> Grounded = new HashSet<WearNTear>(Keys);
        private static readonly HashSet<WearNTear> Detached = new HashSet<WearNTear>(Keys);
        private static readonly Dictionary<WearNTear, WearNTear> Parent =
            new Dictionary<WearNTear, WearNTear>(Keys);
        private static readonly List<WearNTear> Queue = new List<WearNTear>();
        private static readonly List<WearNTear> Neighbors = new List<WearNTear>();
        private static float lastCheck, expires;

        internal static void Clear()
        {
            Grounded.Clear();
            Detached.Clear();
            lastCheck = expires = 0;
        }

        internal static void Removed(WearNTear part)
        {
            if (Grounded.Contains(part)) Grounded.Clear();
            Detached.Remove(part);
        }

        internal static void Placed() => Detached.Clear();

        internal static bool Anchored(WearNTear start, int mask)
        {
            if (!start || mask == 0 || VehicleSupport.Manages(start)) return false;
            float now = Time.time;
            if (now != lastCheck) Detached.Clear();
            // Terrain edits and moving world objects may have no piece callback.
            if (now < lastCheck || now >= expires)
            {
                Grounded.Clear();
                expires = now + 0.5f;
            }
            lastCheck = now;
            if (Grounded.Contains(start)) return true;
            if (Detached.Contains(start)) return false;

            Parent.Add(start, null);
            Queue.Add(start);
            try
            {
                for (int i = 0; i < Queue.Count; ++i)
                {
                    var current = Queue[i];
                    if (i != 0 && VehicleSupport.Manages(current)) continue;
                    Neighbors.Clear();
                    // Only an actual link to an out-of-area piece can defer a
                    // collapse at the edge of the simulation. Never the root alone.
                    bool boundary = i != 0 && Contacts.OutsideArea(current);
                    if (boundary || Grounded.Contains(current) || Contacts.Scan(current, mask, Neighbors))
                    {
                        // Only the successful path is proven. Other branches may
                        // touch a decoration that cannot carry support in reverse.
                        var first = boundary ? Parent[current] : current;
                        for (var p = first; !ReferenceEquals(p, null); p = Parent[p])
                            Grounded.Add(p);
                        return true;
                    }

                    foreach (var next in Neighbors)
                    {
                        if (!next || !next.m_supports || Parent.ContainsKey(next) || Detached.Contains(next))
                            continue;
                        Parent.Add(next, current);
                        Queue.Add(next);
                    }
                }

                // Exhausting the component proves that even a closed loop has
                // no anchor. Reuse this answer only within this frame.
                foreach (var part in Queue) Detached.Add(part);
                return false;
            }
            finally
            {
                Parent.Clear();
                Queue.Clear();
                Neighbors.Clear();
            }
        }
    }

    internal static class Contacts
    {
        private static readonly List<Collider> Shapes = new List<Collider>();
        private static Collider[] hits = new Collider[128];

        internal static bool OutsideArea(WearNTear part)
        {
            var scene = ZNetScene.instance;
            return scene && scene.OutsideActiveArea(part.transform.position);
        }

        internal static bool Scan(WearNTear part, int mask, List<WearNTear> neighbors)
        {
            part.GetComponentsInChildren(false, Shapes);
            try
            {
                foreach (var shape in Shapes)
                {
                    if (!shape || !shape.enabled || shape.isTrigger || shape.attachedRigidbody) continue;
                    int count = Overlaps(shape, mask);
                    try
                    {
                        for (int i = 0; i < count; ++i)
                        {
                            var hit = hits[i];
                            if (!hit || hit.attachedRigidbody || Shapes.Contains(hit)) continue;
                            var other = hit.GetComponentInParent<WearNTear>();
                            // Static world geometry, e.g. terrain, trees or rocks.
                            if (!other)
                            {
                                if (!VehicleSupport.Manages(hit)) return true;
                                continue;
                            }
                            if (!ReferenceEquals(other, part)) neighbors.Add(other);
                        }
                    }
                    finally { Array.Clear(hits, 0, count); }
                }
                return false;
            }
            finally { Shapes.Clear(); }
        }

        private static int Overlaps(Collider shape, int mask)
        {
            Vector3 center, size;
            Quaternion rotation;
            if (shape is BoxCollider box)
            {
                var transform = box.transform;
                center = transform.TransformPoint(box.center);
                rotation = transform.rotation;
                size = Vector3.Scale(box.size, transform.lossyScale);
                size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            }
            else
            {
                var bounds = shape.bounds;
                center = bounds.center;
                size = bounds.size;
                rotation = Quaternion.identity;
            }

            // Use Valheim's 15 cm support tolerance on each side. Retry dense
            // overlaps so a full result buffer cannot hide the only support.
            var half = size * 0.5f + Vector3.one * 0.15f;
            while (true)
            {
                int count = Physics.OverlapBoxNonAlloc(center, half, hits, rotation, mask,
                    QueryTriggerInteraction.Ignore);
                if (count < hits.Length) return count;
                hits = new Collider[hits.Length * 2];
            }
        }
    }
}
