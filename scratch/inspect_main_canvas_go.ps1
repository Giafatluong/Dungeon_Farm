$lines = Get-Content "Assets/_Scenes/Dungeon.unity"
for ($i = 0; $i -lt $lines.Length; $i++) {
    if ($lines[$i] -match "--- !u!1 &1873114110\b") {
        for ($k = $i; $k -lt [Math]::Min($lines.Length, $i + 30); $k++) {
            Write-Host "$($k+1): $($lines[$k])"
        }
        break
    }
}
