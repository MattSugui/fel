param(
    [string]$BaseFile,
    [string]$BranchA,
    [string]$BranchB,
    [string]$OutputFile = "merged.txt"
)

# Read file contents
$base   = Get-Content $BaseFile
$a      = Get-Content $BranchA
$b      = Get-Content $BranchB

# Use Compare-Object to find differences
$diffA = Compare-Object -ReferenceObject $base -DifferenceObject $a -IncludeEqual -PassThru
$diffB = Compare-Object -ReferenceObject $base -DifferenceObject $b -IncludeEqual -PassThru

# Merge logic (naive example)
$merged = @()
for ($i = 0; $i -lt [Math]::Max($diffA.Count, $diffB.Count); $i++) {
    $lineA = if ($i -lt $diffA.Count) { $diffA[$i] } else { $null }
    $lineB = if ($i -lt $diffB.Count) { $diffB[$i] } else { $null }

    if ($lineA -eq $lineB) {
        $merged += $lineA
    }
    elseif ($lineA -ne $null -and $lineB -ne $null) {
        # Conflict
        $merged += "<<<<<<< BranchA"
        $merged += $lineA
        $merged += "======="
        $merged += $lineB
        $merged += ">>>>>>> BranchB"
    }
    elseif ($lineA -ne $null) {
        $merged += $lineA
    }
    elseif ($lineB -ne $null) {
        $merged += $lineB
    }
}

# Write merged output
$merged | Set-Content $OutputFile
Write-Host "Merge complete. Output written to $OutputFile"