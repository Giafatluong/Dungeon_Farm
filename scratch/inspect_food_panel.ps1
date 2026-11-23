$lines = Get-Content "Assets/_Scenes/Dungeon.unity"
for ($i = 0; $i -lt $lines.Length; $i++) {
    if ($lines[$i] -match "--- !u!224 &1122482472\b") {
        Write-Host "Found FoodSelectionPanel at line $i"
        for ($k = [Math]::Max(0, $i - 10); $k -lt [Math]::Min($lines.Length, $i + 40); $k++) {
            Write-Host "$($k+1): $($lines[$k])"
        }
        break
    }
}
