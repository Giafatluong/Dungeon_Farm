$lines = Get-Content "Assets/_Scenes/Dungeon.unity"
for ($i = 0; $i -lt $lines.Length; $i++) {
    if ($lines[$i] -match "--- !u!223 &") { # 223 is Canvas class
        Write-Host "Found Canvas at line $i"
        for ($k = $i; $k -lt [Math]::Min($lines.Length, $i + 35); $k++) {
            Write-Host "$($k+1): $($lines[$k])"
        }
    }
}
