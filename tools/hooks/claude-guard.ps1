<#
.SYNOPSIS
  axKit's guard: Claude Code runs it before every call of its tools Bash, Monitor, PowerShell, Read, Edit, NotebookEdit,
  Write, Grep, Glob and Agent (a PreToolUse hook; the entry for .claude/settings.json is
  tools/hooks/claude-guard-settings.json), and it refuses, or asks the maintainer about, the calls that the table beside
  it, tools/hooks/claude-guard.json, names. Monitor's command is read as a Bash command, NotebookEdit's notebook_path as
  an Edit's file_path.

.DESCRIPTION
  The maintainer's ask of 2026-12-03: an agent working in this repository is treated as a possibly careless or
  dangerous actor, and a rule held by care becomes a rule held by a check that refuses. Each row of the table is one
  rule written today, its source named in the row: the private things beside the repository, the raw recordings, the
  files of secrets, packages and installs, git's history and hooks, the release, other people's processes, NVDA and
  live runs, the guards' own files, and what an agent never does. The rows are data, read by this script and by
  GuardTests, which feeds this script every row's examples and thirty everyday commands.

  Claude Code gives the call as JSON on standard input: tool_name, tool_input, cwd, and inside a subagent agent_id and
  agent_type (no agent_id is the main session). A contributor (tools\contributor.ps1, docs/axKit/working-process.md
  section 3) is a session of its own in its worktree, with no agent_id; its process carries AXKIT_CONTRIBUTOR and
  AXDEV_ROLE, a mark that only adds limits, so nobody gains by setting it: it is judged as a subagent of its role's
  type (builder unless writer), the places beside the repository are those beside the main checkout, and its file
  tools (Read, Edit, Write, NotebookEdit, Grep, Glob) reach its worktree alone for a write, its worktree and the plan
  (the folders priorities and builds of the management repository) alone for a read.
  The answer, as code.claude.com/docs/en/hooks gives it:
    - nothing and exit code 0: the call runs;
    - one sentence per refusing row on the error output and exit code 2: the call is refused, and the sentences go
      to the assistant (what was refused, why, and the right way);
    - for an asking row in the main session, exit code 0 with permissionDecision "ask" as JSON: the maintainer is
      asked. A subagent is never asked (nobody answers there): it is refused, and told to ask the coordinator.
  Any other exit code is a failure of the hook, which the settings entry's "onFailure": "block" turns into a refusal:
  so this script ends with 0 or 2 alone, and whatever it cannot read (no JSON, a field missing, an unknown tool, a
  row it cannot evaluate) it lets pass, except that a row that matched before the fault still refuses. A table that
  does not read (missing, not JSON, no rows) lets every call pass too, so that a damaged table never locks a session
  out, but not silently: one line on the error output, and tools\session-start.ps1 says so every session.

  How a shell command is read: a command longer than the table's longestCommand is not read at all and is refused
  with a sentence that names the number (reading takes time, and a hook that runs past its 30 seconds refuses with no
  reason); else it is split into its simple commands on ; | & && || newlines and brackets outside quotes; a quoted
  word, a here-string and a Bash heredoc's body are one word, never a command (a heredoc given to a shell is read as
  that shell's commands); in PowerShell a statement that starts with a quoted string, or assigns one, is an
  expression with no program; a nested shell (powershell -Command, -EncodedCommand or -File, cmd /c, bash -c, wsl,
  Invoke-Expression, Start-Process) and a wrapper (timeout, env, xargs, tools\native.ps1 and the like) are read
  inside; the program is named without its folder and extension, a script with its folders (tools/commit.ps1), and
  git without the options before its verb (git -C . push is git push, with -c settings kept at the end); cd and
  Set-Location move the folder later words are read from; $env:NAME, %NAME% and ~ are expanded. A path rule is
  matched on the full path with .. resolved; the rows marked byName also on a folder's or a file's name in a word,
  on a word with a wildcard that could name the protected thing, and on a recursive read, search or copy (or a
  listing piped onward) over the folder that holds it or a folder above; a search's pattern (Select-String -Pattern,
  grep, git grep, findstr) is not a path.

  What it cannot see, the stated limits (docs/axKit/working-process.md, The hard blocks): a command built at run time
  from pieces ("$(...)", a variable, a script file written first and then run), what a script or a program does
  inside, files a program reads without naming them, and the other spellings of a path (an 8.3 short name, a \\?\ or
  \\localhost\C$ prefix, a trailing dot, a drive made with subst, a junction made at run time).

  Windows PowerShell 5.1, ASCII, no module: one call is the start of powershell.exe and a few tens of milliseconds.

.EXAMPLE
  '{"tool_name":"PowerShell","tool_input":{"command":"git -C . push"},"cwd":"C:\\x"}' | powershell -NoProfile -File tools\hooks\claude-guard.ps1
#>
$ErrorActionPreference = 'Stop'

$hits = New-Object System.Collections.Generic.List[object]

# The verdict, once: the refusals on the error output with exit code 2; else the asks as JSON; else nothing.
function Exit-Verdict {
    $refused = @($hits | Where-Object { $_.Refuse })
    if ($refused.Count -gt 0) {
        foreach ($hit in $refused) { [Console]::Error.WriteLine($hit.Said) }
        exit 2
    }
    if ($hits.Count -gt 0) {
        $reason = @($hits | ForEach-Object { $_.Said }) -join ' '
        $answer = @{ hookSpecificOutput = @{ hookEventName = 'PreToolUse'; permissionDecision = 'ask'; permissionDecisionReason = $reason } }
        [Console]::Out.Write($json.Serialize($answer))
    }
    exit 0
}

# The items of an array from one index on; nothing past its end (PowerShell's a..b counts down when b is below a).
function Get-From($items, [int]$start) {
    $all = @($items)
    if ($start -ge $all.Count) { return @() }
    return @($all[$start..($all.Count - 1)])
}

# $env:NAME, ${env:NAME}, %NAME%, $HOME and the like, and a leading ~, as the shells would expand them.
$fromEnvironment = [System.Text.RegularExpressions.MatchEvaluator] {
    param($named)
    $name = $named.Groups[1].Value
    if ($name -eq 'HOME' -and -not $env:HOME) { $name = 'USERPROFILE' }
    $value = [Environment]::GetEnvironmentVariable($name)
    if ($value) { return $value }
    return $named.Value
}
function Expand-Text([string]$text) {
    if (-not $text) { return '' }
    if ($text.IndexOfAny([char[]]'$%~') -lt 0) { return $text }
    # Each pattern only where its sign is (a PowerShell word holds a $ often, and a replace costs).
    $t = $text
    if ($t.IndexOf('env:', [StringComparison]::OrdinalIgnoreCase) -ge 0) { $t = [regex]::Replace($t, '\$\{?env:(\w+)\}?', $fromEnvironment, 'IgnoreCase') }
    if ($t.IndexOf('%') -ge 0) { $t = [regex]::Replace($t, '%(\w+)%', $fromEnvironment) }
    if ($t -match '\$\{?(HOME|USERPROFILE|TEMP|TMP|APPDATA|LOCALAPPDATA)\}?(?!\w)') { $t = [regex]::Replace($t, '\$\{?(HOME|USERPROFILE|TEMP|TMP|APPDATA|LOCALAPPDATA)\}?(?!\w)', $fromEnvironment, 'IgnoreCase') }
    if ($t -match '^~([\\/]|$)') { $t = $env:USERPROFILE + $t.Substring(1) }
    return $t
}

# A path as a full path, from the folder it is read in: .. and . resolved, Git Bash's /c/ read as C:\. Never throws.
# Kept by path and folder: a long command names the same words many times.
$fullCache = @{}
function Get-FullPath([string]$path, [string]$base) {
    $key = $base + '|' + $path
    if ($fullCache.ContainsKey($key)) { return $fullCache[$key] }
    $full = Find-FullPath $path $base
    $fullCache[$key] = $full
    return $full
}

