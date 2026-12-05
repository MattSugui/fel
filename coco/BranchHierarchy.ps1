<#
.SYNOPSIS
    Generates BranchHierarchy.vb from BranchHierarchy.s.txt (replaces BranchHierarchy.tt).

.DESCRIPTION
    One declaration per line; '#' at the start of a line is a comment.

      grp <level> make <group_name>
      op  <symbol> give <unary|postfix|member|range|binary|ternary> <group> <branch_name> [righty] [@a[Type,...]] [@b[...]] [@c[...]]
      alias <symbol> for <branch_name>
      word <open>`<close> for <ternary_branch_name>
      brk <name> make <open>`<close> [try] [at:<group>]
      use <bracket> give <postfix|primary> <branch_name> <shape> [value] [transparent] [@a[Type,...]]

    Operators
    - Level 0 holds the prefix (unary), postfix and member operators; every other level 1..N needs a group
      and operators.
    - 'member' is a postfix operator followed by a name (a.b).
    - 'range' takes two symbols (infix and open-ended):  op ..`onwards give range slicing range
      It parses  a..b, a.., ..b  and  a onwards.  A range must be alone on its level.
    - An alias is normally replaced by the operator's symbol in the lexer. An alias of a prefix operator,
      or one that is also a ternary word, is instead matched only where that operator can appear.
    - A ternary's two symbols are separated by a backtick:  op ?`: give ternary ternary conditional
    - Operands are named in source order: a, b, c. For a ternary, a is the condition.
    - 'righty' makes the level right-associative (all operators in a level must agree).
      - '@a[IdentifierLeaf,IValueLeaf]' requires operand a to be one of the listed node types.

    Brackets
      - 'brk' declares a bracket pair once; 'use' adds the forms it can take.
      - postfix = follows an operand (invocation, indexer).  primary = where an operand is expected
        (grouping, tuple, collection). Within one position the item count picks the form.
      - shapes: none (0 items), one (1), two (2), list (0+), list1 (1+), list2 (2+). Forms of one bracket and
        position may not accept the same count.
      - 'transparent' (primary + one) returns the inner node and generates no class.
      - 'try' backtracks when the closer is missing; 'at:<group>' parses items at that group's level.
        An opener that is also an operator (e.g. '<') needs both.

    Errors are printed in MSBuild canonical format so they show up in the VS Error List.
#>
<#
    Librum fabricatoris / Factory script
    BranchHierarchy.vb

    Creatus in MMXXVI per artificialis intelligentia pro Mattheus Sugui
    Volumen disvloppamenti linguis programmationis Liliana nova

    Created in 2026 by artificial intelligence for Matt Sugui
    Dev script for the new Lilian Programming Langauge
#>


[CmdletBinding(SupportsShouldProcess)]
param(
    [string]$InputFile  = (Join-Path $PSScriptRoot 'BranchHierarchy.s.txt'),
    [string]$OutputFile = (Join-Path $PSScriptRoot 'BranchHierarchy.vb')
)

write-host "Librum fabricatoris - BranchHierarchy.vb" 
write-host "Cr i. MMXXVI p. A. I. pr. M. S. CC-BY-SA-NC"

#Set-StrictMode -Version Latest
#$ErrorActionPreference = 'Stop'

# ------------------------------------------------------------------ helpers

# VB.NET reserved keywords; none of these can be used as a bare enum member name.
# Comparison with -contains is case-insensitive, like VB itself. Extend as needed.
$vbReserved = @(
    'AddHandler','AddressOf','Alias','And','AndAlso','As','Boolean','ByRef','Byte','ByVal'
    'Call','Case','Catch','CBool','CByte','CChar','CDate','CDbl','CDec','Char'
    'CInt','Class','CLng','CObj','Const','Continue','CSByte','CShort','CSng','CStr'
    'CType','CUInt','CULng','CUShort','Date','Decimal','Declare','Default','Delegate','Dim'
    'DirectCast','Do','Double','Each','Else','ElseIf','End','EndIf','Enum','Erase'
    'Error','Event','Exit','False','Finally','For','Friend','Function','Get','GetType'
    'GetXMLNamespace','Global','GoSub','GoTo','Handles','If','Implements','Imports','In','Inherits'
    'Integer','Interface','Is','IsNot','Let','Lib','Like','Long','Loop','Me'
    'Mod','Module','MustInherit','MustOverride','MyBase','MyClass','NameOf','Namespace','Narrowing','New'
    'Next','Not','Nothing','NotInheritable','NotOverridable','Object','Of','On','Operator','Option'
    'Optional','Or','OrElse','Out','Overloads','Overridable','Overrides','ParamArray','Partial','Private'
    'Property','Protected','Public','RaiseEvent','ReadOnly','ReDim','REM','RemoveHandler','Resume','Return'
    'SByte','Select','Set','Shadows','Shared','Short','Single','Static','Step','Stop'
    'String','Structure','Sub','SyncLock','Then','Throw','To','True','Try','TryCast'
    'TypeOf','UInteger','ULong','UShort','Using','Variant','Wend','When','Widening','With'
    'WithEvents','WriteOnly','Xor'
)

function Fail([string]$Message, [int]$Line = 0) {
    $loc = if ($Line -gt 0) { "$InputFile($Line)" } else { "$InputFile" }
    Write-Host "$loc : error BH0001: $Message"
    exit 1
}

function ConvertTo-Pascal([string]$s) {
    -join ($s -split '_' | Where-Object { $_ } | ForEach-Object { $_.Substring(0, 1).ToUpper() + $_.Substring(1) })
}

function Esc([string]$s) { $s.Replace('&', '&amp;').Replace('<', '&lt;').Replace('>', '&gt;') }

function Article([string]$name) { if ('AEIOU'.Contains($name.Substring(0, 1))) { 'An' } else { 'A' } }

function Get-Formal([string]$name) { ([regex]::Replace($name, '([a-z])([A-Z])', '$1 $2')).ToLower() }

# bracket symbols that already have a dedicated token type (never go in the Operators dictionary)
$coreTok = @{ '(' = 'LeftParen'; ')' = 'RightParen'; '[' = 'LeftBracket'; ']' = 'RightBracket'; '{' = 'LeftBrace'; '}' = 'RightBrace' }

