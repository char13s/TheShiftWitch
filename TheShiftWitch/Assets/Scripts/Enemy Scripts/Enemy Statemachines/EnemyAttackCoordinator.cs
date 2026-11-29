using System.Collections.Generic;
using UnityEngine;

public static class EnemyAttackCoordinator
{
    public const int MaxSimultaneousAttackers = 2;
    private static readonly HashSet<int> activeAttackers = new HashSet<int>();

    public static bool CanAttack(int enemyId) {
        return activeAttackers.Contains(enemyId) || activeAttackers.Count < MaxSimultaneousAttackers;
    }

    public static bool TryClaimSlot(int enemyId) {
        if (activeAttackers.Contains(enemyId))
            return true;

        if (activeAttackers.Count >= MaxSimultaneousAttackers)
            return false;

        activeAttackers.Add(enemyId);
        return true;
    }

    public static void ReleaseSlot(int enemyId) {
        activeAttackers.Remove(enemyId);
    }

    // Call on scene reload / retry so stale IDs never linger
    public static void ResetAll() {
        activeAttackers.Clear();
    }
}