<#
    Eventi compilationis
    Incrementes numeribus versionis collectio applicationis regimenque fonti

    Post-build events
    Version number increment and archival of application sources

    Creatus in MMXXI per Mattheus Sugui
    Recreatio scriptis disvloppamenti linguis programmationis Liliana nova

    Created in 2021 by Matt Sugui
    Recreation of a dev script for the new Lilian Programming Langauge

    14 IX MMXXIII - nunc cum controllus filorum fonti!
    14 Sept 2023 - now with source control!
#>

param
(
    [Parameter(Mandatory = $false)]
    [switch] $Major,
    [Parameter(Mandatory = $false)]
    [switch] $Minor,
    [Parameter(Mandatory = $false)]
    [switch] $Revision,
    [Parameter(Mandatory = $false)]
    [string] $NewVerName,
    [Parameter(Mandatory = $false)]
    [switch] $Copy,
    <#[Parameter(Mandatory = $true)]
    [int] $IncrementMode,#>
    [Parameter(Mandatory = $true)]
    [string] $ProjectName,
    [Parameter(Mandatory = $true)]
    [int] $ProjectType,
    [Parameter(Mandatory = $false)]
    [switch] $Release,
    [Parameter(Mandatory = $true)]
    [int] $Platform,
    [Parameter(Mandatory = $false)]
    [string] $CopyExecToThisProject,
    [Parameter(Mandatory = $true)]
    [int] $ProjectVer,
    [Parameter(Mandatory = $false)]
    [switch] $PlatformSpecific
)

add-type -AssemblyName System.Runtime
add-type -AssemblyName System.Windows.Forms

write-host "Eventi compilationis" 
write-host "Cr i. MMXXI p. M. S. CC-BY-SA-NC"

