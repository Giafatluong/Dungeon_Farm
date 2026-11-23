# Audit CanvasScalers
$scenes = @("Assets/_Scenes/Dungeon.unity", "Assets/_Scenes/Base.unity")
foreach ($sc in $scenes) {
    Write-Host "=== CanvasScaler in $sc ==="
    $lines = Get-Content $sc
    for ($i = 0; $i -lt $lines.Length; $i++) {
        if ($lines[$i] -match "m_Script:.*CanvasScaler") {
            for ($k = [Math]::Max(0, $i - 5); $k -lt [Math]::Min($lines.Length, $i + 20); $k++) {
                Write-Host "$($k+1): $($lines[$k])"
            }
        }
    }
}
