$lines = Get-Content "Assets/_Scenes/Dungeon.unity"
for ($i = 0; $i -lt $lines.Length; $i++) {
    if ($lines[$i] -match "m_AnchorMin:\s*\{x:\s*([0-9\.]+),\s*y:\s*1\}") {
        $ancX = $matches[1]
        for ($k = [Math]::Max(0, $i - 20); $k -lt [Math]::Min($lines.Length, $i + 25); $k++) {
            if ($lines[$k] -match "m_Name:\s*(.*)") {
                Write-Host "Top-anchored: $($matches[1]) (X=$ancX) at line $k"
                break
            }
        }
    }
}
