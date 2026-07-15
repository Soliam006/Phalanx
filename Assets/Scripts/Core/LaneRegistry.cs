using System.Collections.Generic;

namespace SpartaDefense.Core
{
    /// <summary>
    /// High-performance, O(1) registration system for tracking targetable actors by lane.
    /// Combat targeting uses this registry instead of physics overlap queries, which keeps
    /// per-frame cost negligible and scales to dozens of units and enemies per lane.
    /// The registry is typed against <see cref="ITargetable"/> so callers never cast.
    /// </summary>
    public static class LaneRegistry
    {
        private static readonly Dictionary<int, List<ITargetable>> EnemiesByLane = new Dictionary<int, List<ITargetable>>();
        private static readonly Dictionary<int, List<ITargetable>> UnitsByLane = new Dictionary<int, List<ITargetable>>();

        public static void RegisterEnemy(int lane, ITargetable enemy) => Register(EnemiesByLane, lane, enemy);
        public static void UnregisterEnemy(int lane, ITargetable enemy) => Unregister(EnemiesByLane, lane, enemy);
        public static void RegisterUnit(int lane, ITargetable unit) => Register(UnitsByLane, lane, unit);
        public static void UnregisterUnit(int lane, ITargetable unit) => Unregister(UnitsByLane, lane, unit);

        public static IReadOnlyList<ITargetable> GetEnemiesInLane(int lane) => Get(EnemiesByLane, lane);
        public static IReadOnlyList<ITargetable> GetUnitsInLane(int lane) => Get(UnitsByLane, lane);

        /// <summary>
        /// Returns the closest living enemy in the lane located at or to the right of
        /// <paramref name="fromX"/>. Used by defending units, which only face right.
        /// </summary>
        public static ITargetable GetClosestEnemyToRight(int lane, float fromX)
        {
            ITargetable best = null;
            float bestX = float.MaxValue;

            foreach (ITargetable enemy in Get(EnemiesByLane, lane))
            {
                if (enemy == null || !enemy.IsAlive)
                {
                    continue;
                }

                float x = enemy.Position.x;
                if (x >= fromX && x < bestX)
                {
                    bestX = x;
                    best = enemy;
                }
            }

            return best;
        }

        /// <summary>
        /// Returns the closest living unit in the lane located at or to the left of
        /// <paramref name="fromX"/>. Used by enemies, which advance leftward.
        /// </summary>
        public static ITargetable GetClosestUnitToLeft(int lane, float fromX)
        {
            ITargetable best = null;
            float bestX = float.MinValue;

            foreach (ITargetable unit in Get(UnitsByLane, lane))
            {
                if (unit == null || !unit.IsAlive)
                {
                    continue;
                }

                float x = unit.Position.x;
                if (x <= fromX && x > bestX)
                {
                    bestX = x;
                    best = unit;
                }
            }

            return best;
        }

        /// <summary>Clears all lane registrations. Call when unloading a level.</summary>
        public static void Clear()
        {
            EnemiesByLane.Clear();
            UnitsByLane.Clear();
        }

        private static void Register(Dictionary<int, List<ITargetable>> map, int lane, ITargetable actor)
        {
            if (actor == null)
            {
                return;
            }

            if (!map.TryGetValue(lane, out List<ITargetable> list))
            {
                list = new List<ITargetable>();
                map[lane] = list;
            }

            if (!list.Contains(actor))
            {
                list.Add(actor);
            }
        }

        private static void Unregister(Dictionary<int, List<ITargetable>> map, int lane, ITargetable actor)
        {
            if (map.TryGetValue(lane, out List<ITargetable> list))
            {
                list.Remove(actor);
            }
        }

        private static IReadOnlyList<ITargetable> Get(Dictionary<int, List<ITargetable>> map, int lane)
        {
            return map.TryGetValue(lane, out List<ITargetable> list) ? list : System.Array.Empty<ITargetable>();
        }
    }
}