# item-count range accepted by each shape
$range = @{
    none  = @(0, 0)
    one   = @(1, 1)
    two   = @(2, 2)
    list  = @(0, [int]::MaxValue)
    list1 = @(1, [int]::MaxValue)
    list2 = @(2, [int]::MaxValue)
}

# VB condition that tests for a bracket symbol at the current token
function Test-Sym([string]$sym) {
    if ($coreTok.ContainsKey($sym)) { "curr.Type = TokenType.$($coreTok[$sym])" } else { "IsOperator(""$sym"")" }
}

# ------------------------------------------------------------------ parse

if (-not (Test-Path -LiteralPath $InputFile)) { Fail "Input file not found." }

$groupName  = @{}   # level (int)  -> snake_case group name
$groupLevel = @{}   # group name   -> level (int)
$ops        = New-Object System.Collections.Generic.List[object]
$aliases    = New-Object System.Collections.Generic.List[object]
$brackets   = [ordered]@{}                                    # bracket name -> declaration
$uses       = New-Object System.Collections.Generic.List[object]
$words      = New-Object System.Collections.Generic.List[object]
$arityOf    = @{ unary = 1; postfix = 1; member = 2; range = 2; binary = 2; ternary = 3 }
$sidesOf    = @{ 1 = @('a'); 2 = @('a', 'b'); 3 = @('a', 'b', 'c') }

