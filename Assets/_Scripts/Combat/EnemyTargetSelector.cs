using UnityEngine;

public class EnemyTargetSelector : MonoBehaviour
{
    public EnemyStats selectedEnemy;
    public event System.Action<EnemyStats> OnTargetChanged;

    public void SelectEnemy(EnemyStats enemy)
    {
        if (enemy == null) return;
        if (enemy.currentHealth <= 0) return;

        selectedEnemy = enemy;
        OnTargetChanged?.Invoke(selectedEnemy);

        Debug.Log("Selected Enemy: " + (enemy.enemyData != null ? enemy.enemyData.enemyName : enemy.name));
    }

    public void ClearTarget()
    {
        selectedEnemy = null;
        OnTargetChanged?.Invoke(null);
    }

    public void SelectNextLivingEnemy(EnemyStats excludeEnemy = null)
    {
        CombatManager cm = CombatManager.Instance != null ? CombatManager.Instance : Object.FindFirstObjectByType<CombatManager>();
        EnemyStats[] list = cm != null ? cm.enemies : null;
        if (list == null || list.Length == 0)
        {
            ClearTarget();
            return;
        }

        for (int i = 0; i < list.Length; i++)
        {
            EnemyStats e = list[i];
            if (e != null && e != excludeEnemy && e.currentHealth > 0)
            {
                SelectEnemy(e);
                return;
            }
        }

        ClearTarget();
    }

    public void CheckTarget(EnemyStats[] fallbackEnemies = null)
    {
        if (selectedEnemy == null || selectedEnemy.currentHealth <= 0)
        {
            if (fallbackEnemies != null)
            {
                AutoSelectTarget(fallbackEnemies);
            }
            else
            {
                SelectNextLivingEnemy();
            }
        }
    }

    public void AutoSelectTarget(EnemyStats[] enemies)
    {
        if (selectedEnemy != null && selectedEnemy.currentHealth > 0) return;

        if (enemies == null) return;

        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null && enemies[i].currentHealth > 0)
            {
                SelectEnemy(enemies[i]);
                return;
            }
        }

        ClearTarget();
    }

    private readonly System.Collections.Generic.List<EnemyStats> _cachedAliveEnemies = new(8);

    public void CycleTarget(EnemyStats[] enemies, bool forward = true)
    {
        if (enemies == null || enemies.Length == 0) return;

        _cachedAliveEnemies.Clear();
        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] != null && enemies[i].currentHealth > 0)
            {
                _cachedAliveEnemies.Add(enemies[i]);
            }
        }

        if (_cachedAliveEnemies.Count == 0)
        {
            ClearTarget();
            return;
        }

        int curIdx = _cachedAliveEnemies.IndexOf(selectedEnemy);
        if (curIdx < 0)
        {
            SelectEnemy(_cachedAliveEnemies[0]);
            return;
        }

        int nextIdx = forward
            ? (curIdx + 1) % _cachedAliveEnemies.Count
            : (curIdx - 1 + _cachedAliveEnemies.Count) % _cachedAliveEnemies.Count;

        SelectEnemy(_cachedAliveEnemies[nextIdx]);
    }
}