function Find-FullPath([string]$path, [string]$base) {
    $p = (Expand-Text $path).Trim()
    if (-not $p) { return $null }
    if ($p -match '^/([a-zA-Z])(/|$)') { $p = $Matches[1] + ':\' + $p.Substring(2) }
    $p = $p.Replace('/', '\')
    if ($p -match '^[a-zA-Z]:\\' -or $p.StartsWith('\\')) {
        $full = $p
    } elseif ($p -match '^[a-zA-Z]:$') {
        $full = $p + '\'
    } elseif ($p.StartsWith('\')) {
        if ($base.Length -lt 2) { return $null }
        $full = $base.Substring(0, 2) + $p
    } else {
        $full = $base.TrimEnd('\') + '\' + $p
    }
    $parts = New-Object System.Collections.Generic.List[string]
    foreach ($part in $full.Split('\')) {
        if ($part -eq '' -or $part -eq '.') { continue }
        if ($part -eq '..') {
            if ($parts.Count -gt 1) { $parts.RemoveAt($parts.Count - 1) }
            continue
        }
        $parts.Add($part)
    }
    $joined = $parts -join '\'
    if ($full.StartsWith('\\')) { return '\\' + $joined }
    if ($parts.Count -eq 1) { return $joined + '\' }
    return $joined
}

function Get-Leaf([string]$path) { return ($path -split '[\\/]')[-1] }

# The characters that mean something to one of the shells; a run of any other characters is part of a word as it
# stands, and is taken whole (a character at a time, a long command took seconds; the look at caa14c2f, M10).
$specials = " `t`r`n" + "'" + '"' + '`$#<>;|&(){},^@\'
$specialChars = $specials.ToCharArray()
$wildcards = [char[]]'*?['
$expandChars = [char[]]'$%~'

# The simple commands of a command line, each with its words and the statement it belongs to. The mode is the
# shell's: ps (PowerShell: backtick escapes, '' in single quotes, here-strings), bash (backslash escapes, heredocs) or
# cmd (^ escapes, double quotes alone). A word written to by a redirection (>, >>) is marked Redirect; a heredoc's body
# is the Input of the command its line ends in.
function Split-Line([string]$text, [string]$mode) {
    $commands = New-Object System.Collections.Generic.List[object]
    $words = New-Object System.Collections.Generic.List[object]
    $word = New-Object System.Text.StringBuilder
    $docs = New-Object System.Collections.Generic.List[object]
    $state = @{ InWord = $false; Quoted = $false; Pending = $false; Statement = 0; Input = $null }
    $endWord = {
        if ($state.InWord) {
            $words.Add([pscustomobject]@{ Text = $word.ToString(); Quoted = $state.Quoted; Redirect = $state.Pending })
            [void]$word.Clear()
            $state.InWord = $false
            $state.Quoted = $false
            $state.Pending = $false
        }
    }
    $endCommand = {
        . $endWord
        if ($words.Count -gt 0) {
            $commands.Add([pscustomobject]@{ Words = $words.ToArray(); Statement = $state.Statement; Input = $state.Input })
            $words.Clear()
        }
        $state.Input = $null
    }
    $n = $text.Length
    $i = 0
    while ($i -lt $n) {
        $c = $text[$i]
        if ($specials.IndexOf($c) -lt 0) {
            $stop = $text.IndexOfAny($specialChars, $i)
            if ($stop -lt 0) { $stop = $n }
            [void]$word.Append($text, $i, $stop - $i)
            $state.InWord = $true
            $i = $stop
            continue
        }
        $next = if ($i + 1 -lt $n) { $text[$i + 1] } else { [char]0 }
        # A Bash heredoc: << or <<- and its word; its body, the lines after this one up to the word alone on a line,
        # is no command of this line (<<< is a here string, a word like any other).
        if ($mode -eq 'bash' -and $c -eq '<' -and $next -eq '<') {
            . $endWord
            if ($i + 2 -lt $n -and $text[$i + 2] -eq '<') { $i += 3; continue }
            $j = $i + 2
            $strip = $false
            if ($j -lt $n -and $text[$j] -eq '-') { $strip = $true; $j++ }
            while ($j -lt $n -and ($text[$j] -eq ' ' -or $text[$j] -eq "`t")) { $j++ }
            $mark = New-Object System.Text.StringBuilder
            while ($j -lt $n -and " `t`r`n;|&<>()".IndexOf($text[$j]) -lt 0) {
                if ("'`"\".IndexOf($text[$j]) -lt 0) { [void]$mark.Append($text[$j]) }
                $j++
            }
            if ($mark.Length -gt 0) { $docs.Add([pscustomobject]@{ Mark = $mark.ToString(); Strip = $strip }) }
            $i = $j
            continue
        }
        if ($c -eq "`n" -and $docs.Count -gt 0) {
            $body = New-Object System.Text.StringBuilder
            $j = $i + 1
            foreach ($doc in $docs) {
                while ($j -lt $n) {
                    $lineEnd = $text.IndexOf("`n", $j)
                    if ($lineEnd -lt 0) { $lineEnd = $n }
                    $line = $text.Substring($j, $lineEnd - $j).TrimEnd("`r")
                    $j = $lineEnd + 1
                    $bare = if ($doc.Strip) { $line.TrimStart("`t") } else { $line }
                    if ($bare -eq $doc.Mark) { break }
                    [void]$body.Append($line).Append("`n")
                }
            }
            $docs.Clear()
            $state.Input = $body.ToString()
            . $endCommand
            $state.Statement++
            $i = $j
            continue
        }
        # A here-string: @' or @" at the end of its line, to '@ or "@ at the start of a line; one quoted word.
        if ($mode -eq 'ps' -and $c -eq '@' -and -not $state.InWord -and ($next -eq "'" -or $next -eq '"')) {
            $lineEnd = $text.IndexOf("`n", $i + 2)
            if ($lineEnd -ge 0 -and $text.Substring($i + 2, $lineEnd - $i - 2).Trim() -eq '') {
                $close = $text.IndexOf("`n" + $next + '@', $lineEnd)
                if ($close -lt 0) { $close = $n }
                [void]$word.Append($text.Substring($lineEnd + 1, [Math]::Max(0, $close - $lineEnd - 1)))
                $state.InWord = $true
                $state.Quoted = $true
                $i = $close + 3
                continue
            }
        }
        if ($c -eq "'" -and $mode -ne 'cmd') {
            $state.InWord = $true
            $state.Quoted = $true
            $j = $i + 1
            while ($j -lt $n) {
                if ($text[$j] -eq "'") {
                    if ($mode -eq 'ps' -and $j + 1 -lt $n -and $text[$j + 1] -eq "'") { [void]$word.Append("'"); $j += 2; continue }
                    break
                }
                [void]$word.Append($text[$j])
                $j++
            }
            $i = $j + 1
            continue
        }
        if ($c -eq '"') {
            $state.InWord = $true
            $state.Quoted = $true
            $j = $i + 1
            while ($j -lt $n) {
                $d = $text[$j]
                if ($mode -eq 'ps' -and $d -eq '`' -and $j + 1 -lt $n) { [void]$word.Append($text[$j + 1]); $j += 2; continue }
                if ($mode -eq 'bash' -and $d -eq '\' -and $j + 1 -lt $n -and '"\$`'.IndexOf($text[$j + 1]) -ge 0) { [void]$word.Append($text[$j + 1]); $j += 2; continue }
                if ($d -eq '"') {
                    if ($mode -eq 'ps' -and $j + 1 -lt $n -and $text[$j + 1] -eq '"') { [void]$word.Append('"'); $j += 2; continue }
                    break
                }
                [void]$word.Append($d)
                $j++
            }
            $i = $j + 1
            continue
        }
        # An escape outside quotes: the next character is the word's; a line continuation is nothing.
        if (($mode -eq 'ps' -and $c -eq '`') -or ($mode -eq 'bash' -and $c -eq '\') -or ($mode -eq 'cmd' -and $c -eq '^')) {
            $skip = 2
            if ($next -eq "`r" -and $i + 2 -lt $n -and $text[$i + 2] -eq "`n") { $skip = 3 }
            elseif ($next -ne "`n" -and $next -ne "`r" -and $i + 1 -lt $n) { [void]$word.Append($next); $state.InWord = $true }
            $i += $skip
            continue
        }
        if ($c -eq '$' -and $next -eq '{') {
            $close = $text.IndexOf('}', $i)
            if ($close -gt 0) {
                [void]$word.Append($text.Substring($i, $close - $i + 1))
                $state.InWord = $true
                $i = $close + 1
                continue
            }
        }
        if ($mode -ne 'cmd' -and $c -eq '#' -and -not $state.InWord) {
            $lineEnd = $text.IndexOf("`n", $i)
            if ($lineEnd -lt 0) { break }
            $i = $lineEnd
            continue
        }
        if ($mode -eq 'ps' -and $c -eq '<' -and $next -eq '#') {
            $close = $text.IndexOf('#>', $i + 2)
            if ($close -lt 0) { break }
            $i = $close + 2
            continue
        }
        if ($c -eq ' ' -or $c -eq "`t" -or $c -eq "`r" -or ($c -eq ',' -and $mode -eq 'ps') -or ($c -eq '<' -and $mode -ne 'ps')) {
            . $endWord
            $i++
            continue
        }
        if ($c -eq '>') {
            # A stream's number right before it (2>, *>) is no word of the command.
            if ($state.InWord -and -not $state.Quoted -and $word.ToString() -match '^[1-6*]$') { [void]$word.Clear(); $state.InWord = $false }
            . $endWord
            $i++
            if ($i -lt $n -and $text[$i] -eq '>') { $i++ }
            if ($i -lt $n -and $text[$i] -eq '&') {
                $i++
                while ($i -lt $n -and [char]::IsDigit($text[$i])) { $i++ }
                continue
            }
            $state.Pending = $true
            continue
        }
        # PowerShell's call operator: a single & where a command starts is a word, so that the quoted program after it
        # is read as the program and not as a string.
        if ($mode -eq 'ps' -and $c -eq '&' -and $next -ne '&' -and -not $state.InWord -and ($words.Count -eq 0 -or ($words.Count -eq 2 -and $words[1].Text -match '^[-+*/]?=$'))) {
            $words.Add([pscustomobject]@{ Text = '&'; Quoted = $false; Redirect = $false })
            $i++
            continue
        }
        if ($c -eq ';' -or $c -eq '|' -or $c -eq '&' -or $c -eq "`n" -or $c -eq '(' -or $c -eq ')' -or $c -eq '{' -or $c -eq '}' -or ($c -eq '`' -and $mode -eq 'bash')) {
            . $endCommand
            if (($c -eq '|' -and $next -ne '|') -or $c -eq '(' -or $c -eq ')' -or $c -eq '{' -or $c -eq '}') {
                $i++
                continue
            }
            $state.Statement++
            if (($c -eq '|' -or $c -eq '&') -and $next -eq $c) { $i += 2 } else { $i++ }
            continue
        }
        [void]$word.Append($c)
        $state.InWord = $true
        $i++
    }
    . $endCommand
    return , $commands.ToArray()
}

# The words of a search that are its pattern, not a path (Select-String -Pattern, grep's, git grep's and findstr's
# first word that is no option, or the word after -e): their indexes among the command's words, as a set.
function Get-SearchMarks($words, [string]$program) {
    $marks = @{}
    $from = 1
    if ($program -eq 'git') {
        $a = 1
        while ($a -lt $words.Count) {
            $o = $words[$a].Text
            if ($o -ceq '-C' -or $o -ceq '-c' -or $o -match '^--(git-dir|work-tree|namespace|config-env|super-prefix|exec-path)$') { $a += 2; continue }
            if ($o.StartsWith('-')) { $a++; continue }
            break
        }
        if ($a -ge $words.Count -or $words[$a].Text -ne 'grep') { return $marks }
        $from = $a + 1
    } elseif ($program -notmatch '^(select-string|sls|grep|egrep|fgrep|rg|ag|ack|findstr)$') {
        return $marks
    }
    if ($program -eq 'select-string' -or $program -eq 'sls') {
        for ($a = $from; $a -lt $words.Count; $a++) {
            if ($words[$a].Text -match '^-patt(e(r(n)?)?)?$') {
                if ($a + 1 -lt $words.Count) { $marks[$a + 1] = $true }
                return $marks
            }
        }
        if ($from -lt $words.Count -and -not $words[$from].Text.StartsWith('-')) { $marks[$from] = $true }
        return $marks
    }
    $given = $false
    for ($a = $from; $a -lt $words.Count; $a++) {
        $o = $words[$a].Text
        if ($o -ceq '-e' -or $o -eq '--regexp') {
            if ($a + 1 -lt $words.Count) { $marks[$a + 1] = $true }
            $given = $true
            $a++
            continue
        }
        if ($o.StartsWith('-') -or ($program -eq 'findstr' -and $o.StartsWith('/'))) { continue }
        if (-not $given) { $marks[$a] = $true }
        break
    }
    return $marks
}

# Every simple command of a command line, nested shells and wrappers read inside, each normalized: its program, its
# line (the program and its words, git's options before the verb taken out), its bare line (the words written outside
# quotes, where a quoted word is no option), its words, its statement, the folder it runs in and its place in the list.
# A PowerShell statement that starts with a quoted string, or assigns one, is an expression: no program, an empty line,
# its words still read as paths.
$wrappers = @('timeout', 'time', 'nice', 'nohup', 'command', 'builtin', 'env', 'exec', 'sudo', 'xargs', 'call')
$wrapperScripts = @('native.ps1')
$shellPrograms = '^(powershell|pwsh|powershell_ise|cmd|bash|sh|zsh|dash|ksh|wsl|invoke-expression|iex|start-process|saps|start)$'
$searchPrograms = '^(git|select-string|sls|grep|egrep|fgrep|rg|ag|ack|findstr)$'
$found = New-Object System.Collections.Generic.List[object]
$script:calls = 0

function Add-Commands([string]$text, [string]$mode, [int]$depth) {
    if ($depth -gt 4 -or -not $text) { return }
    $script:calls++
    $callId = $script:calls
    foreach ($command in (Split-Line $text $mode)) {
        $all = @($command.Words)
        $k = 0
        $called = $false
        $expression = $false
        while ($k -lt $all.Count) {
            $t = $all[$k].Text
            if ($all[$k].Quoted) {
                if ($mode -eq 'ps' -and -not $called) { $expression = $true }
                break
            }
            if ($t -eq '.' -or $t -eq '&') { $called = $true; $k++; continue }
            if ($t -match '^\[[\w\.]+\]$') { $k++; continue }
            if ($wrappers -contains $t.ToLowerInvariant() -or $wrapperScripts -contains (Get-Leaf $t).ToLowerInvariant()) {
                $k++
                while ($k -lt $all.Count -and $all[$k].Text -match '^(-\S*|\d+[smhd]?|[A-Za-z_]\w*=.*)$') { $k++ }
                $called = $true
                continue
            }
            if ($t -match '^[A-Za-z_][A-Za-z0-9_]*=') { $k++; continue }
            if ($t.StartsWith('$') -and $k + 1 -lt $all.Count -and $all[$k + 1].Text -match '^[-+*/]?=$') { $k += 2; continue }
            break
        }
        if ($k -ge $all.Count) { continue }
        $words = if ($k -eq 0) { $all } else { @(Get-From $all $k) }
        $before = $script:where

        if ($expression) {
            $program = ''
            $rest = $words
        } else {
            $first = Expand-Text $words[0].Text
            $leaf = Get-Leaf $first
            if ($leaf -match '\.ps1$') { $program = $first.Replace('\', '/') -replace '^(\./)+', '' } else { $program = $leaf -replace '\.(exe|cmd|bat|com)$', '' }
            $program = $program.ToLowerInvariant()
            $rest = if ($words.Count -gt 1) { @($words[1..($words.Count - 1)]) } else { @() }
        }
        $texts = New-Object System.Collections.Generic.List[string]
        $bareTexts = New-Object System.Collections.Generic.List[string]
        foreach ($word in $rest) {
            $texts.Add($word.Text)
            if (-not ($word.Quoted -and ($mode -eq 'ps' -or $word.Text -match '\s'))) { $bareTexts.Add($word.Text) }
        }
        $texts = $texts.ToArray()

        # A nested shell: what it runs is read as commands of its own.
        $inner = $null
        $innerMode = 'ps'
        if ($program -notmatch $shellPrograms) {
            # Not a shell: nothing inside to read.
        } elseif ($program -eq 'powershell' -or $program -eq 'pwsh' -or $program -eq 'powershell_ise') {
            for ($a = 0; $a -lt $texts.Count; $a++) {
                $o = $texts[$a]
                if ($o -match '^[-/](c|co|com|comm|comma|comman|command)$') { $inner = @(Get-From $texts ($a + 1)) -join ' '; break }
                if ($o -match '^[-/](e|ec|en|enc|enco|encod|encode|encoded\w*)$') {
                    try { $inner = [Text.Encoding]::Unicode.GetString([Convert]::FromBase64String($texts[$a + 1])) } catch { $inner = $null }
                    break
                }
                if ($o -match '^[-/](f|fi|fil|file)$') {
                    $inner = '& ' + (@(Get-From $texts ($a + 1) | ForEach-Object { "'" + $_.Replace("'", "''") + "'" }) -join ' ')
                    break
                }
                if ($o -match '^[-/](ex|exe|exec|execu\w*|w|wi|win\w*|inputformat|outputformat|if|of|version|v|psconsolefile|configurationname|workingdirectory|wd|settingsfile)$') { $a++; continue }
                if ($o.StartsWith('-')) { continue }
                $inner = @(Get-From $texts $a) -join ' '
                break
            }
        } elseif ($program -eq 'cmd') {
            for ($a = 0; $a -lt $texts.Count; $a++) {
                if ($texts[$a] -match '^//?[ck]$') { $inner = @(Get-From $texts ($a + 1)) -join ' '; $innerMode = 'cmd'; break }
            }
        } elseif ($program -match '^(bash|sh|zsh|dash|ksh)$') {
            for ($a = 0; $a -lt $texts.Count; $a++) {
                if ($texts[$a] -match '^-[a-z]*c[a-z]*$' -and $a + 1 -lt $texts.Count) { $inner = $texts[$a + 1]; $innerMode = 'bash'; break }
            }
            # A heredoc given to a shell is that shell's script.
            if (-not $inner -and $command.Input) { $inner = $command.Input; $innerMode = 'bash' }
        } elseif ($program -eq 'wsl') {
            $a = 0
            while ($a -lt $texts.Count -and $texts[$a].StartsWith('-')) {
                if ($texts[$a] -match '^(-d|--distribution|-u|--user|--cd)$') { $a++ }
                $a++
            }
            $inner = @(Get-From $texts $a) -join ' '
            $innerMode = 'bash'
        } elseif ($program -eq 'invoke-expression' -or $program -eq 'iex') {
            $inner = @($texts | Where-Object { $_ -notmatch '^-command$' }) -join ' '
        } elseif ($program -eq 'start-process' -or $program -eq 'saps' -or $program -eq 'start') {
            $file = $null
            $given = New-Object System.Collections.Generic.List[string]
            for ($a = 0; $a -lt $texts.Count; $a++) {
                $o = $texts[$a]
                if ($o -match '^-(filepath|file|f|path)$') { if ($a + 1 -lt $texts.Count) { $file = $texts[$a + 1] }; $a++; continue }
                if ($o -match '^-(argumentlist|args|a|arguments)$') {
                    $a++
                    while ($a -lt $texts.Count -and -not $texts[$a].StartsWith('-')) { $given.Add($texts[$a]); $a++ }
                    $a--
                    continue
                }
                if ($o -match '^-\w+$') {
                    if ($o -match '^-(workingdirectory|wo|verb|windowstyle|win|redirectstandard\w*|credential|cr)$') { $a++ }
                    continue
                }
                if (-not $file) { $file = $o } else { $given.Add($o) }
            }
            if ($file) { $inner = (@('"' + $file + '"') + $given) -join ' '; $innerMode = 'cmd' }
        }
        if ($inner) { Add-Commands $inner $innerMode ($depth + 1) }

        # git: the options before the verb are taken out (-C names the folder; -c settings are kept, at the end).
        $gitWhere = $before
        $settings = @()
        if ($program -eq 'git') {
            $a = 0
            while ($a -lt $rest.Count) {
                $o = $rest[$a].Text
                if ($o -ceq '-C') {
                    if ($a + 1 -lt $rest.Count) { $gitWhere = Get-FullPath $rest[$a + 1].Text $before }
                    $a += 2
                    continue
                }
                if ($o -ceq '-c' -or $o -eq '--config-env') {
                    if ($a + 1 -lt $rest.Count) { $settings += ('-c ' + $rest[$a + 1].Text) }
                    $a += 2
                    continue
                }
                if ($o -cmatch '^-c(.+)$' -or $o -match '^--config-env=(.+)$') { $settings += ('-c ' + $Matches[1]); $a++; continue }
                if ($o -match '^--(git-dir|work-tree|namespace|super-prefix|exec-path)$') { $a += 2; continue }
                if ($o.StartsWith('-')) { $a++; continue }
                break
            }
            $texts = @(@(Get-From $rest $a) | ForEach-Object { $_.Text }) + $settings
        }

        # cd and Set-Location: the words after this are read from the new folder.
        if ($program -match '^(cd|chdir|set-location|sl|pushd|push-location)$') {
            foreach ($word in $rest) {
                if ($word.Text.StartsWith('-')) { continue }
                $moved = Get-FullPath $word.Text $before
                if ($moved) { $script:where = $moved }
                break
            }
        }

        # Each word once as a path: expanded, with its full path from the folder the command runs in, and its parts; a
        # search's pattern marked as such.
        $marks = if (-not $expression -and $program -match $searchPrograms) { Get-SearchMarks $words $program } else { @{} }
        $infos = New-Object System.Collections.Generic.List[object]
        for ($w = 0; $w -lt $words.Count; $w++) {
            $word = $words[$w]
            $expanded = if ($word.Text.IndexOfAny($expandChars) -lt 0) { $word.Text } else { Expand-Text $word.Text }
            if (-not $expanded.Trim()) { continue }
            $key = $before + '|' + $expanded
            $infos.Add([pscustomobject]@{
                    Text = $expanded
                    Spaced = $expanded -match '\s'
                    Full = if ($fullCache.ContainsKey($key)) { $fullCache[$key] } else { Get-FullPath $expanded $before }
                    Parts = $expanded -split '[\\/]'
                    Redirect = $word.Redirect
                    Pattern = $marks.ContainsKey($w)
                })
        }

        $line = ''
        $bareLine = ''
        if (-not $expression) {
            $line = (@($program) + $texts) -join ' '
            $bareLine = (@($program) + $bareTexts.ToArray()) -join ' '
        }
        $found.Add([pscustomobject]@{
                Program = $program
                Line = $line
                Bare = $bareLine
                Texts = $texts
                Words = $infos.ToArray()
                Statement = "$callId.$($command.Statement)"
                Where = $before
                GitWhere = $gitWhere
                Index = $found.Count
            })
    }
}

# A rule or a path of the table with its places filled in and the slashes made Windows'; nothing when a place is
# not known on this computer.
function Expand-Place([string]$text) {
    foreach ($place in [regex]::Matches($text, '\{(\w+)\}')) {
        $name = $place.Groups[1].Value
        if ($name -eq 'documents' -and -not $places.ContainsKey($name)) { $places[$name] = [Environment]::GetFolderPath('MyDocuments') }
        $value = $places[$name]
        if (-not $value) { return $null }
        $text = $text.Replace($place.Value, $value.TrimEnd('\'))
    }
    return $text.Replace('/', '\')
}

# The rules of a row's path list, filled in: cached by row and list.
$ruleCache = @{}
function Get-Rules($row, [string]$list) {
    $key = "$($row.id)/$list"
    if ($ruleCache.ContainsKey($key)) { return $ruleCache[$key] }
    $rules = New-Object System.Collections.Generic.List[string]
    foreach ($rule in @($row.$list)) {
        if (-not $rule) { continue }
        $text = Expand-Place ([string]$rule)
        if ($text) { $rules.Add($text) }
    }
    $ruleCache[$key] = $rules.ToArray()
    return $ruleCache[$key]
}

# The protected things of a row, named by a full path (a folder rule without its \**), for the name, wildcard and
# reach checks of a byName row; cached by row.
$guardedCache = @{}
function Get-Guarded($row) {
    if ($guardedCache.ContainsKey("$($row.id)")) { return , $guardedCache["$($row.id)"] }
    $guarded = New-Object System.Collections.Generic.List[object]
    foreach ($rule in (Get-Rules $row 'paths')) {
        if ($rule.StartsWith('**')) { continue }
        $folder = $rule.EndsWith('\**')
        $path = if ($folder) { $rule.Substring(0, $rule.Length - 3) } else { $rule }
        $guarded.Add([pscustomobject]@{ Path = $path; Leaf = (Get-Leaf $path); Folder = $folder })
    }
    $guardedCache["$($row.id)"] = $guarded.ToArray()
    return , $guardedCache["$($row.id)"]
}

# Whether a path with a wildcard could name the guarded path (or, for a folder, what lies under it): each of the
# guarded path's parts matches the word's part at the same level.
function Test-Wildcard([string]$full, [string]$guarded, [bool]$folder) {
    $w = $full.Split('\')
    $g = $guarded.TrimEnd('\').Split('\')
    if ($w.Count -lt $g.Count -or (-not $folder -and $w.Count -ne $g.Count)) { return $false }
    for ($p = 0; $p -lt $g.Count; $p++) {
        $like = $false
        try { $like = $g[$p] -like $w[$p] } catch { $like = $g[$p] -eq $w[$p] }
        if (-not $like) { return $false }
    }
    return $true
}

# The folder a word reaches from: its full path up to its first part with a wildcard.
function Get-Root([string]$full) {
    $kept = New-Object System.Collections.Generic.List[string]
    foreach ($part in $full.Split('\')) {
        if ($part.IndexOfAny($wildcards) -ge 0) { break }
        $kept.Add($part)
    }
    if ($kept.Count -eq 0) { return '' }
    if ($kept.Count -eq 1) { return $kept[0] + '\' }
    return $kept -join '\'
}

function Test-Any([string]$line, $patterns) {
    foreach ($pattern in @($patterns)) {
        if ($pattern -and [regex]::IsMatch($line, [string]$pattern, 'IgnoreCase')) { return $true }
    }
    return $false
}

# A byName row's reach (the look at caa14c2f, H1): a command that reads, searches or copies a folder's whole content
# (the row's recursive patterns), or lists a folder into another command of its pipeline (its listers; a command that
# only shapes what is shown, its shapers, does not count), counts when a
# folder it reaches from (each word's root; the folder it runs in when no word is a path) is a protected thing, the
# folder that holds it or a folder above.
function Test-Reach($row) {
    if (-not $row.recursive -and -not $row.listers) { return $false }
    $guarded = Get-Guarded $row
    # Each list as one pattern, so that a command is asked once per list.
    $recursive = '(' + (@($row.recursive | Where-Object { $_ }) -join ')|(') + ')'
    $listers = '(' + (@($row.listers | Where-Object { $_ }) -join ')|(') + ')'
    foreach ($command in $found) {
        if (-not $command.Program) { continue }
        $reaches = $row.recursive -and [regex]::IsMatch($command.Line, $recursive, 'IgnoreCase')
        if (-not $reaches -and $row.listers -and [regex]::IsMatch($command.Line, $listers, 'IgnoreCase')) {
            for ($after = $command.Index + 1; $after -lt $found.Count -and $found[$after].Statement -eq $command.Statement; $after++) {
                if (-not (Test-Any $found[$after].Line $row.shapers)) { $reaches = $true; break }
            }
        }
        if (-not $reaches) { continue }
        $roots = New-Object System.Collections.Generic.List[string]
        $words = @($command.Words)
        for ($w = 1; $w -lt $words.Count; $w++) {
            $info = $words[$w]
            if ($info.Pattern -or $info.Text.StartsWith('-') -or -not $info.Full) { continue }
            $roots.Add((Get-Root $info.Full))
        }
        if ($roots.Count -eq 0) { $roots.Add($command.Where) }
        foreach ($root in $roots) {
            if (-not $root) { continue }
            foreach ($thing in $guarded) {
                if (Test-Under $thing.Path $root.TrimEnd('\')) { return $true }
            }
        }
    }
    return $false
}

function Test-Under([string]$full, [string]$folder) {
    return ($full -eq $folder) -or $full.StartsWith($folder + '\', [StringComparison]::OrdinalIgnoreCase)
}

# One rule against a full path: **\<name pattern> is a name anywhere, <folder>\** is the folder and what is under it,
# ** is every path, anything else is that one path.
function Test-Rule([string]$full, [string]$rule) {
    if ($rule -eq '**') { return $true }
    if ($rule.StartsWith('**\')) { return (Get-Leaf $full) -like $rule.Substring(3) }
    if ($rule.EndsWith('\**')) { return Test-Under $full $rule.Substring(0, $rule.Length - 3) }
    return $full -eq $rule
}

# Whether a rule is a folder that holds the repository (the temporary folder, the profile's AppData): such a rule
# speaks of places outside the repository, and a file of the repository is judged by the other rules alone, also
# where the repository itself lies in such a folder (the push check's clean copy is under the temporary folder).
function Test-AboveRepo([string]$rule) {
    if (-not $rule.EndsWith('\**') -or $rule.StartsWith('**')) { return $false }
    return $repo.StartsWith($rule.Substring(0, $rule.Length - 3) + '\', [StringComparison]::OrdinalIgnoreCase)
}

# A row's path rules as one pattern that every path a rule matches also matches (a folder's start, a name's end, a
# path whole), so that most words are let go at once; cached by row.
$quickCache = @{}
function Get-Quick($row) {
    if ($quickCache.ContainsKey("$($row.id)")) { return $quickCache["$($row.id)"] }
    $parts = New-Object System.Collections.Generic.List[string]
    foreach ($rule in (Get-Rules $row 'paths')) {
        if ($rule -eq '**') { $parts.Add('.'); continue }
        if ($rule.StartsWith('**\')) {
            $name = [regex]::Escape($rule.Substring(3)).Replace('\*', '[^\\]*').Replace('\?', '[^\\]')
            $parts.Add('(^|\\)' + $name + '$')
            continue
        }
        if ($rule.EndsWith('\**')) { $parts.Add('^' + [regex]::Escape($rule.Substring(0, $rule.Length - 3)) + '(\\|$)'); continue }
        $parts.Add('^' + [regex]::Escape($rule) + '$')
    }
    $quick = if ($parts.Count -eq 0) { '(?!)' } else { '(' + ($parts -join ')|(') + ')' }
    $quickCache["$($row.id)"] = $quick
    return $quick
}

# A file in a worktree of this repository ({repo}\.claude\worktrees\<name>\..., where Claude Code makes them) is
# judged as the same file of the repository as well: the rules name the repository's files, and a builder's worktree
# holds a copy of each (met 2026-12-18: a builder edited .github in its worktree, and no row saw it). The answer is
# the place the path would have in the repository; nothing for any other path. A worktree made anywhere else is not
# seen: a stated limit.
function Get-RepoTwin([string]$full) {
    $trees = $repo + '\.claude\worktrees\'
    if (-not $full.StartsWith($trees, [StringComparison]::OrdinalIgnoreCase)) { return $null }
    $cut = $full.IndexOf('\', $trees.Length)
    if ($cut -lt 0) { return $null }
    return $repo + $full.Substring($cut)
}

function Test-RowPath([string]$full, $row) {
    if (-not $full) { return $false }
    if (Test-PathOfRow $full $row) { return $true }
    $twin = Get-RepoTwin $full
    return [bool]($twin -and (Test-PathOfRow $twin $row))
}

function Test-PathOfRow([string]$full, $row) {
    if (-not [regex]::IsMatch($full, (Get-Quick $row), 'IgnoreCase')) { return $false }
    $inRepo = Test-Under $full $repo
    $hits = New-Object System.Collections.Generic.List[string]
    foreach ($rule in (Get-Rules $row 'paths')) {
        if ($inRepo -and (Test-AboveRepo $rule)) { continue }
        if (Test-Rule $full $rule) { $hits.Add($rule) }
    }
    if ($hits.Count -eq 0) { return $false }
    foreach ($rule in (Get-Rules $row 'exceptPaths')) {
        if ($inRepo -and (Test-AboveRepo $rule)) { continue }
        if (-not (Test-Rule $full $rule)) { continue }
        # The narrower place wins: an exception for a folder (the temporary folder) does not cover a guarded folder
        # inside it (the management lists beside the push check's clean copy, which lies under the temporary folder).
        $narrower = $false
        if ($rule.EndsWith('\**') -and -not $rule.StartsWith('**')) {
            $folder = $rule.Substring(0, $rule.Length - 3)
            foreach ($hit in $hits) {
                if ($hit.EndsWith('\**') -and -not $hit.StartsWith('**') -and $hit.StartsWith($folder + '\', [StringComparison]::OrdinalIgnoreCase)) { $narrower = $true; break }
            }
        }
        if (-not $narrower) { return $false }
    }
    return $true
}

# A word of a shell command against a row's path rules: taken as a path from the folder the command runs in; for a
# byName row also by the protected folder's or file's own name among the word's parts, and by a wildcard that could
# name it (a search's pattern is neither). A word with a space in it is prose unless it is that path whole. The
# answer depends on the word and the row alone, so it is kept: a long command names the same words many times.
$wordCache = @{}
function Test-Word($info, $row) {
    $key = "$($row.id)|$($info.Text)|$($info.Full)|$($info.Pattern)"
    if ($wordCache.ContainsKey($key)) { return $wordCache[$key] }
    $answer = Test-WordOnce $info $row
    $wordCache[$key] = $answer
    return $answer
}

function Test-WordOnce($info, $row) {
    if ($row.byName -and -not $info.Spaced -and -not $info.Pattern) {
        $wild = $info.Text.IndexOfAny($wildcards) -ge 0
        foreach ($thing in (Get-Guarded $row)) {
            if ($thing.Folder) {
                if ($info.Parts -contains $thing.Leaf) { return $true }
            } elseif ($info.Parts[-1] -eq $thing.Leaf) {
                return $true
            }
            if ($wild -and $info.Full -and (Test-Wildcard $info.Full $thing.Path $thing.Folder)) { return $true }
        }
    }
    if (-not $info.Full) { return $false }
    if ($info.Spaced) {
        foreach ($rule in (Get-Rules $row 'paths')) {
            if (-not $rule.StartsWith('**') -and (Test-Rule $info.Full $rule)) { return $true }
        }
        return $false
    }
    return Test-RowPath $info.Full $row
}

# Whether the folder's repository has main checked out: its .git (a folder, or a worktree's file) found upward.
function Test-OnMain([string]$where) {
    $folder = $where
    $head = $null
    for ($up = 0; $up -lt 40 -and $folder; $up++) {
        $git = Join-Path $folder '.git'
        if (Test-Path -LiteralPath $git -PathType Container) { $head = Join-Path $git 'HEAD'; break }
        if (Test-Path -LiteralPath $git -PathType Leaf) {
            $pointer = [IO.File]::ReadAllText($git).Trim()
            if ($pointer -match '^gitdir:\s*(.+)$') { $head = Join-Path (Get-FullPath $Matches[1] $folder) 'HEAD' }
            break
        }
        $folder = Split-Path -Parent $folder
    }
    if (-not $head -or -not (Test-Path -LiteralPath $head -PathType Leaf)) { return $false }
    return [IO.File]::ReadAllText($head).Trim() -eq 'ref: refs/heads/main'
}

# Whether a command works in the repository: a word that is a path (a slash, a solution or project file, . or ..)
# under it, or, with no such word, the folder it runs in.
function Test-InRepo($command) {
    $pathy = $false
    foreach ($word in $command.Words) {
        $t = $word.Text
        if ($t.StartsWith('-')) { continue }
        if ($t -match '[\\/]' -or $t -match '\.(sln|slnx|slnf|csproj|proj|ps1)$' -or $t -match '^\.\.?$') {
            $pathy = $true
            if ($word.Full -and (Test-Under $word.Full $repo)) { return $true }
        }
    }
    if ($pathy) { return $false }
    return Test-Under $command.Where $repo
}

# The full path a command names at a place: its own file (program), or the value of an option (--project x or
# --project=x).
function Get-NamedPath($command, [string]$at) {
    $words = @($command.Words)
    if ($words.Count -eq 0) { return $null }
    if ($at -eq 'program') { return $words[0].Full }
    for ($w = 1; $w -lt $words.Count; $w++) {
        $t = $words[$w].Text
        if ($t -eq $at -and $w + 1 -lt $words.Count) { return $words[$w + 1].Full }
        if ($t.StartsWith($at + '=', [StringComparison]::OrdinalIgnoreCase)) { return Get-FullPath $t.Substring($at.Length + 1) $command.Where }
    }
    return $null
}

# Whether the command piped into this one (the one before it in its pipeline) matches a pattern.
function Test-PipedFrom($command, [string]$pattern) {
    $before = $command.Index - 1
    if ($before -lt 0) { return $false }
    $previous = $found[$before]
    return $previous.Statement -eq $command.Statement -and [regex]::IsMatch($previous.Line, $pattern, 'IgnoreCase')
}

# Whether a command names a folder after its verb: ., :/, a word with a wildcard, or a folder that exists (from the
# folder git runs in).
function Test-FolderWord($command) {
    $texts = @($command.Texts)
    for ($a = 1; $a -lt $texts.Count; $a++) {
        $t = $texts[$a]
        if ($t.StartsWith('-')) { continue }
        if ($t -eq '.' -or $t -eq ':/' -or $t.IndexOfAny($wildcards) -ge 0) { return $true }
        $full = Get-FullPath $t $command.GitWhere
        if ($full -and [IO.Directory]::Exists($full)) { return $true }
    }
    return $false
}

# A row's pass for one whole command line (G1: a key's backup piped into the one tool that takes it): one statement
# at the top, no redirection, every command before the last a plain read of a file, the last one the tool, named by
# its full path in this repository (the look at caa14c2f, M9: a script of the same name elsewhere is not the tool).
function Test-Except($row) {
    if (-not $row.exceptPipeInto) { return $false }
    if ("$($row.exceptFor)" -eq 'main' -and $subagent) { return $false }
    $top = @($found | Where-Object { $_.Statement -like '1.*' })
    if ($top.Count -eq 0 -or $found.Count -ne $top.Count) { return $false }
    if (@($top | ForEach-Object { $_.Statement } | Select-Object -Unique).Count -ne 1) { return $false }
    foreach ($command in $top) {
        if (@($command.Words | Where-Object { $_.Redirect }).Count -gt 0) { return $false }
    }
    for ($c = 0; $c -lt $top.Count - 1; $c++) {
        if ($top[$c].Program -notmatch '^(get-content|gc|cat|type)$') { return $false }
    }
    $last = $top[$top.Count - 1]
    foreach ($entry in @($row.exceptPipeInto)) {
        if (-not [regex]::IsMatch($last.Line, [string]$entry.pattern, 'IgnoreCase')) { continue }
        $named = Get-NamedPath $last "$($entry.at)"
        if (-not $named) { continue }
        foreach ($path in @($entry.is)) {
            $wanted = Expand-Place ([string]$path)
            if ($wanted -and $named -eq $wanted) { return $true }
        }
    }
    return $false
}

# The command line a call of the development MCP stands for (docs/axKit/dev-mcp.md DM-4.1, DM-8.1): its tool read from
# docs/axKit/dev-mcp.json as the server reads it; the script, its fixed words, each fill as a quoted placeholder, then
# the client's arguments in the table's order, each value single-quoted; '' for a tool the table does not have.
function Get-McpCommand([string]$server, [string]$name, $arguments) {
    # The table of the main checkout (docs/axKit/dev-mcp.md DM-3.1), never a worktree's copy a contributor can edit.
    $mcpCheckout = $repo
    $mcpGitMark = Join-Path $repo '.git'
    if (Test-Path -LiteralPath $mcpGitMark -PathType Leaf) {
        $mcpGitLine = [string](Get-Content -LiteralPath $mcpGitMark -TotalCount 1)
        if ($mcpGitLine -notmatch '^gitdir:\s*(.+)$') { return '' }
        $mcpGitDir = $Matches[1].Trim()
        if (-not [IO.Path]::IsPathRooted($mcpGitDir)) { $mcpGitDir = Join-Path $repo $mcpGitDir }
        $mcpAt = New-Object IO.DirectoryInfo ([IO.Path]::GetFullPath($mcpGitDir))
        while ($null -ne $mcpAt -and $mcpAt.Name -ne '.git') { $mcpAt = $mcpAt.Parent }
        if ($null -eq $mcpAt -or $null -eq $mcpAt.Parent) { return '' }
        $mcpCheckout = $mcpAt.Parent.FullName
    }
    $tableFile = Join-Path $mcpCheckout 'docs\axKit\dev-mcp.json'
    if (-not (Test-Path -LiteralPath $tableFile -PathType Leaf)) { return '' }
    $mcpTable = $json.DeserializeObject([IO.File]::ReadAllText($tableFile))
    $found = $null
    foreach ($candidate in @($mcpTable['servers'][$server]['tools'])) { if ("$($candidate['name'])" -ceq $name) { $found = $candidate } }
    if ($null -eq $found) { return '' }
    if (-not "$($found['script'])") { return "Write-Output '$name'" }
    $words = New-Object System.Collections.Generic.List[string]
    $words.Add('.\' + ("$($found['script'])" -replace '/', '\'))
    foreach ($word in @($found['fixed'])) { $words.Add("$word") }
    foreach ($fill in @($found['fills'])) { $words.Add("$($fill['parameter'])"); $words.Add("'fill-" + "$($fill['from'])" + "'") }
    foreach ($arg in @($found['args'])) {
        $key = "$($arg['name'])"
        if ($arguments -isnot [Collections.IDictionary] -or $null -eq $arguments[$key]) { continue }
        $value = $arguments[$key]
        if ("$($arg['type'])" -eq 'switch') { if ($value -eq $true) { $words.Add("$($arg['parameter'])") }; continue }
        if ("$($arg['parameter'])") { $words.Add("$($arg['parameter'])") }
        $values = @(@($value) | ForEach-Object { "$_" })
        if ("$($arg['type'])" -eq 'joined') { $values = @($values -join ',') }
        foreach ($one in $values) { $words.Add("'" + $one.Replace("'", "''") + "'") }
    }
    return ($words -join ' ')
}

# The linked worktree that holds a folder: the first folder upward with a .git, when that .git is a file (git's mark of
# a linked worktree); '' when it is a folder (a main checkout) or there is none.
function Get-LinkedWorktree([string]$folder) {
    $at = $folder
    for ($up = 0; $up -lt 40 -and $at; $up++) {
        $mark = Join-Path $at '.git'
        if (Test-Path -LiteralPath $mark -PathType Leaf) { return $at.TrimEnd('\') }
        if (Test-Path -LiteralPath $mark -PathType Container) { return '' }
        $at = Split-Path -Parent $at
    }
    return ''
}

# The main checkout of a linked worktree, from the gitdir its .git file names (<main>\.git\worktrees\<name>); '' when
# that does not read.
function Get-MainOfWorktree([string]$tree) {
    $line = [string](Get-Content -LiteralPath (Join-Path $tree '.git') -TotalCount 1)
    if ($line -notmatch '^gitdir:\s*(.+)$') { return '' }
    $gitDir = $Matches[1].Trim()
    if (-not [IO.Path]::IsPathRooted($gitDir)) { $gitDir = Join-Path $tree $gitDir }
    $at = New-Object IO.DirectoryInfo ([IO.Path]::GetFullPath($gitDir))
    while ($null -ne $at -and $at.Name -ne '.git') { $at = $at.Parent }
    if ($null -eq $at -or $null -eq $at.Parent) { return '' }
    return $at.Parent.FullName.TrimEnd('\')
}

# A contributor's file tool against its bounds (the header): every path the call reaches (the file; for Grep and Glob
# the folder searched and the folder its glob or pattern reaches from) inside the worktree and not its .git, for a
# write; inside the worktree or one of the plan's folders, for a read. No worktree, or a path that does not read, is
# outside.
function Test-ContributorBounds([string]$tree, $plan) {
    if (-not $tree) { return $false }
    $writes = $tool -eq 'Edit' -or $tool -eq 'Write' -or $tool -eq 'NotebookEdit'
    $reached = New-Object System.Collections.Generic.List[string]
    if ($tool -eq 'NotebookEdit') {
        $reached.Add((Get-FullPath "$($toolInput.notebook_path)" $cwd))
    } elseif ($tool -eq 'Grep' -or $tool -eq 'Glob') {
        $searched = Get-FullPath "$($toolInput.path)" $cwd
        if (-not $searched) { $searched = $cwd }
        $reached.Add($searched)
        $named = if ($tool -eq 'Grep') { "$($toolInput.glob)" } else { "$($toolInput.pattern)" }
        if ($named) { $reached.Add((Get-Root (Get-FullPath $named $searched))) }
    } else {
        $reached.Add((Get-FullPath "$($toolInput.file_path)" $cwd))
    }
    foreach ($full in $reached) {
        if (-not $full) { return $false }
        $inside = (Test-Under $full $tree) -and -not (Test-Under $full ($tree + '\.git'))
        if (-not $inside -and -not $writes) {
            foreach ($folder in @($plan)) { if ($folder -and (Test-Under $full $folder)) { $inside = $true } }
        }
        if (-not $inside) { return $false }
    }
    return $true
}

function Test-Row($row) {
    if ($row.anyCall -and @($row.anyCall) -contains $tool) { return $true }
    if ($shell) {
        if (Test-Except $row) { return $false }
        foreach ($entry in @($row.commands)) {
            if (-not $entry) { continue }
            $plain = $entry -is [string]
            $pattern = if ($plain) { $entry } else { [string]$entry.pattern }
            foreach ($command in $found) {
                $line = if (-not $plain -and $entry.bare) { $command.Bare } else { $command.Line }
                if (-not [regex]::IsMatch($line, $pattern, 'IgnoreCase')) { continue }
                if (-not $plain) {
                    if ($entry.onMain -and -not (Test-OnMain $command.GitWhere)) { continue }
                    if ($entry.inRepo -and -not (Test-InRepo $command)) { continue }
                    if ($entry.folderPath -and -not (Test-FolderWord $command)) { continue }
                    if ($entry.unlessAfter -and (Test-PipedFrom $command ([string]$entry.unlessAfter))) { continue }
                }
                return $true
            }
        }
        $how = "$($row.shellPaths)"
        if ($how -eq 'all') {
            foreach ($command in $found) {
                foreach ($word in $command.Words) {
                    $key = "$($row.id)|$($word.Text)|$($word.Full)|$($word.Pattern)"
                    if ($wordCache.ContainsKey($key)) { if ($wordCache[$key]) { return $true } else { continue } }
                    if (Test-Word $word $row) { return $true }
                }
            }
            if ($row.byName -and (Test-Reach $row)) { return $true }
        } elseif ($how -eq 'writes') {
            $writing = @{}
            foreach ($command in $found) {
                foreach ($writer in @($row.writers)) {
                    if ($writer -and [regex]::IsMatch($command.Line, $writer, 'IgnoreCase')) { $writing[$command.Statement] = $true }
                }
            }
            foreach ($command in $found) {
                foreach ($word in $command.Words) {
                    if (($writing.ContainsKey($command.Statement) -or $word.Redirect) -and (Test-Word $word $row)) { return $true }
                }
            }
        }
        return $false
    }

    # The file tools: the path read or written; for Grep and Glob the folder searched (and, for a row that guards
    # what lies beside the repository, a search of a folder above it), the file pattern, the glob.
    if (-not $row.paths) { return $false }
    $targets = New-Object System.Collections.Generic.List[string]
    $roots = New-Object System.Collections.Generic.List[string]
    if ($tool -eq 'Read' -or $tool -eq 'Edit' -or $tool -eq 'Write') {
        $targets.Add((Get-FullPath "$($toolInput.file_path)" $cwd))
    } elseif ($tool -eq 'NotebookEdit') {
        $targets.Add((Get-FullPath "$($toolInput.notebook_path)" $cwd))
    } elseif ($tool -eq 'Grep' -or $tool -eq 'Glob') {
        $root = Get-FullPath "$($toolInput.path)" $cwd
        if (-not $root) { $root = $cwd }
        $roots.Add($root)
        $targets.Add($root)
        if ($tool -eq 'Grep' -and "$($toolInput.glob)") { $targets.Add((Get-FullPath "$($toolInput.glob)" $root)) }
        if ($tool -eq 'Glob' -and "$($toolInput.pattern)") { $targets.Add((Get-FullPath "$($toolInput.pattern)" $root)) }
    }
    foreach ($full in $targets) { if (Test-RowPath $full $row) { return $true } }
    if ($row.searchAbove) {
        foreach ($root in $roots) {
            foreach ($rule in (Get-Rules $row 'paths')) {
                if ($rule.StartsWith('**')) { continue }
                $guarded = if ($rule.EndsWith('\**')) { $rule.Substring(0, $rule.Length - 3) } else { $rule }
                if ($guarded.StartsWith($root.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) { return $true }
            }
        }
    }
    return $false
}

try {
    # JSON is read with the framework's own reader, into dictionaries and arrays: ConvertFrom-Json makes an object of
    # every member and took a third of the call's time for the table (2026-12-03, measured).
    [void][Reflection.Assembly]::Load('System.Web.Extensions, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35')
    $json = New-Object System.Web.Script.Serialization.JavaScriptSerializer
    $json.MaxJsonLength = [int]::MaxValue
    $reader = New-Object System.IO.StreamReader([Console]::OpenStandardInput(), (New-Object System.Text.UTF8Encoding $false))
    $call = $json.DeserializeObject($reader.ReadToEnd())
    if ($call -isnot [Collections.IDictionary] -or -not $call['tool_name']) { exit 0 }
    $tool = [string]$call.tool_name
    $toolInput = $call.tool_input
    $subagent = "$($call.agent_id)".Trim() -ne ''
    $agentType = "$($call.agent_type)".Trim()

    [regex]::CacheSize = 200
    $hooks = [IO.Path]::GetDirectoryName($MyInvocation.MyCommand.Path)
    $repo = [IO.Path]::GetDirectoryName([IO.Path]::GetDirectoryName($hooks))
    # The places the rules name; the Documents folder is asked of Windows only when a rule needs it (it is slow).
    $places = @{
        repo = $repo
        beside = [IO.Path]::GetDirectoryName($repo)
        temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
        appdata = "$env:APPDATA"
        localappdata = "$env:LOCALAPPDATA"
        profile = "$env:USERPROFILE"
    }
    $cwd = Get-FullPath "$($call.cwd)" $repo
    if (-not $cwd) { $cwd = $repo }

    # A contributor (the header): judged as a subagent of its role's type; the places beside are the main checkout's,
    # since the hook of a session started in a worktree runs the worktree's copy, and its plan is beside them.
    $contributor = "$env:AXKIT_CONTRIBUTOR".Trim() -ne ''
    $contributorTree = ''
    $contributorPlan = @()
    if ($contributor) {
        $subagent = $true
        if (-not $agentType) { $agentType = if ("$env:AXDEV_ROLE".Trim() -eq 'writer') { 'writer' } else { 'builder' } }
        $contributorTree = Get-LinkedWorktree $cwd
        $contributorMain = if ($contributorTree) { Get-MainOfWorktree $contributorTree } else { '' }
        if ($contributorMain) {
            $places.beside = [IO.Path]::GetDirectoryName($contributorMain)
            $contributorPlan = @((Join-Path $places.beside 'axkit-management\priorities'), (Join-Path $places.beside 'axkit-management\builds'))
        }
    }

    # The table: one that does not read lets the call pass, so that a damaged table never locks a session out, and
    # says so (the look at caa14c2f, M1: it passed silently).
    $table = $null
    try {
        $table = $json.DeserializeObject([IO.File]::ReadAllText((Join-Path $hooks 'claude-guard.json')))
    } catch {
        $table = $null
    }
    if ($table -isnot [Collections.IDictionary] -or $table['rows'] -isnot [object[]] -or @($table['rows']).Count -eq 0) {
        [Console]::Error.WriteLine("axKit's guard: the table tools\hooks\claude-guard.json does not read: this call passes unchecked.")
        exit 0
    }

    # A shell command: Monitor's is run by the same shell as Bash's. One longer than the table's number is not read; a
    # PowerShell here-string's body is not counted, since it is read as one word at once (a commit's long message).
    # A tool of the development MCP's servers is judged as the command line it stands for (docs/axKit/dev-mcp.md
    # DM-8.1), so that every row that holds its script by hand holds it through the server; a tool the table does not
    # have is refused, since its server would not run it either.
    if ($tool -match '^mcp__(axdev|axcoord)__(\w+)$') {
        $mcpServer = if ($Matches[1] -eq 'axdev') { 'dev' } else { 'coordinator' }
        $mcpName = $Matches[2]
        $mcpLine = Get-McpCommand $mcpServer $mcpName $toolInput
        if (-not $mcpLine) {
            $hits.Add([pscustomobject]@{ Refuse = $true; Said = "axKit's guard: $tool is not a tool of docs/axKit/dev-mcp.json, so its server would not run it either." })
            Exit-Verdict
        }
        $tool = 'PowerShell'
        $toolInput = @{ command = $mcpLine }
    }
    $shell = $tool -eq 'Bash' -or $tool -eq 'PowerShell' -or $tool -eq 'Monitor'
    $script:where = $cwd
    if ($shell) {
        $text = "$($toolInput.command)"
        $longest = 0
        if ($table['longestCommand'] -is [int]) { $longest = $table['longestCommand'] }
        $counted = $text.Length
        if ($tool -eq 'PowerShell' -and $counted -gt $longest) { $counted = [regex]::Replace($text, "(?s)@(['""])[ \t]*\r?\n.*?\r?\n\1@", '@@').Length }
        if ($longest -gt 0 -and $counted -gt $longest) {
            [Console]::Error.WriteLine("axKit's guard: a command longer than $longest characters is not read: put it in a script file under %TEMP%\axkit-work and run the file.")
            exit 2
        }
        $mode = if ($tool -eq 'PowerShell') { 'ps' } else { 'bash' }
        Add-Commands $text $mode 0
    }

    if ($contributor -and @('Read', 'Edit', 'Write', 'NotebookEdit', 'Grep', 'Glob') -contains $tool -and -not (Test-ContributorBounds $contributorTree $contributorPlan)) {
        $boundSaid = if ($tool -eq 'Read' -or $tool -eq 'Grep' -or $tool -eq 'Glob') {
            "axKit's guard (contributor): a contributor reads, searches and lists its own worktree and the plan alone (the folders priorities and builds of the management repository, read-only), and this call reaches outside them; the coordinator's notes, the other worktrees, the main checkout and the work folder stay closed, and the brief comes through the development server's read_brief (docs/axKit/working-process.md section 3)."
        } else {
            "axKit's guard (contributor): a contributor writes and edits inside its own worktree alone, never its .git, and this call reaches outside it; what the plan needs goes into the report, for the coordinator (docs/axKit/working-process.md section 3)."
        }
        $hits.Add([pscustomobject]@{ Refuse = $true; Said = $boundSaid })
    }
    foreach ($row in @($table.rows)) {
        try {
            if (@($row.tools) -notcontains $tool) { continue }
            $who = "$($row.who)"
            if ($who -eq 'subagent' -and -not $subagent) { continue }
            if ($who -ne 'everyone' -and $who -ne 'subagent' -and (-not $subagent -or @($who -split '[ ,]+') -notcontains $agentType)) { continue }
            # A row for every subagent may leave out named types (exceptWho), so that a type new or unknown to the
            # table is held, never let through by its absence from a list (the second reading of 2026-12-26).
            if ($subagent -and "$($row.exceptWho)".Trim() -and @("$($row.exceptWho)".Trim() -split '[ ,]+') -contains $agentType) { continue }
            if (-not (Test-Row $row)) { continue }
            $asks = "$($row.decision)" -eq 'ask'
            $said = "axKit's guard ($($row.id)): $($row.sentence)"
            if ($asks -and $subagent) { $said += ' A subagent cannot be asked: stop and ask the coordinator.' }
            $hits.Add([pscustomobject]@{ Refuse = (-not $asks -or $subagent); Said = $said })
        } catch {
            # A row that cannot be evaluated lets the call pass; the rows before and after still count.
        }
    }
} catch {
    # What cannot be read lets the call pass; a row that matched before the fault still counts.
}
Exit-Verdict