try
{   
    #write-output $IncrementMode

    $filecont = ""
    $pathpart = get-location -Verbose
    $miscpath = ""
    #[System.Windows.Forms.MessageBox]::Show($fpath, $(d))
    if ([string]::IsNullOrWhiteSpace($ProjectName) -ne $true) { $miscpath = "\" + $ProjectName } else { throw [System.IO.FileNotFoundException]::new("")}

    $pathpart2 = (split-path -Path $pathpart) + $miscpath
    
    $projtype = -1
    if ([int]::TryParse($ProjectType, [ref] $projtype) -ne $true) { throw [System.InvalidCastException]::new("Invalid character.") }
    $projext = ""; $fileext = ""
    switch ($projtype)
    {
        0 {$projext = ".csproj"; $fileext = ".cs"; break}
        1 {$projext = ".vbproj"; $fileext = ".vb"; break}
        2 {$projext = ".vcxproj"; $fileext = ".cpp"; break}
        3 {$projext = ".fsproj"; $fileext = ".fs"; break}
        default {throw [System.InvalidCastException]::new("Invalid project type.")}
    }

    $fpath = $pathpart2 + "\" + $ProjectName + $projext


    $filematches = $null
    if ([System.IO.File]::Exists($fpath) -ne $true) { throw [System.IO.FileNotFoundException]::new("The project file doesn't exist.") }
    
    $filecont = [System.IO.File]::ReadAllText($fpath)

    $filematches = [System.Text.RegularExpressions.Regex]::Matches($filecont, "[0-9]+\.[0-9]+\.([0-9]+\.[0-9]+|\*)")
    $futureinfo = [System.Text.RegularExpressions.Regex]::Match($filecont, "\<InformationalVersion\>(?<stage>[^\/\?\<\>\\\:\*\|`"]+)\<\/InformationalVersion\>")

    $asmver = [System.Collections.Generic.List[string]]::new($filematches[0].Value.Split('.'))
    $filever = $filematches[1].Value.Split('.')

    if ($asmver[2] -eq "*")
    {
        $filecont = [System.Text.RegularExpressions.Regex]::Replace($filecont, "[0-9]+\.[0-9]+\.\*", [string]::Format("{0}.{1}.{2}.{3}", $filever[0], $filever[1], $filever[2],$filever[3]))
        $filematches = [System.Text.RegularExpressions.Regex]::Matches($filecont, "[0-9]+\.[0-9]+\.([0-9]+\.[0-9]+|\*)")

        $asmver = $filematches[0].Value.Split('.')
    }

    $vernums = @(0,0,0,0)

    for ($i = 0; $i -lt $filever.Count; $i++) { $vernums[$i] = [int]::Parse($asmver[$i]) }
        
    <# UPDATE: now using conditional postbuild events
    # if present, clear any evidence of a name update for future builds for ease of use so i dont have to fucking do it myself
    $filecont = [System.Text.RegularExpressions.Regex]::Replace($filecont, "\s*-NewVerName\s*'.*'\s*", [string]::Empty)
    $filecont = [System.Text.RegularExpressions.Regex]::Replace($filecont, "\s*-Minor\s*", [string]::Empty)
    $filecont = [System.Text.RegularExpressions.Regex]::Replace($filecont, "\s*-Major\s*", [string]::Empty)
    $filecont = [System.Text.RegularExpressions.Regex]::Replace($filecont, "\s*-Revision\s*", [string]::Empty)
    #>


    # copying files to place in archive

    $archivepath = $pathpart2 + "\archive\"
    if ([System.IO.File]::Exists($archivepath) -ne $true) { [System.IO.Directory]::CreateDirectory($archivepath) }

    $plat = ""

    if ($ProjectVer -ne -1)
    {
        if ($ProjectVer -le 5) { throw [System.ArgumentOutOfRangeException]::new("Invalid .NET version. Older ersions of Core (such as 1.0, 2.1 and 3.2) are not supported, and projects built with Framework store their output differently.")}

        switch ($Platform)
        {
            0 { $plat = "\net$ProjectVer.0\"; break}
            1 { $plat = "\net$ProjectVer.0-windows7.0\"; break }
            2 { $plat = "\net$ProjectVer.0-macos\"; break }
            3 { $plat = "\net$ProjectVer.0-android\"; break }
            4 { $plat = "\net$ProjectVer.0-ios\"; break }
            5 { $plat = "\net$ProjectVer.0-maccatalyst\"; break }
            6 { $plat = "\net$ProjectVer.0-tvos\"; break }
            default { $plat = "\net$ProjectVer.0\" } 
        }
    }
    else
    {
        if ($ProjectType -ne 2) { throw [System.ArgumentException]::new("Only Visual C++ projects compile without a target .NET version.") }
    }

    $opath1 = $pathpart2

    $outpath = $pathpart2 + $(if ($ProjectType -ne 2) {"\bin\"} else {""}) + $(if ($Release.IsPresent -eq $true) {"Release"} else {"Debug"}) + $plat + $(if ($PlatformSpecific.IsPresent -eq $true) {"win-x64\"} else {""})
    #cd $archivepath; dir $archivepath
        
    $dossier = $archivepath + [string]::Format("{0}.{1}", $vernums[0], $vernums[1])
    #if ([System.IO.File]::Exists($dossier) -ne $true) { [System.IO.Directory]::CreateDirectory($dossier) }

    $mode = ""
    if ($Release.IsPresent -eq $true) { $mode = "Release" } else { $mode = "Debug" }

    # lilylang\archive\0.1\0.1.2.3, 4, 5(.zip)
    $newdest = $dossier + "\" + [string]::Format("{0}.{1}.{2}.{3}, {4} ({5})", $vernums[0], $vernums[1], $vernums[2], $vernums[3], $futureinfo.Groups["stage"], $mode)
    $yo = $newdest + ".zip"

    
    [System.IO.Directory]::CreateDirectory($newdest)
    copy-item -path ($outpath + "*") -recurse -destination $newdest # copy bin
    [System.IO.Directory]::CreateDirectory($newdest + "\src")
    copy-item -path ($opath1 + "\*") -include "*.*" -destination ($newdest + "\src") # copy src

    while ([System.IO.File]::Exists($yo)) { $yo = "_" + $yo }

    compress-archive -path ($newdest + "\*") -destinationpath $yo

    #[System.Windows.Forms.MessageBox]::Show($newdest)
    remove-item $newdest -recurse -force
    
    #write-output "$($Revision.IsPresent): $($vernums[3])"

    if ($Revision.IsPresent<#-or $IncrementMode -eq 0#>) { $vernums[3]++ } else {$vernums[2]++}
    if ($Major.IsPresent) { $vernums[0]++; $vernums[1] = 0 } elseif ($Minor.IsPresent) { $vernums[1]++ }

    $filecont = [System.Text.RegularExpressions.Regex]::Replace($filecont, "[0-9]+\.[0-9]+\.([0-9]+\.[0-9]+|\*)", [string]::Format("{0}.{1}.{2}.{3}", $vernums[0], $vernums[1], $vernums[2], $vernums[3]))
    
    # save
    [System.IO.File]::WriteAllText($fpath, $filecont)
}
catch
{
    write-host $PSItem.Exception.ToString()
}