<#
.SYNOPSIS
    Generates ConstructHierarchy.vb: the if statement (and any other block construct written in the
    same notation) of the parser. Fills the hooks UpperParser.vb calls.

.DESCRIPTION
    A construct is one line:

      blk make <letter> 'opener' [#] ['then'] * [ 'elsif' [#] ['then'] * ] { 'else' * } 'closer'

    The default (see -Spec) is the if statement:

      blk make C 'if' # 'then' * ['elsif' # 'then' *] {'else' *} 'resume'

    Words
    - Every quoted word is a keyword. The words are numbered in order of first appearance, with
      the family letter in front: C1 = if, C2 = then, C3 = elsif, C4 = else, C5 = resume. A word
      that appears again (the second 'then') keeps its number. The numbers are the members of
      KeywordTokenType, so the Keywords table in InterpreterCore.vb has to agree (the script
      warns when a word differs and stops when a member is missing).
    - The construct is named after its opener: 'if' gives IfStatement / IfStatementBranch.

    Symbols
    - #  an expression (the condition).        *  a body.
    - A body is ':' Block, or the word in front of the '*' followed by ':' Block or by one inline
      statement, so  if a: ... resume;  and  if a then b := 1;  both work and can be mixed.
      The word in front of the '*' is written once more inside the [ ], and has to match.
    - [ ... ]  zero or more further clauses of the same shape (elsif); stored as a nested branch.
    - { ... }  zero or one closing arm (else): a word and a body, no expression.
    - The last word is the terminator. It is followed by ';' and is only needed when some body is
      a block. -Relaxed (default B1, 'end') is a generic closer that is also accepted unless
      SelfDocumentingMode is on; pass an empty string to turn that off.

    More than one line may be given (-Spec accepts an array, -InputFile reads one construct per
    line; '#' at the start of a line is a comment). Numbers are shared per file, so two constructs
    of the same letter carry on counting.

    What is generated, all inside Parser:
      <Name>Branch classes (IParentNode), Parse<Name> / Parse<Name>Clause / Parse<Name>Body (and
      ArmBody), TryParseConstruct (what ParseStatement calls), AtConstructContinuation (arm words,
      which let an inline body skip its ';') and AtConstructBoundary (arm and closer words, where
      error recovery stops).

    Remove ConstructHierarchy.vb from the project when using this: both define the same members.

    Errors are printed in MSBuild canonical format so they show up in the VS Error List.
#>
<#
    Librum fabricatoris / Factory script
    ConstructHierarchy.vb

    Creatus in MMXXVI per artificialis intelligentia pro Mattheus Sugui
    Volumen disvloppamenti linguis programmationis Liliana nova

    Created in 2026 by artificial intelligence for Matt Sugui
    Dev script for the new Lilian Programming Langauge
#>

[CmdletBinding(SupportsShouldProcess)]
param(
    [string[]]$Spec        = @("blk make C 'if' # 'then' * ['elsif' # 'then' *] {'else' *} 'resume'"),
    [string]$InputFile     = 'ConstructHierarchy.s.txt',
    [string]$OutputFile    = (Join-Path $PSScriptRoot 'ConstructHierarchy.vb'),
    [string]$KeywordFile   = (Join-Path $PSScriptRoot 'InterpreterCore.vb'),
    [string]$Relaxed       = 'B1'
)

Write-Host "Librum fabricatoris - ConstructHierarchy.vb"
Write-Host "Cr i. MMXXVI p. A. I. pr. M. S. CC-BY-SA-NC"

# ------------------------------------------------------------------ helpers

$source = if ($InputFile) { $InputFile } else { 'ConstructHierarchy.ps1 (-Spec)' }

function Fail([string]$Message, [int]$Line = 0) {
    $loc = if ($Line -gt 0) { "$source($Line)" } else { "$source" }
    Write-Host "$loc : error BL0001: $Message"
    exit 1
}

function Warn([string]$Message) { Write-Host "$source : warning BL0002: $Message" }

function ConvertTo-Pascal([string]$s) {
    -join ($s -split '_' | Where-Object { $_ } | ForEach-Object { $_.Substring(0, 1).ToUpper() + $_.Substring(1) })
}

function Esc([string]$s) { $s.Replace('&', '&amp;').Replace('<', '&lt;').Replace('>', '&gt;') }

function Article([string]$name) { if ('AEIOU'.Contains($name.Substring(0, 1))) { 'An' } else { 'A' } }

function Get-Formal([string]$name) { ([regex]::Replace($name, '([a-z])([A-Z])', '$1 $2')).ToLower() }

function Q([string]$s) { '"' + $s.Replace('"', '""') + '"' }

# ------------------------------------------------------------------ keywords

# enum member -> the word the lexer knows it by, read from the Keywords table
$kwLexeme = @{}
if (Test-Path -LiteralPath $KeywordFile) {
    $kwText = [System.IO.File]::ReadAllText($KeywordFile)
    foreach ($m in [regex]::Matches($kwText, '\{\s*"(?<w>[A-Za-z]+)"\s*,\s*KeywordTokenType\.(?<k>\w+)\s*\}')) {
        $k = $m.Groups['k'].Value
        if (-not $kwLexeme.ContainsKey($k)) { $kwLexeme[$k] = $m.Groups['w'].Value }
    }
}
$kwChecked = $kwLexeme.Count -gt 0
if (-not $kwChecked) {
    Warn "No keywords found in '$KeywordFile'; keyword numbers are not checked."
}

function Test-Kw([string]$kw, [string]$word) {
    if (-not $kwChecked) { return }
    if (-not $kwLexeme.ContainsKey($kw)) {
        Fail "Keyword '$kw' ('$word') is not in the Keywords table of $(Split-Path $KeywordFile -Leaf). Add it to KeywordTokenType and Keywords first."
    }
    if ($word -and $kwLexeme[$kw] -ne $word) {
        Warn "The Keywords table maps $kw to '$($kwLexeme[$kw])', but the spec calls it '$word'. The lexer will not see '$word' until the table says so."
    }
}

# ------------------------------------------------------------------ parse

$lines = if ($InputFile) {
    if (-not (Test-Path -LiteralPath $InputFile)) { Fail 'Input file not found.' }
    [System.IO.File]::ReadAllLines($InputFile)
}
else { $Spec }

$tokRx   = [regex]"'[^']*'|[#*\[\]{}]|\S+"
$script:tk  = @()
$script:pos = 0

function Peek-Tok { if ($script:pos -lt $script:tk.Count) { $script:tk[$script:pos] } else { $null } }
function Take-Tok { $v = Peek-Tok; $script:pos++; $v }
function Test-Word($s) { [bool]($s -and $s -match "^'[^']+'$") }
function Get-Word([string]$s) { $s.Substring(1, $s.Length - 2).ToLower() }

# a clause:  'word' [#] ['then'] *
function Read-Clause([int]$Line, [string]$What) {
    $w = Take-Tok
    if (-not (Test-Word $w)) { Fail "The $What has to start with a quoted keyword." $Line }
    $word = Get-Word $w
    if ($word -notmatch '^[a-z][a-z0-9]*$') { Fail "'$word' is not a valid keyword." $Line }
    $c = [pscustomobject]@{ Word = $word; Expr = $false; Then = $null }
    if ((Peek-Tok) -eq '#') { [void](Take-Tok); $c.Expr = $true }
    if (Test-Word (Peek-Tok)) {
        $c.Then = Get-Word (Take-Tok)
        if ($c.Then -notmatch '^[a-z][a-z0-9]*$') { Fail "'$($c.Then)' is not a valid keyword." $Line }
    }
    if ((Peek-Tok) -ne '*') { Fail "The $What needs a '*' for its body." $Line }
    [void](Take-Tok)
    $c
}

$cons    = New-Object System.Collections.Generic.List[object]
$kwNum   = @{}    # word   -> enum member, e.g. 'elsif' -> C3
$kwOwner = @{}    # letter -> highest number handed out
$openers = @{}

function Get-Kw([string]$word, [string]$letter, [int]$Line) {
    if ($kwNum.ContainsKey($word)) {
        if (-not $kwNum[$word].StartsWith($letter)) { Fail "'$word' is already $($kwNum[$word]) and cannot also belong to family $letter." $Line }
        return $kwNum[$word]
    }
    $i = 1 + $(if ($kwOwner.ContainsKey($letter)) { $kwOwner[$letter] } else { 0 })
    $kwOwner[$letter] = $i
    $kwNum[$word] = "$letter$i"
    $kwNum[$word]
}

$n = 0
foreach ($raw in $lines) {
    $n++
    $line = $raw.Trim()
    if ($line -eq '' -or $line.StartsWith('#')) { continue }

    $script:tk  = @($tokRx.Matches($line) | ForEach-Object { $_.Value })
    $script:pos = 0
    if ($script:tk.Count -lt 6 -or $script:tk[0] -ne 'blk' -or $script:tk[1] -ne 'make' -or $script:tk[2] -notmatch '^[A-Za-z]$') {
        Fail "Expected: blk make <letter> 'opener' [#] ['then'] * [ 'elsif' [#] ['then'] * ] { 'else' * } 'closer'" $n
    }
    $letter = $script:tk[2].ToUpper()
    $script:pos = 3

    $main = Read-Clause $n 'opener clause'

    $repeat = $null
    if ((Peek-Tok) -eq '[') {
        [void](Take-Tok)
        $repeat = Read-Clause $n 'repeated clause'
        if ((Take-Tok) -ne ']') { Fail "Expected ']' after the repeated clause." $n }
        if ($repeat.Expr -ne $main.Expr -or $repeat.Then -ne $main.Then) {
            Fail "The repeated clause has to have the same shape as the opener clause (it is parsed by the same function)." $n
        }
    }

    $arm = $null
    if ((Peek-Tok) -eq '{') {
        [void](Take-Tok)
        $arm = Read-Clause $n 'closing arm'
        if ($arm.Expr -or $arm.Then) { Fail "The closing arm is a word and a body only: { 'else' * }." $n }
        if ((Take-Tok) -ne '}') { Fail "Expected '}' after the closing arm." $n }
    }

    $cl = Take-Tok
    if (-not (Test-Word $cl)) { Fail 'The construct has to end with a quoted terminator keyword.' $n }
    $close = Get-Word $cl
    if ($close -notmatch '^[a-z][a-z0-9]*$') { Fail "'$close' is not a valid keyword." $n }
    if ($null -ne (Peek-Tok)) { Fail "Unexpected '$(Peek-Tok)' after the terminator." $n }

    # number the words in order of first appearance
    $words = @($main.Word, $main.Then, $repeat.Word, $repeat.Then, $arm.Word, $close) | Where-Object { $_ }
    foreach ($w in $words) { [void](Get-Kw $w $letter $n) }

    $name = ConvertTo-Pascal $main.Word
    $name = "${name}Statement"
    if ($openers.ContainsKey($main.Word)) { Fail "'$($main.Word)' opens two constructs." $n }
    $openers[$main.Word] = $true
    foreach ($w in @($main.Then, $repeat.Word, $arm.Word, $close) | Where-Object { $_ }) {
        if ($w -eq $main.Word) { Fail "'$w' is the opener and cannot also play another role." $n }
    }
    if (@($repeat.Word, $arm.Word, $close | Where-Object { $_ }).Count -ne @($repeat.Word, $arm.Word, $close | Where-Object { $_ } | Select-Object -Unique).Count) {
        Fail 'The arm, repeat and terminator words have to differ from each other.' $n
    }

    $cons.Add([pscustomobject]@{
        Name = $name; Letter = $letter; Line = $n
        Expr = $main.Expr
        Open = $main.Word; Then = $main.Then; Repeat = $repeat.Word; Arm = $arm.Word; Close = $close
    })
}
if ($cons.Count -eq 0) { Fail 'No constructs declared.' }

# ------------------------------------------------------------------ validate

foreach ($w in $kwNum.Keys) { Test-Kw $kwNum[$w] $w }

$relaxedLex = $null
if ($Relaxed) {
    Test-Kw $Relaxed $null
    $relaxedLex = if ($kwLexeme.ContainsKey($Relaxed)) { $kwLexeme[$Relaxed] } else { $Relaxed.ToLower() }
    foreach ($c in $cons) {
        if ($kwNum.ContainsKey($relaxedLex) -and $kwNum[$relaxedLex] -ne $Relaxed) { Fail "The relaxed closer '$Relaxed' clashes with $($kwNum[$relaxedLex])." $c.Line }
    }
}

# ------------------------------------------------------------------ generation helpers

$sb = New-Object System.Text.StringBuilder
function W([string]$s = '') { [void]$sb.AppendLine($s) }

function Unique($items) {
    $seen = @{}; $out = New-Object System.Collections.Generic.List[string]
    foreach ($i in $items) { if (-not $seen.ContainsKey($i)) { $seen[$i] = $true; $out.Add($i) } }
    $out.ToArray()
}

function Kw-Is([string]$word)  { "IsKeyword(KeywordTokenType.$($kwNum[$word]))" }
function Kw-Args($words)       { (@($words) | ForEach-Object { "KeywordTokenType.$($kwNum[$_])" }) -join ', ' }

# words that can end a block of this construct: its arms, its terminator, the relaxed terminator
function Get-Stops($c) {
    $l = New-Object System.Collections.Generic.List[string]
    if ($c.Repeat) { $l.Add($c.Repeat) }
    if ($c.Arm)    { $l.Add($c.Arm) }
    $l.Add($c.Close)
    Unique $l
}

function Get-Grammar($c) {
    $head = if ($c.Expr) { ' Expression' } else { '' }
    $g = "'$($c.Open)'$head Body"
    if ($c.Repeat) { $g += " { '$($c.Repeat)'$head Body }" }
    if ($c.Arm)    { $g += " [ '$($c.Arm)' Body ]" }
    $g += " [ '$($c.Close)' ';' ]"
    Esc $g
}

# ------------------------------------------------------------------ emit: header

W "' <auto-generated>"
W "'   Generated by ConstructHierarchy.ps1 from $(if ($InputFile) { Split-Path $InputFile -Leaf } else { 'its built-in -Spec' }). Do not edit by hand."
W "' </auto-generated>"
W 'Imports Fonder.MurasakiUsagi.YayoiCoco.MarthaClient'
W
W 'Partial Public Module Interpreter'
W '    Partial Public Class Parser'

# ------------------------------------------------------------------ emit: classes

W '#Region "Block definitions"'
foreach ($c in $cons) {
    $name   = $c.Name
    $formal = Get-Formal $name
    $hasAlt = [bool]($c.Repeat -or $c.Arm)

    $fields = New-Object System.Collections.Generic.List[object]
    if ($c.Expr) { $fields.Add([pscustomobject]@{ Prop = 'Condition'; Local = 'condition'; Type = 'INode'; Doc = 'The condition.'; Optional = $false }) }
    $bodyDoc = if ($c.Expr) { 'The block that runs when the condition holds.' } else { 'The block that runs.' }
    $fields.Add([pscustomobject]@{ Prop = 'Body'; Local = 'body'; Type = 'BlockBranch'; Doc = $bodyDoc; Optional = $false })
    if ($hasAlt) {
        $parts = @()
        if ($c.Repeat) { $parts += "another <see cref=""${name}Branch""/> ($($c.Repeat))" }
        if ($c.Arm)    { $parts += "a <see cref=""BlockBranch""/> ($($c.Arm))" }
        $parts += 'or <see langword="Nothing"/>'
        $fields.Add([pscustomobject]@{ Prop = 'Alternative'; Local = 'alternative'; Type = 'INode'; Doc = "What runs otherwise: $($parts -join ', ')."; Optional = $true })
    }

    W "        ''' <summary>"
    W "        ''' $(Article $name) $formal. ($($c.Open) a: ... $($c.Close);)"
    W "        ''' </summary>"
    if ($hasAlt) {
        W "        ''' <remarks>"
        if ($c.Repeat -and $c.Arm) {
            W "        ''' <c>$($c.Repeat)</c> is stored as a nested <see cref=""${name}Branch""/> in"
            W "        ''' <see cref=""Alternative""/>; <c>$($c.Arm)</c> is stored as a <see cref=""BlockBranch""/> there."
        }
        elseif ($c.Repeat) { W "        ''' <c>$($c.Repeat)</c> is stored as a nested <see cref=""${name}Branch""/> in <see cref=""Alternative""/>." }
        else               { W "        ''' <c>$($c.Arm)</c> is stored as a <see cref=""BlockBranch""/> in <see cref=""Alternative""/>." }
        W "        ''' </remarks>"
    }
    W "        Public NotInheritable Class ${name}Branch : Implements IParentNode"
    foreach ($f in $fields) {
        W "            ''' <summary>"
        W "            ''' $($f.Doc)"
        W "            ''' </summary>"
        W "            Public ReadOnly Property $($f.Prop) As $($f.Type)"
        W
    }

    W "            ''' <summary>"
    W "            ''' Initialises a new <see cref=""${name}Branch""/>."
    W "            ''' </summary>"
    foreach ($f in $fields) { W "            ''' <param name=""$($f.Local)"">$($f.Doc)</param>" }
    W "            Public Sub New($(($fields | ForEach-Object { "$($_.Local) As $($_.Type)" }) -join ', '))"
    foreach ($f in $fields) { W "                Me.$($f.Prop) = $($f.Local)" }
    W '            End Sub'
    W

    W '            Private ReadOnly Property Children As IEnumerable(Of INode) Implements IParentNode.Children'
    W '                Get'
    $lead = @($fields | Where-Object { -not $_.Optional } | ForEach-Object { $_.Prop }) -join ', '
    W "                    Dim kids As New List(Of INode) From {$lead}"
    foreach ($f in ($fields | Where-Object { $_.Optional })) { W "                    If $($f.Prop) IsNot Nothing Then kids.Add($($f.Prop))" }
    W '                    Return kids'
    W '                End Get'
    W '            End Property'
    W '        End Class'
    W
}
W '#End Region'
W

# ------------------------------------------------------------------ emit: parsing

W '#Region "Block parsing"'

W "        ''' <summary>"
W "        ''' Parses the construct that starts at the current token, if there is one."
W "        ''' </summary>"
W "        ''' <param name=""result"">The construct, when one was parsed.</param>"
W "        ''' <returns><see langword=""True""/> if the current token opened a construct; otherwise, <see langword=""False""/> and nothing is consumed.</returns>"
W '        Private Function TryParseConstruct(ByRef result As INode) As Boolean'
foreach ($c in $cons) {
    W "            If $(Kw-Is $c.Open) Then"
    W "                result = Parse$($c.Name)()"
    W '                Return True'
    W '            End If'
}
W '            Return False'
W '        End Function'
W

$arms = New-Object System.Collections.Generic.List[string]
$bounds = New-Object System.Collections.Generic.List[string]
foreach ($c in $cons) {
    foreach ($w in @($c.Repeat, $c.Arm) | Where-Object { $_ }) { $arms.Add($w); $bounds.Add($w) }
    $bounds.Add($c.Close)
}
$continuers = Unique $arms
$boundaries = Unique $bounds

W "        ''' <summary>"
W "        ''' Whether the current token is a keyword that continues the construct around it, e.g. an"
W "        ''' <c>$(($continuers -join '</c> or <c>'))</c>. An inline body that is followed by one may leave out its ';'."
W "        ''' </summary>"
W '        Private Function AtConstructContinuation() As Boolean'
if ($continuers.Count -gt 0) { W ('            Return ' + (($continuers | ForEach-Object { Kw-Is $_ }) -join ' OrElse ')) }
else { W '            Return False' }
W '        End Function'
W

W "        ''' <summary>"
W "        ''' Whether the current token is a keyword that continues or closes some construct. Error"
W "        ''' recovery stops here rather than skipping over it."
W "        ''' </summary>"
W '        Private Function AtConstructBoundary() As Boolean'
W ('            Return ' + (($boundaries | ForEach-Object { Kw-Is $_ }) -join ' OrElse '))
W '        End Function'

foreach ($c in $cons) {
    $name  = $c.Name
    $stops = Kw-Args (Get-Stops $c)
    if ($Relaxed) { $stops += ", KeywordTokenType.$Relaxed" }
    $openers = (@("'$($c.Open)'") + @($c.Repeat | Where-Object { $_ } | ForEach-Object { "'$_'" })) -join '/'
    $head    = if ($c.Expr) { ' Expression' } else { '' }

    # ---- the construct: one clause chain plus the shared terminator
    W
    W "        ''' <summary>"
    W "        ''' $name = $(Get-Grammar $c)"
    W "        ''' </summary>"
    W "        Private Function Parse${name}() As INode"
    W '            Dim hasBlock As Boolean = False'
    W "            Dim result As ${name}Branch = Parse${name}Clause(hasBlock)"
    W
    W "            ' the terminator is only needed when some branch is a block; an all-inline chain has"
    W "            ' already ended with the ';' of its last statement"
    W '            If hasBlock Then'
    if ($Relaxed) {
        W "                If Not SelfDocumentingMode AndAlso IsKeyword(KeywordTokenType.$Relaxed) Then"
        W "                    _adv() ' '$relaxedLex' is allowed in relaxed mode"
        W '                Else'
        W "                    errant = curr ' lets the grammarian report '$relaxedLex' as StrictNoEndSyntaxError"
        W "                    ExpectKeyword(KeywordTokenType.$($kwNum[$c.Close]), $(Q $c.Close))"
        W '                End If'
    }
    else {
        W '                errant = curr'
        W "                ExpectKeyword(KeywordTokenType.$($kwNum[$c.Close]), $(Q $c.Close))"
    }
    W '                ExpectSemicolon()'
    W '            End If'
    W '            Return result'
    W '        End Function'

    # ---- one clause: opener, header, body and the arm that follows
    W
    W "        ''' <summary>"
    W "        ''' Parses $openers$head Body and whatever follows it, but not the terminator"
    W "        ''' (only <see cref=""Parse${name}""/> consumes that, so a whole chain shares one)."
    W "        ''' </summary>"
    W "        ''' <param name=""hasBlock"">Set to true if any branch of the chain is in block form.</param>"
    W "        Private Function Parse${name}Clause(ByRef hasBlock As Boolean) As ${name}Branch"
    W "            _chkstk() : _adv() ' $openers"
    if ($c.Expr) { W '            Dim condition As INode = ParseExpression()' }
    W "            Dim body As BlockBranch = Parse${name}Body(hasBlock)"
    if ($c.Repeat -or $c.Arm) {
        W
        W '            Dim alternative As INode = Nothing'
        $kw = 'If'
        if ($c.Repeat) {
            W "            If $(Kw-Is $c.Repeat) Then"
            W "                alternative = Parse${name}Clause(hasBlock)"
            $kw = 'ElseIf'
        }
        if ($c.Arm) {
            W "            $kw $(Kw-Is $c.Arm) Then"
            W '                _adv()'
            W "                alternative = Parse${name}ArmBody(hasBlock)"
        }
        W '            End If'
    }
    W
    $ctor = (@($(if ($c.Expr) { 'condition' }), 'body', $(if ($c.Repeat -or $c.Arm) { 'alternative' })) | Where-Object { $_ }) -join ', '
    W "            Return New ${name}Branch($ctor)"
    W '        End Function'

    # ---- body: ':' Block, or with a 'then' word also an inline statement
    W
    W "        ''' <summary>"
    if ($c.Then) { W "        ''' Body = ':' Block | '$($c.Then)' ( ':' Block | Inline )" }
    else         { W "        ''' Body = ':' Block" }
    W "        ''' </summary>"
    W "        ''' <param name=""hasBlock"">Set to true if the body turns out to be a block.</param>"
    W "        Private Function Parse${name}Body(ByRef hasBlock As Boolean) As BlockBranch"
    W '            If IsOperator(":") Then'
    W '                _adv()'
    W '                hasBlock = True'
    W "                Return ParseBlock($stops)"
    if ($c.Then) {
        W "            ElseIf $(Kw-Is $c.Then) Then"
        W '                _adv()'
        W "                If IsOperator("":"") Then ' '$($c.Then):' is just another way to open a block"
        W '                    _adv()'
        W '                    hasBlock = True'
        W "                    Return ParseBlock($stops)"
        W '                End If'
        W '                Return ParseInlineBody()'
    }
    W '            End If'
    W "            Throw New ExpectedColonSyntaxError(curr.Line, curr.Column, GetKeywordSetName(KeywordTokenType.$($kwNum[$c.Open])))"
    W '        End Function'

    # ---- arm body: ':' Block | Inline
    if ($c.Arm) {
        W
        W "        ''' <summary>"
        W "        ''' ArmBody = ':' Block | Inline"
        W "        ''' </summary>"
        W "        ''' <param name=""hasBlock"">Set to true if the body turns out to be a block.</param>"
        W "        Private Function Parse${name}ArmBody(ByRef hasBlock As Boolean) As BlockBranch"
        W '            If IsOperator(":") Then'
        W '                _adv()'
        W '                hasBlock = True'
        W "                Return ParseBlock($stops)"
        W '            End If'
        W '            Return ParseInlineBody()'
        W '        End Function'
    }
}
W '#End Region'
W '    End Class'
W 'End Module'

# ------------------------------------------------------------------ write (only if changed)

$text = ($sb.ToString() -replace "`r?`n", "`r`n")
$existing = if (Test-Path -LiteralPath $OutputFile) { [System.IO.File]::ReadAllText($OutputFile) } else { $null }
if ($existing -ceq $text) {
    Write-Host "ConstructHierarchy: $(Split-Path $OutputFile -Leaf) is up to date."
}
else {
    [System.IO.File]::WriteAllText($OutputFile, $text, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "ConstructHierarchy: wrote $(Split-Path $OutputFile -Leaf) ($($cons.Count) constructs, $($kwNum.Count) keywords)."
}