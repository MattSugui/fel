<#
    Fonder Coco
    Absolutely, incredibly and unnecessarily saccharine syntax sugar for C#,
        itself already the hallmark of sugary C
    Created by Matt Sugui, 2026
#>

param([string] $path, [string] $code);

function convert-cocotocs
{
    param([string]$path);
    $rules = @(
        <#
            warning! order matters:
            1. full statements (e.g., print x;)
            2. expressions (e.g., a match b)
            3. antidemorganlike expressions (e.g., !(a==b) as opposed to a!=b)
        #>
       #@{p='/#\s*(.+)'                                 ; r="/// <summary>`n/// `$1`n/// </summary>"},
        @{p='print\s+(.+);'                             ; r='Console.WriteLine($1);'},
        @{p='\s*wait;\s*'                               ; r="#if DEBUG`n; // breakpoint`n#endif"},
        @{p='unless\s+\((.+?)\)'                        ; r='if (!($1))'},
        @{p='until\s+\((.+?)\)'                         ; r='while (!($1))'},
        @{p='partial\s+module'                          ; r='static partial class'},
        @{p='module'                                    ; r='static class'},
        @{p='reference'                                 ; r='static readonly'},
        @{p='\s+array'                                  ; r='[]'},
        @{p='\s+property'                               ; r=''},
        @{p='\s+of\s+(\(.+\)|[^\s]+)'                   ; r= '<$1>' },
        @{p='\s+nullable\s+(\(.+\)|[^\s]+)'             ; r= ' $1?' },
        @{p='!\(([^\s]+|".*")\s*==\s*([^\s]+|".*")\)'   ; r= '($1!=$2)'}
    );
    $docrules = @(
       #@{p='/#\s*(.+)'             ; r="/// <summary>`n/// `$1`n/// </summary>"},
        @{p=':@([^\s@]*):'          ; r='<see langword="$1"/>'},
        @{p=':(\S*):'               ; r='<see cref="$1"/>'}
    );
    $multilinedoc = $false;
    $output = get-content $path | foreach-object `
    {
        $line = $_; 
        if ($line.Trim().StartsWith("//")) { $line; }
        elseif ($multilinedoc -eq $true)
        {
            foreach ($rule in $docrules) { $line = $line -replace $rule.p, $rule.r; }
            if ($line.Trim().EndsWith("#/"))
            {
                $line = $line -replace '(\s*)(.+)\s*#/', "`$1/// `$2`n`$1/// </summary>`n";
                $multilinedoc = $false;
            }
            else { $line = $line -replace '(\s*)(.+)', "`$1/// `$2"; }
            $line;
        }
        elseif ($line.Trim().StartsWith("/#"))
        {
            foreach ($rule in $docrules) { $line = $line -replace $rule.p, $rule.r; }
            if ($line.Trim().StartsWith("/##"))
            {
                $multilinedoc = $true;
                $line = $line -replace '(\s*)/##\s*(.+)', "`$1/// <summary>`n`$1/// `$2";
            }
            else { $line = $line -replace '(\s*)/#\s*(.+)', "`$1/// <summary>`n`$1/// `$2`n`$1/// </summary>"; }
            $line;
        }
        else
        {
            $proptype = switch -regex ($line)
            {
                "readonly\s+property" { 1 } # { get; }
                "writeonly\s+property" { 2 } # { set; }
                "writeonce\s+property" { 3 } # { get; init; }
                "clandestine\s+property" { 4 } # { get; private set; }
                "property" { 0 } # { get; set; }
                default { $null }
            };
            if ($line -notcontains ";") { $proptype = $null; } # multiblock property; ignore

            foreach ($rule in $rules) { $line = $line -replace $rule.p, $rule.r; }

            switch ($proptype)
            {
                0 { $line = $line -replace ";", " { get; set; }"; }
                1 { $line = $line -replace ";", " { get; }"; }
                2 { $line = $line -replace ";", " { set; }"; }
                3 { $line = $line -replace ";", " { get; init; }"; }
                4 { $line = $line -replace ";", " { get; private set; }"; }    
            };

            $line;
        }

    } | out-string;

    return $output;
}

if ($path)
{
    if ($(test-path $path) -eq $false) { write-output "File does not exist!"; return; }
    write-output $(convert-cocotocs $path);
}
elseif ($code) { write-output $(convert-cocotocs $code); }
else
{
    write-output @"
Usage:
    coco (-path <filepath> | -code <code>)

Example:
    coco -path `"code.c3`"
"@
}