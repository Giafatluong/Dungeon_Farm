$lines = Get-Content "Assets/_Scenes/Base.unity"
for ($i = 0; $i -lt $lines.Length; $i++) {
    if ($lines[$i] -match "--- !u!223 &") {
        Write-Host "Canvas found at line $i"
        for ($k = $i; $k -lt [Math]::Min($lines.Length, $i + 25); $k++) {
            Write-Host "$($k+1): $($lines[$k])"
        }
    }
}
