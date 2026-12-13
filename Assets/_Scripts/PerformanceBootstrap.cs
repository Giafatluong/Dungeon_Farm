using UnityEngine;

/// <summary>
/// Ensures consistent frame pacing and lightweight 2D physics solver iterations at startup
/// across all builds and quality tiers without uncapped GPU/CPU spinning.
/// </summary>
public static class PerformanceBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyStartupPerformanceSettings()
    {
        if (QualitySettings.vSyncCount < 1)
        {
            QualitySettings.vSyncCount = 1;
        }

        Application.targetFrameRate = 60;
        Physics2D.velocityIterations = 6;
        Physics2D.positionIterations = 2;
    }
}
