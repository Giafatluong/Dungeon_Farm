$content = [System.IO.File]::ReadAllText('Assets/_Scenes/Dungeon.unity')

$idx = $content.IndexOf('RewardUI')
while ($idx -ge 0) {
    Write-Host "Found RewardUI at index $idx"
    $start = [Math]::Max(0, $idx - 100)
    $len = [Math]::Min(2500, $content.Length - $start)
    Write-Host $content.Substring($start, $len)
    Write-Host "-----------------------------------------"
    $idx = $content.IndexOf('RewardUI', $idx + 1)
}