$n = 0
foreach ($raw in [System.IO.File]::ReadAllLines($InputFile)) {
    $n++
    $line = $raw.Trim()
    if ($line -eq '' -or $line.StartsWith('#')) { continue }
    $t = @($line -split '\s+')

    if ($t[0] -eq 'grp') {
        if ($t.Count -ne 4 -or $t[2] -ne 'make' -or $t[1] -notmatch '^\d+$') {
            Fail 'Expected: grp <level> make <group_name>' $n
        }
        $lvl = [int]$t[1]
        if ($groupName.ContainsKey($lvl))     { Fail "Level $lvl is declared twice." $n }
        if ($groupLevel.ContainsKey($t[3]))   { Fail "Group '$($t[3])' is declared twice." $n }
        $groupName[$lvl]     = $t[3]
        $groupLevel[$t[3]]   = $lvl
    }
    elseif ($t[0] -eq 'brk') {
        if ($t.Count -lt 4 -or $t[2] -ne 'make') { Fail 'Expected: brk <name> make <open>`<close> [try] [at:<group>]' $n }
        $syms = @($t[3].Split([char]96))
        if ($syms.Count -ne 2 -or ($syms | Where-Object { $_ -eq '' })) {
            Fail 'A bracket needs two symbols separated by a backtick.' $n
        }
        if ($brackets.Contains($t[1])) { Fail "Bracket '$($t[1])' is declared twice." $n }
        $spec = $false; $at = $null
        if ($t.Count -gt 4) {
            foreach ($f in $t[4..($t.Count - 1)]) {
                if ($f -eq 'try') { $spec = $true }
                elseif ($f -match '^at:(\w+)$') { $at = $Matches[1] }
                else { Fail "Unrecognised flag '$f'." $n }
            }
        }
        $brackets[$t[1]] = [pscustomobject]@{
            Key = $t[1]; Fn = ConvertTo-Pascal $t[1]; Symbols = $syms; Speculative = $spec; At = $at; Line = $n
        }
    }
    elseif ($t[0] -eq 'use') {
        if ($t.Count -lt 6 -or $t[2] -ne 'give') {
            Fail 'Expected: use <bracket> give <postfix|primary> <branch_name> <shape> [value] [transparent] [@a[Type,...]]' $n
        }
        if ($t[3] -notin 'postfix', 'primary') { Fail "Unknown position '$($t[3])'." $n }
        if (-not $range.ContainsKey($t[5]))    { Fail "Unknown shape '$($t[5])'." $n }
        $lvalue = $false; $transparent = $false; $cons = @{}
        if ($t.Count -gt 6) {
            foreach ($f in $t[6..($t.Count - 1)]) {
                if     ($f -eq 'value')      { $lvalue = $true }
                elseif ($f -eq 'transparent') { $transparent = $true }
                elseif ($f -match '^@a\[(.+)\]$') { $cons['a'] = @($Matches[1].Split(',') | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
                else { Fail "Unrecognised flag '$f'." $n }
            }
        }
        $uses.Add([pscustomobject]@{
            Bracket = $t[1]; Position = $t[3]; Name = ConvertTo-Pascal $t[4]; Shape = $t[5]
            Lvalue = $lvalue; Transparent = $transparent; Cons = $cons; Line = $n
        })
    }
    elseif ($t[0] -eq 'op') {
        if ($t.Count -lt 6 -or $t[2] -ne 'give') {
            Fail 'Expected: op <symbol> give <unary|binary|ternary> <group> <name> [righty] [is [Type]] [@a[Type,...]]' $n
        }
        $arity = $arityOf[$t[3]]
        if (-not $arity) { Fail "Unknown operator kind '$($t[3])'." $n }

        $syms = @($t[1].Split([char]96))      # backtick separates a ternary's two symbols
        $want = if ($arity -eq 3 -or $t[3] -eq 'range') { 2 } else { 1 }
        if ($syms.Count -ne $want -or ($syms | Where-Object { $_ -eq '' })) {
            Fail "A $($t[3]) operator needs $want symbol(s); got '$($t[1])'." $n
        }

        $righty = $false
        $cons   = @{}
        $rules  = @{}
        $impl   = @()
        if ($t.Count -gt 6) {
            $fi = 6
            while ($fi -lt $t.Count) {
                $f = $t[$fi]
                if ($f -eq 'righty') { $righty = $true }
                elseif ($f -eq 'as') {
                    $fi++
                    if ($fi -ge $t.Count) { Fail "'as' needs a type name." $n }
                    foreach ($ty in $t[$fi].Split(',')) {
                        if ($ty -notmatch '^[A-Za-z_]\w*$') { Fail "'$ty' is not a valid type name after 'as'." $n }
                        if ($impl -notcontains $ty) { $impl += $ty }
                    }
                }
                elseif ($f -match '^@([abc])\[(.+)\]$') {
                    $side = $Matches[1]
                    if ($sidesOf[$arity] -notcontains $side) { Fail "Operand '$side' does not exist on a $($t[3]) operator." $n }
                    $cons[$side] = @($Matches[2].Split(',') | ForEach-Object { $_.Trim() } | Where-Object { $_ })
                }
                elseif ($f -match '^@([abc])(?:\[([^\]]+)\])?(?:\{(\w+)(?::(warn))?\})?$' -and ($Matches[2] -or $Matches[3])) {
                    $side = $Matches[1]; $types = $Matches[2]; $rule = $Matches[3]; $soft = [bool]$Matches[4]
                    if ($sidesOf[$arity] -notcontains $side) { Fail "Operand '$side' does not exist on a $($t[3]) operator." $n }
                    if ($types) { $cons[$side] = @($types.Split(',') | ForEach-Object { $_.Trim() } | Where-Object { $_ }) }
                    if ($rule) {
                        if ($rule -notin 'nonzero') { Fail "Unknown operand rule '$rule'." $n }
                        $rules[$side] = [pscustomobject]@{ Name = $rule; Soft = $soft }
                    }
                }
                else { Fail "Unrecognised flag '$f'." $n }
                $fi++
            }
        }

        $ops.Add([pscustomobject]@{
            Name    = ConvertTo-Pascal $t[5]
            Symbols = $syms
            Arity   = $arity
            Kind    = $t[3]
            Also    = @()
            Words   = @()
            Group   = $t[4]
            Level   = -1
            Righty  = $righty
            Cons    = $cons
            Rules   = $rules
            Implements = $impl      # <-- new
            Line    = $n
        })
    }
    elseif ($t[0] -eq 'alias') {
        if ($t.Count -ne 4 -or $t[2] -ne 'for') { Fail 'Expected: alias <symbol> for <branch_name>' $n }
        $aliases.Add([pscustomobject]@{ Sym = $t[1]; Target = ConvertTo-Pascal $t[3]; Canon = $null; Line = $n })
    }
    elseif ($t[0] -eq 'word') {
        if ($t.Count -ne 4 -or $t[2] -ne 'for') { Fail 'Expected: word <open>`<close> for <branch_name>' $n }
        $syms = @($t[1].Split([char]96))
        if ($syms.Count -ne 2 -or ($syms | Where-Object { $_ -eq '' })) { Fail 'A word form needs two words separated by a backtick.' $n }
        $words.Add([pscustomobject]@{ Open = $syms[0]; Close = $syms[1]; Target = ConvertTo-Pascal $t[3]; Line = $n })
    }
    else { Fail "Unknown directive '$($t[0])'." $n }
}

# ------------------------------------------------------------------ validate

$seen = @{}
foreach ($o in $ops) {
    if (-not $groupLevel.ContainsKey($o.Group)) { Fail "Unknown group '$($o.Group)'." $o.Line }
    $o.Level = $groupLevel[$o.Group]
    if ($seen.ContainsKey($o.Name)) { Fail "Branch name '$($o.Name)' is used twice." $o.Line }
    $seen[$o.Name] = $true
    $tight = $o.Kind -in 'unary', 'postfix', 'member'
    if ($tight -and $o.Level -ne 0)      { Fail "Operator '$($o.Name)' must be in the level-0 group." $o.Line }
    if (-not $tight -and $o.Level -eq 0) { Fail "Level 0 is for prefix, postfix and member operators only ('$($o.Name)')." $o.Line }
}
if ($ops.Count -eq 0) { Fail 'No operators declared.' }

$highest = ($ops | Measure-Object -Property Level -Maximum).Maximum
foreach ($k in 0..$highest) {
    if (-not $groupName.ContainsKey($k)) { Fail "Level $k has no 'grp' declaration." }
    if (-not ($ops | Where-Object { $_.Level -eq $k })) { Fail "Level $k ('$($groupName[$k])') has no operators." }
}
foreach ($k in 1..$highest) {
    $atLevel = @($ops | Where-Object { $_.Level -eq $k })
    if (@($atLevel | Where-Object { $_.Righty }).Count -notin 0, $atLevel.Count) {
        Fail "Level $k mixes left- and right-associative operators."
    }
    if (@($atLevel | Where-Object { $_.Arity -eq 3 }).Count -notin 0, $atLevel.Count) {
        Fail "Level $k mixes ternary and binary operators."
    }
    if (@($atLevel | Where-Object { $_.Kind -eq 'range' }).Count -gt 0 -and $atLevel.Count -ne 1) {
        Fail "Level ${k}: a range operator must be alone on its level."
    }
}

# every symbol that already means an operator
$opSyms = @{}
foreach ($o in $ops) { foreach ($s in $o.Symbols) { $opSyms[$s] = $true } }

$aliasSeen = @{}
foreach ($a in $aliases) {
    $target = $ops | Where-Object { $_.Name -eq $a.Target } | Select-Object -First 1
    if (-not $target)                { Fail "Alias '$($a.Sym)' targets unknown operator '$($a.Target)'." $a.Line }
    if ($target.Arity -eq 3)         { Fail "Alias '$($a.Sym)': ternary operators can't be aliased." $a.Line }
    if ($opSyms.ContainsKey($a.Sym) -or $aliasSeen.ContainsKey($a.Sym)) {
        Fail "Symbol '$($a.Sym)' is already in use." $a.Line
    }
    $aliasSeen[$a.Sym] = $true
    $a.Canon = $target.Symbols[0]
    $isWord = @($words.ToArray() | Where-Object { $_.Open -eq $a.Sym -or $_.Close -eq $a.Sym }).Count -gt 0
    if ($target.Kind -eq 'unary' -or $isWord) {
        $target.Also = @($target.Also) + $a.Sym
        $a.Canon = $null          # not rewritten by the lexer
    }
}
foreach ($a in $aliases) { $opSyms[$a.Sym] = $true }

foreach ($w in $words) {
    $target = $ops | Where-Object { $_.Name -eq $w.Target } | Select-Object -First 1
    if (-not $target -or $target.Arity -ne 3) { Fail "Word form targets '$($w.Target)', which is not a ternary operator." $w.Line }
    $target.Words = @($target.Words) + $w
}

function Get-Uses($bk, [string]$pos) { @($uses | Where-Object { $_.Bracket -eq $bk.Key -and $_.Position -eq $pos }) }

foreach ($bk in $brackets.Values) {
    if (@($uses | Where-Object { $_.Bracket -eq $bk.Key }).Count -eq 0) { Fail "Bracket '$($bk.Key)' has no 'use' lines." $bk.Line }
    if ($bk.At -and -not $groupLevel.ContainsKey($bk.At)) { Fail "Unknown group '$($bk.At)'." $bk.Line }
    if ($bk.At -and $groupLevel[$bk.At] -lt 1) { Fail "Group '$($bk.At)' cannot be used for 'at:' (level 0 is the unary level)." $bk.Line }
    if (@(Get-Uses $bk 'postfix').Count -gt 0 -and $opSyms.ContainsKey($bk.Symbols[0]) -and -not ($bk.Speculative -and $bk.At)) {
        Fail "Opener '$($bk.Symbols[0])' of '$($bk.Key)' is also an operator; it needs both 'try' and 'at:<group>'." $bk.Line
    }
}

foreach ($u in $uses) {
    if (-not $brackets.Contains($u.Bracket)) { Fail "Unknown bracket '$($u.Bracket)'." $u.Line }
    if ($seen.ContainsKey($u.Name)) { Fail "Branch name '$($u.Name)' is used twice." $u.Line }
    $seen[$u.Name] = $true
    if ($u.Transparent -and ($u.Position -ne 'primary' -or $u.Shape -ne 'one')) { Fail "'transparent' only applies to a primary 'one' form." $u.Line }
    if ($u.Cons.Count -gt 0 -and $u.Position -ne 'postfix') { Fail "'@a[...]' only applies to postfix forms." $u.Line }
    if ($u.Lvalue -and $u.Transparent) { Fail "'value' has no meaning on a transparent form." $u.Line }
}

# no two forms of one bracket and position may accept the same item count
$all = $uses.ToArray()   # (@($list) throws "Argument types do not match" on some PowerShell builds)
for ($x = 0; $x -lt $all.Count; $x++) {
    for ($y = $x + 1; $y -lt $all.Count; $y++) {
        $p = $all[$x]; $q = $all[$y]
        if ($p.Bracket -ne $q.Bracket -or $p.Position -ne $q.Position) { continue }
        $ra = $range[$p.Shape]; $rb = $range[$q.Shape]
        if ($ra[0] -le $rb[1] -and $rb[0] -le $ra[1]) {
            Fail "'$($p.Name)' and '$($q.Name)' accept the same item count on '$($p.Bracket)' ($($q.Position))." $q.Line
        }
    }
}

# non-core bracket symbols need an enum member and a dictionary entry so the lexer can see them
$extra = New-Object System.Collections.Generic.List[object]
$known = @{}
foreach ($k in $opSyms.Keys) { $known[$k] = $true }
# words of the ternary forms; 'else' is already a keyword
foreach ($w in $words) {
    foreach ($sym in $w.Open, $w.Close) {
        if ($sym -eq 'else' -or $known.ContainsKey($sym)) { continue }
        $known[$sym] = $true
        $extra.Add([pscustomobject]@{ Sym = $sym; Name = (ConvertTo-Pascal $sym) + 'Word' })
    }
}
foreach ($bk in $brackets.Values) {
    foreach ($x in 0, 1) {
        $sym = $bk.Symbols[$x]
        if ($coreTok.ContainsKey($sym) -or $known.ContainsKey($sym)) { continue }
        $known[$sym] = $true
        $extra.Add([pscustomobject]@{ Sym = $sym; Name = $bk.Fn + @('Open', 'Close')[$x] })
    }
}

# branch names become enum members, so they must not be VB reserved words
$named = @($ops.ToArray()) + @($uses.ToArray() | Where-Object { -not $_.Transparent })
foreach ($d in $named) {
    if ($vbReserved -contains $d.Name) {
        Fail "Branch name '$($d.Name)' is a VB reserved word; choose another name." $d.Line
    }
}

# ------------------------------------------------------------------ generation helpers

$sb = New-Object System.Text.StringBuilder
function W([string]$s = '') { [void]$sb.AppendLine($s) }

function Fn([int]$k)  { 'Parse' + (ConvertTo-Pascal $groupName[$k]) }   # ParseAdditive
function Gn([int]$k)  { ConvertTo-Pascal $groupName[$k] }               # Additive

function Get-Check($o, [string]$side, [string]$var, [string]$tok) {
    $out = @()
    if ($o.Cons -and $o.Cons.ContainsKey($side)) {
        $types = ($o.Cons[$side] | ForEach-Object { "GetType($_)" }) -join ', '
        $out += "RequireOperand($var, ""$side"", $tok, $types)"
    }
    if ($o.Rules -and $o.Rules.ContainsKey($side)) {
        $r = $o.Rules[$side]
        $out += "RequireValue($var, ""$side"", $tok, OperandRule.$(ConvertTo-Pascal $r.Name), $(if ($r.Soft) { 'True' } else { 'False' }))"
    }
    $out
}

# VB condition: is the current token this operator, in any spelling the lexer does not rewrite?
function Test-Op($o) { (@($o.Symbols[0]) + @($o.Also) | ForEach-Object { "IsOperator(""$_"")" }) -join ' OrElse ' }
function Get-Chain($s) { (@($s) | ForEach-Object { Test-Op $_ }) -join ' OrElse ' }
function Test-Word([string]$w) { if ($w -eq 'else') { 'IsKeyword(KeywordTokenType.C4)' } else { "IsOperator(""$w"")" } }
function Get-Desc($s)  { Esc ((@($s) | ForEach-Object { "'$($_.Symbols[0])'" }) -join ' | ') }

# If/ElseIf/Else ladder over the matched operator symbol (binary levels)
function Emit-Dispatch($s, [string]$assign, [int]$indent) {
    $pad = ' ' * $indent
    $s = @($s); $count = $s.Count; $i = 0
    foreach ($o in $s) {
        $i++
        $test = (@($o.Symbols[0]) + @($o.Also) | ForEach-Object { "String.Equals(op, ""$_"", StringComparison.OrdinalIgnoreCase)" }) -join ' OrElse '
        if     ($count -eq 1)  { W "${pad}If True Then" }
        elseif ($i -eq 1)      { W "${pad}If $test Then" }
        elseif ($i -eq $count) { W "${pad}Else" }
        else                   { W "${pad}ElseIf $test Then" }
        foreach ($pair in @(@('a', 'left'), @('b', 'right'))) {
            $c = Get-Check $o $pair[0] $pair[1] 'tc'
            if ($c) { W "$pad    $c" }
        }
        W "$pad    $assign New $($o.Name)Branch(left, right)"
    }
    W "${pad}End If"
}

# one helper per bracket: consumes  open [ item { ',' item } ] close  and returns the items
function Emit-BracketHelper($bk) {
    $close = Test-Sym $bk.Symbols[1]
    $arg   = if ($bk.At) { Fn $groupLevel[$bk.At] } else { 'ParseExpression' }
    W
    W "        ''' <summary>"
    W "        ''' Consumes $(Esc $bk.Symbols[0]) [ Item { ',' Item } ] $(Esc $bk.Symbols[1])$(if ($bk.Speculative) { '; rewinds and returns Nothing if the closer is missing' })."
    W "        ''' </summary>"
    W "        Private Function Parse$($bk.Fn)Items(ByRef tc As Token) As List(Of INode)"
    if ($bk.Speculative) { W '            Dim mark = Mark()' }
    W '            tc = curr : _adv()'
    W '            Dim saved = LiftSuppression()'
    W '            Dim items As New List(Of INode)'
    W "            If Not ($close) Then"
    W '                Do'
    W "                    Try"
    W "                        items.Add($arg())"
    W "                    Catch e as InterpreterError"
    #W "                        If CompilationMode Then e.Invoke() : Errors.Add(e)"
    W "                        Errors.Add(e)"
    W "                        items.Add(New ErrorLeaf(curr))"
    W "                        Synchronise(TokenType.Comma, GetCoreBracket(""$($bk.Symbols[1])""))"
    W "                    End Try"
    W '                    If curr.Type <> TokenType.Comma Then Exit Do'
    W '                    _adv()'
    W '                Loop'
    W '            End If'
    W "            If Not ($close) Then"
    if ($bk.Speculative) {
        W '                Reset(mark)'
        W '                RestoreSuppression(saved)'
        W '                Return Nothing'
    } else {
        W "                Throw New IncompleteBracketSyntaxError(curr.Line, curr.Column, New String() {""$($bk.Symbols[1])""})"
    }
    W '            End If'
    W '            RestoreSuppression(saved)'
    W '            _adv()'
    W '            Return items'
    W '        End Function'
}

# dispatch on the item count among the forms of one bracket in one position
function Emit-ByCount($bk, $us, [string]$position, [int]$indent) {
    $pad = ' ' * $indent; $i = 0
    $us = @($us)

    # a single form that accepts every count needs no dispatch at all
    if ($us.Count -eq 1 -and $range[$us[0].Shape][0] -eq 0 -and $range[$us[0].Shape][1] -eq [int]::MaxValue) {
        $u = $us[0]
        if ($position -eq 'postfix') {
            $c = Get-Check $u 'a' 'node' 'tc'
            if ($c) { W "$pad$c" }
            W "${pad}node = New $($u.Name)Branch(node, items)"
        }
        else { W "${pad}Return New $($u.Name)Branch(items)" }
        return
    }

    foreach ($u in ($us | Sort-Object { $range[$_.Shape][0] })) {
        $i++
        $r = $range[$u.Shape]; $cond = @()
        if ($r[0] -gt 0) { $cond += "items.Count >= $($r[0])" }
        if ($r[1] -lt [int]::MaxValue) { $cond += "items.Count <= $($r[1])" }
        $test = if ($cond.Count -gt 0) { $cond -join ' AndAlso ' } else { 'True' }
        W "$pad$(if ($i -eq 1) { 'If' } else { 'ElseIf' }) $test Then"
        if ($position -eq 'postfix') {
            $c = Get-Check $u 'a' 'node' 'tc'
            if ($c) { W "$pad    $c" }
            W "$pad    node = New $($u.Name)Branch(node, items)"
        }
        elseif ($u.Transparent) { W "$pad    Return items(0)" }
        else { W "$pad    Return New $($u.Name)Branch(items)" }
    }
    W "${pad}Else"
    W "${pad}    Throw New Exception(""'$($bk.Symbols[0])' ... '$($bk.Symbols[1])' cannot hold "" & items.Count & "" expression(s) here (line "" & tc.Line & "", column "" & tc.Column & "")."")"
    W "${pad}End If"
}

# ------------------------------------------------------------------ emit: header, enum, operator table

W "' <auto-generated>"
W "'   Generated by BranchHierarchy.ps1 from $(Split-Path $InputFile -Leaf). Do not edit by hand."
W "' </auto-generated>"
W 'Imports Fonder.MurasakiUsagi.YayoiCoco.MarthaClient'
W
W 'Partial Public Module Interpreter'
W
W "    ''' <summary>"
W "    ''' The type of operator token."
W "    ''' </summary>"
W '    Public Enum OperatorTokenType'
$j = 1
foreach ($o in $ops) {
    $sym = Esc ($o.Symbols -join ' ')
    W "        ''' <summary>"
    W "        ''' $sym"
    W "        ''' </summary>"
    W "        $($o.Name) = $j"
    $j++
}
foreach ($e in $extra) {
    W "        ''' <summary>"
    W "        ''' $(Esc $e.Sym)"
    W "        ''' </summary>"
    W "        $($e.Name) = $j"
    $j++
}
foreach ($u in $uses) {
    if ($u.Transparent) { continue }          # no class is generated, so no enum member
    $bk = $brackets[$u.Bracket]
    W "        ''' <summary>"
    W "        ''' $(Esc $bk.Symbols[0])...$(Esc $bk.Symbols[1]) ($($u.Position))"
    W "        ''' </summary>"
    W "        $($u.Name) = $j"
    $j++
}
W '    End Enum'
W
W "    ''' <summary>"
W "    ''' Every operator, one row each. Source of truth for <see cref=""GetOperatorInfo""/>."
W "    ''' </summary>"
W '    Friend ReadOnly OperatorTable As OperatorInfo() ='
W '    {'
$rows = foreach ($o in $ops) {
    '        New OperatorInfo(OperatorTokenType.{0}, "{1}", "{2}", {3})' -f `
        $o.Name, ($o.Symbols -join ' '), (Get-Formal $o.Name), $($o.Arity)
}
W (@($rows) -join ",`r`n")
W '    }'
W
W "    ''' <summary>"
W "    ''' Gets an <see cref=""OperatorTable""/> for <see cref=""GetOperatorInfo(OperatorTokenType)""/>."
W "    ''' </summary>"
W "    ''' <returns>A <see cref=""Dictionary(Of OperatorTokenType, OperatorInfo)""/>.</returns>"
W "    Friend ReadOnly Property OperatorInfoByType As Dictionary(Of OperatorTokenType, OperatorInfo)"
W "        Get"
W "            Return OperatorTable.ToDictionary(Function(o) o.Type)"
W "        End Get"
W "    End Property"
W
W "    ''' <summary>"
W "    ''' Looks up an operator's symbol and name from its type, e.g. for error messages."
W "    ''' </summary>"
W '    Friend Function GetOperatorInfo(kind As OperatorTokenType) As OperatorInfo'
W '        Return OperatorInfoByType(kind)'
W '    End Function'
W 
W "    ''' <summary>"
W "    ''' The incumbent list of operators."
W "    ''' </summary>"
W '    Friend ReadOnly Operators As New Dictionary(Of String, OperatorTokenType)(StringComparer.OrdinalIgnoreCase) From'
W '    {'

# flatten (a ternary's two symbols become two entries); when a symbol is shared, keep the
# higher-arity / higher-level meaning (so '+' and '-' resolve to Addition/Subtraction)
$flat = foreach ($o in $ops) { foreach ($sym in $o.Symbols) { [pscustomobject]@{ Sym = $sym; Name = $o.Name; Arity = $o.Arity; Level = $o.Level } } }
$flat = @($flat)
$taken = @{}          # one entry per symbol, or the dictionary initialiser throws at run time
$aliasSyms = @{}
foreach ($a in $aliases) { $aliasSyms[$a.Sym] = $true }
$entries = @(foreach ($y in ($flat | Sort-Object -Property @{ Expression = 'Level'; Descending = $true }, @{ Expression = 'Arity'; Descending = $true })) {
    if ($taken.ContainsKey($y.Sym) -or $aliasSyms.ContainsKey($y.Sym)) { continue }
    $taken[$y.Sym] = $true
    '        {{"{0}", OperatorTokenType.{1}}}' -f $y.Sym, $y.Name
})
$entries += @($extra | ForEach-Object { '        {{"{0}", OperatorTokenType.{1}}}' -f $_.Sym, $_.Name })
$entries += @($aliases | ForEach-Object { '        {{"{0}", OperatorTokenType.{1}}}' -f $_.Sym, $_.Target })
W ($entries -join ",`r`n")
W '    }'
W
W "    ''' <summary>"
W "    ''' Alternate spellings of operators, mapped to the canonical symbol the parser looks for."
W "    ''' </summary>"
$rewritten = @($aliases.ToArray() | Where-Object { $_.Canon })
if ($rewritten.Count -gt 0) {
W '    Friend ReadOnly Aliases As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From'
W '    {'
W (@($rewritten | ForEach-Object { '        {{"{0}", "{1}"}}' -f $_.Sym, $_.Canon }) -join ",`r`n")
W '    }'
} else {
W '    Friend ReadOnly Aliases As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)'
}
W
W '    Partial Public Class Parser'

# ------------------------------------------------------------------ emit: branch classes

W '#Region "Branch definitions"'
$childDoc = @{ left = 'The left child.'; right = 'The right child.'; middle = 'The middle child.' }
foreach ($o in $ops) {
    $name   = $o.Name
    $formal = Get-Formal $name
    $s0     = Esc $o.Symbols[0]
    $sig    = switch ($o.Kind) {
        'unary'   { "${s0}a" }
        'postfix' { "a${s0}" }
        'ternary' { 'a {0} b {1} c' -f $s0, (Esc $o.Symbols[1]) }
        default   { "a $s0 b" }
    }
    $pn     = @('left', 'right', 'middle')[0..($o.Arity - 1)]
    $base   = @('UnaryBranch', 'BinaryBranch', 'TernaryBranch')[$o.Arity - 1]
    $params = ($pn | ForEach-Object { "$_ As INode" }) -join ', '
    $call   = $pn -join ', '
    $docs   = ($pn | ForEach-Object { "            ''' <param name=""$_"">$($childDoc[$_])</param>" }) -join "`r`n"
    $art    = Article $name
    $impl = if ($o.Implements.Count -gt 0) { ' : Implements ' + ($o.Implements -join ', ') } else { '' }

    W @"
        ''' <summary>
        ''' $art ${formal}. ($sig)
        ''' </summary>
        Public NotInheritable Class ${name}Branch : Inherits ${base}${impl}
            Public Overrides ReadOnly Property Type As OperatorTokenType
                Get
                    Return OperatorTokenType.${name}
                End Get
            End Property

            ''' <summary>
            ''' Initialises a new <see cref="${name}Branch"/>.
            ''' </summary>
$docs
            Public Sub New($params)
                MyBase.New($call)
            End Sub
        End Class
"@
}
foreach ($u in $uses) {
    if ($u.Transparent) { continue }
    $bk     = $brackets[$u.Bracket]
    $name   = $u.Name
    $formal = Get-Formal $name
    $o1     = Esc $bk.Symbols[0]
    $c1     = Esc $bk.Symbols[1]
    $art    = Article $name
    if ($u.Position -eq 'postfix') {
        W "        ''' <summary>"
        W "        ''' $art ${formal}. (a$o1...$c1)"
        W "        ''' </summary>"
        W "        Public NotInheritable Class ${name}Branch : Inherits ArgumentedBranch"
        if ($u.Lvalue) { W '            Implements IValueLeaf' }
        W "            Public Overrides ReadOnly Property Type As OperatorTokenType "
        W "                Get "
        W "                    Return OperatorTokenType.${name} "
        W "                End Get "
        W "            End Property "
        W   
        W "            ''' <summary>"
        W "            ''' Initialises a new <see cref=""${name}Branch""/>."
        W "            ''' </summary>"
        W "            ''' <param name=""target"">The operand the brackets follow.</param>"
        W "            ''' <param name=""args"">The bracketed items.</param>"
        W '            Public Sub New(target As INode, args As IEnumerable(Of INode))'
        W '                MyBase.New(target, args)'
        W '            End Sub'
        W '        End Class'
    }
    else {
        W "        ''' <summary>"
        W "        ''' $art ${formal}. ($o1...$c1)"
        W "        ''' </summary>"
        W "        Public NotInheritable Class ${name}Branch : Inherits Inflorescence"
        if ($u.Lvalue) { W '            Implements IValueLeaf' }
        W "            Public Overrides ReadOnly Property Type As OperatorTokenType "
        W "                Get "
        W "                    Return OperatorTokenType.${name} "
        W "                End Get "
        W "            End Property "
        W 
        W "            ''' <summary>"
        W "            ''' Initialises a new <see cref=""${name}Branch""/>."
        W "            ''' </summary>"
        W "            ''' <param name=""items"">The bracketed items.</param>"
        W '            Public Sub New(items As IEnumerable(Of INode))'
        W '                MyBase.New(items)'
        W '            End Sub'
        W '        End Class'
    }
}
W '#End Region'

# ------------------------------------------------------------------ emit: parse functions

W '#Region "Main AST generation"'
$entry = Fn $highest
W @"
        ''' <summary>
        ''' Stub to kick off the automatically-generated function chain.
        ''' </summary>
        ''' <remarks>
        ''' This entire code is automatically generated by gen.ps1.
        ''' </remarks>
        ''' <returns>A full tree consisting of the entire source code reckoned as leaves and branches.</returns>
        Public Function ParseExpression() As INode
            _chkstk() : Return $entry()
        End Function
"@

for ($k = $highest; $k -ge 1; $k--) {
    $s    = @($ops | Where-Object { $_.Level -eq $k })
    $fn   = Fn $k
    $prev = Fn ($k - 1)
    $gn   = Gn $k
    $pgn  = Gn ($k - 1)

    if ($s[0].Kind -eq 'range') {
        # ---- range level: either operand may be missing
        $o = $s[0]; $infix = $o.Symbols[0]; $open = $o.Symbols[1]
        W @"

        ''' <summary>
        ''' $gn = '$infix' $pgn | $pgn [ '$infix' [ $pgn ] | '$open' ]
        ''' </summary>
        ''' <remarks>A missing operand is <see langword="Nothing"/>.</remarks>
        Private Function $fn() As INode
            _chkstk()
            If $(Test-Op $o) Then
                _adv()
                Return New $($o.Name)Branch(Nothing, $prev())
            End If

            Dim left As INode = $prev()

            If $(Test-Op $o) Then
                _adv()
                Dim right As INode = Nothing
                If StartsOperand() Then right = $prev()
                Return New $($o.Name)Branch(left, right)
            ElseIf IsOperator("$open") Then
                _adv()
                Return New $($o.Name)Branch(left, Nothing)
            End If

            Return left
        End Function
"@
    }
    elseif ($s[0].Arity -eq 3) {
        # ---- ternary level: a OPEN b CLOSE c, right-associative
        $desc = Esc ((@($s) | ForEach-Object { "'$($_.Symbols[0])' $gn '$($_.Symbols[1])' $gn" }) -join ' | ')
        W @"

        ''' <summary>
        ''' $gn = $pgn [ $desc ]
        ''' </summary>
        Private Function $fn() As INode
            _chkstk() : Dim first As INode = $prev()

"@
        # every spelling of every ternary; forms sharing an opener are told apart by the closer
        $forms = @(foreach ($o in $s) {
            [pscustomobject]@{ Open = $o.Symbols[0]; Close = $o.Symbols[1]; Op = $o }
            foreach ($w in $o.Words) { [pscustomobject]@{ Open = $w.Open; Close = $w.Close; Op = $o } }
        })
        $openers = @($forms | ForEach-Object { $_.Open } | Select-Object -Unique)
        $i = 0
        foreach ($open in $openers) {
            $i++
            $kw    = if ($i -eq 1) { 'If' } else { 'ElseIf' }
            $same  = @($forms | Where-Object { $_.Open -eq $open })
            # closers that are also binary operators must not be eaten while parsing the second operand
            $hide  = @($same | ForEach-Object { $_.Close } | Where-Object { $c = $_; @($aliases.ToArray() | Where-Object { $_.Sym -eq $c }).Count -gt 0 })
            $inner = if ($hide.Count -gt 0) { "Without(AddressOf $fn, " + (($hide | ForEach-Object { '"' + $_ + '"' }) -join ', ') + ")" } else { "$fn()" }
            W "            $kw IsOperator(""$open"") Then"
            W '                Dim tc As Token = curr : _adv()'
            W "                Dim second As INode = $inner"
            W
            $j = 0
            foreach ($f in $same) {
                $j++
                W "                $(if ($j -eq 1) { 'If' } else { 'ElseIf' }) $(Test-Word $f.Close) Then"
                W '                    _adv()'
                W '                    REM recursing instead of looping makes this right-associative'
                W "                    Dim third As INode = $fn()"
                foreach ($pair in @(@('a', 'first'), @('b', 'second'), @('c', 'third'))) {
                    foreach ($c in Get-Check $f.Op $pair[0] $pair[1] 'tc') { W "                    $c" }
                }
                W "                    Return New $($f.Op.Name)Branch(second, third, first)"
            }
            W '                End If'
            W "                Throw New IncompleteTernarySyntaxError(curr.Line, curr.Column, ""$($same[0].Close)"")"
        }
        W '            End If'
        W
        W '            Return first'
        W '        End Function'
    }
    elseif ($s[0].Righty) {
        # ---- right-associative binary level: recurse into itself, no loop
        $chain = Get-Chain $s
        $desc  = Get-Desc $s
        W @"

        ''' <summary>
        ''' $gn = $pgn [ ($desc) $gn ]
        ''' </summary>
        Private Function $fn() As INode
            _chkstk() : Dim left As INode = $prev()

            If $chain Then
                Dim tc As Token = curr : Dim op As String = curr.Unbox.Value
                _adv()

                REM recursing instead of looping makes this right-associative
                Dim right As INode = $fn()

"@
        Emit-Dispatch $s 'Return' 16
        W '            End If'
        W
        W '            Return left'
        W '        End Function'
    }
    else {
        # ---- left-associative binary level: fold in a loop
        $chain = Get-Chain $s
        $desc  = Get-Desc $s
        W @"

        ''' <summary>
        ''' $gn = $pgn { ($desc) $pgn }
        ''' </summary>
        Private Function $fn() As INode
            Dim left As INode = $prev()

            While $chain
                Dim tc As Token = curr : Dim op As String = curr.Unbox.Value
                _adv()
                Dim right As INode = $prev()

"@
        Emit-Dispatch $s 'left =' 16
        W '            End While'
        W
        W '            Return left'
        W '        End Function'
    }
}

# ---- level 0: prefix unary operators, which then hand over to postfix / primary
$u          = @($ops | Where-Object { $_.Kind -eq 'unary' })
$post       = @($ops | Where-Object { $_.Kind -in 'postfix', 'member' })
$fn0        = Fn 0
$g0         = Gn 0
$postBks    = @($brackets.Values | Where-Object { @(Get-Uses $_ 'postfix').Count -gt 0 })
$primBks    = @($brackets.Values | Where-Object { @(Get-Uses $_ 'primary').Count -gt 0 })
$hasPostfix = $postBks.Count -gt 0 -or $post.Count -gt 0
$next       = if ($hasPostfix) { 'ParsePostfix' } else { 'ParsePrimary' }
$nextDoc    = if ($hasPostfix) { 'Postfix' } else { 'Primary' }
$desc       = Get-Desc $u
W @"

        ''' <summary>
        ''' $g0 = $desc $g0 | $nextDoc
        ''' </summary>
        Private Function $fn0() As INode
            _chkstk()

            REM prefix operators
"@
$i = 0
foreach ($o in $u) {
    $i++
    $kw = if ($i -eq 1) { 'If' } else { 'ElseIf' }
    W "            $kw $(Test-Op $o) Then"
    W "                Dim tc As Token = curr : _adv() : Dim opd = $fn0()"
    $c = Get-Check $o 'a' 'opd' 'tc'
    if ($c) { W "                $c" }
    W "                Return New $($o.Name)Branch(opd)"
}
W '            End If'
W
W "            Return $next()"
W '        End Function'

# used by the range level to tell 'a..' from 'a..b'
$prefixTest = (@($u) | ForEach-Object { Test-Op $_ }) -join ' OrElse '
W
W "        ''' <summary>"
W "        ''' Whether the current token can begin an operand."
W "        ''' </summary>"
W '        Private Function StartsOperand() As Boolean'
$openTests = (@($primBks) | ForEach-Object { Test-Sym $_.Symbols[0] }) -join ' OrElse '
W "            Return IsLeafToken() OrElse $openTests OrElse $prefixTest"
W '        End Function'

foreach ($bk in $brackets.Values) { Emit-BracketHelper $bk }

# ---- postfix: Primary { bracketed items }
if ($hasPostfix) {
    $pdesc = Esc ((@(@($postBks) | ForEach-Object { "'$($_.Symbols[0])' Items '$($_.Symbols[1])'" }) + @($post | ForEach-Object { "'$($_.Symbols[0])'$(if ($_.Kind -eq 'member') { ' Name' })" })) -join ' | ')
    W
    W "        ''' <summary>"
    W "        ''' Postfix = Primary { $pdesc }"
    W "        ''' </summary>"
    W '        Private Function ParsePostfix() As INode'
    W '            Dim node As INode = ParsePrimary()'
    W
    W '            Do'
    $i = 0
    foreach ($bk in $postBks) {
        $i++
        W "                $(if ($i -eq 1) { 'If' } else { 'ElseIf' }) $(Test-Sym $bk.Symbols[0]) Then"
        W '                    Dim tc As Token'
        W "                    Dim items As List(Of INode) = Parse$($bk.Fn)Items(tc)"
        if ($bk.Speculative) { W '                    If items Is Nothing Then Exit Do' }
        Emit-ByCount $bk (Get-Uses $bk 'postfix') 'postfix' 20
    }
    foreach ($o in $post) {
        $i++
        W "                $(if ($i -eq 1) { 'If' } else { 'ElseIf' }) $(Test-Op $o) Then"
        W '                    Dim tc As Token = curr : _adv()'
        $c = Get-Check $o 'a' 'node' 'tc'
        if ($c) { W "                    $c" }
        if ($o.Kind -eq 'member') { W "                    node = New $($o.Name)Branch(node, ParseMemberName())" }
        else                      { W "                    node = New $($o.Name)Branch(node)" }
    }
    W '                Else'
    W '                    Exit Do'
    W '                End If'
    W '            Loop'
    W
    W '            Return node'
    W '        End Function'
}

# ---- primary: bracketed forms, then leaves
$mdesc = if ($primBks.Count -gt 0) { (Esc ((@($primBks) | ForEach-Object { "'$($_.Symbols[0])' Items '$($_.Symbols[1])'" }) -join ' | ')) + ' | ' } else { '' }
W
W "        ''' <summary>"
W "        ''' Primary = ${mdesc}Leaf"
W "        ''' </summary>"
W '        Private Function ParsePrimary() As INode'
W '            REM hand-written forms: query, switch expression, anonymous function (Expressions.vb)'
W '            Dim special As INode = TryParseSpecialPrimary()'
W '            If special IsNot Nothing Then Return special'
W
foreach ($bk in $primBks) {
    W "            If $(Test-Sym $bk.Symbols[0]) Then"
    W '                Dim tc As Token'
    W "                Dim items As List(Of INode) = Parse$($bk.Fn)Items(tc)"
    W '                If items IsNot Nothing Then'
    Emit-ByCount $bk (Get-Uses $bk 'primary') 'primary' 20
    W '                End If'
    W '            End If'
    W
}
W @'
            REM literals and identifiers
            If IsLeafToken() Then
                Dim leaf As Leaf = curr
                _adv()
                Return leaf
            End If

            errant = curr
            Throw New SyntaxError(curr.Line, curr.Column, If(curr.IsKeyValuePair, curr.Unbox.Value, curr.Value))
        End Function
'@
W '#End Region'
W '    End Class'
W 'End Module'

# ------------------------------------------------------------------ write (only if changed)

$text = ($sb.ToString() -replace "`r?`n", "`r`n")
$existing = if (Test-Path -LiteralPath $OutputFile) { [System.IO.File]::ReadAllText($OutputFile) } else { $null }
if ($existing -ceq $text) {
    Write-Host "BranchHierarchy: $(Split-Path $OutputFile -Leaf) is up to date."
}
else {
    [System.IO.File]::WriteAllText($OutputFile, $text, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "BranchHierarchy: wrote $(Split-Path $OutputFile -Leaf) ($($ops.Count) operators, $($uses.Count) bracket forms, $highest levels)."
}
