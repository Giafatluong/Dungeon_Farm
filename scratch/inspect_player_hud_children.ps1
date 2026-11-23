$lines = Get-Content "Assets/_Scenes/Dungeon.unity"
$childIds = @(2060480761, 32952751, 834231445, 1403744292, 634276117, 1980848293, 940000002)

foreach ($cid in $childIds) {
    for ($i = 0; $i -lt $lines.Length; $i++) {
        if ($lines[$i] -match "--- !u!1 &(\d+)") {
            $goId = $matches[1]
            $nextLines = $lines[$i..([Math]::Min($lines.Length - 1, $i + 25))]
            $isMatch = $false
            foreach ($nl in $nextLines) {
                if ($nl -match "component:\s*\{fileID:\s*$cid\}") {
                    $isMatch = $true
                    break
                }
            }
            if ($isMatch) {
                $name = ""
                foreach ($nl in $nextLines) {
                    if ($nl -match "m_Name:\s*(.*)") { $name = $matches[1] }
                }
                for ($r = 0; $r -lt $lines.Length; $r++) {
                    if ($lines[$r] -match "--- !u!224 &$cid\b") {
                        $rtLines = $lines[$r..([Math]::Min($lines.Length - 1, $r + 25))]
                        $pos = ""
                        $size = ""
                        $ancMin = ""
                        $ancMax = ""
                        $piv = ""
                        foreach ($rtl in $rtLines) {
                            if ($rtl -match "m_AnchoredPosition:\s*(.*)") { $pos = $matches[1] }
                            if ($rtl -match "m_SizeDelta:\s*(.*)") { $size = $matches[1] }
                            if ($rtl -match "m_AnchorMin:\s*(.*)") { $ancMin = $matches[1] }
                            if ($rtl -match "m_AnchorMax:\s*(.*)") { $ancMax = $matches[1] }
                            if ($rtl -match "m_Pivot:\s*(.*)") { $piv = $matches[1] }
                        }
                        Write-Host "$name ($cid) Pos=$pos Size=$size AncMin=$ancMin AncMax=$ancMax Piv=$piv"
                        break
                    }
                }
                break
            }
        }
    }
}
