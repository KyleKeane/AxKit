<#
.SYNOPSIS
  axKit's guard: Claude Code runs it before every call of its tools Bash, PowerShell, Read, Edit, Write, Grep, Glob and
  Agent (a PreToolUse hook; the entry for .claude/settings.json is tools/hooks/claude-guard-settings.json), and it
  refuses, or asks the maintainer about, the calls that the table beside it, tools/hooks/claude-guard.json, names.

.DESCRIPTION
  The maintainer's ask of 2026-12-03: an agent working in this repository is treated as a possibly careless or
  dangerous actor, and a rule held by care becomes a rule held by a check that refuses. Each row of the table is one
  rule written today, its source named in the row: the private things beside the repository, the raw recordings, the
  files of secrets, packages and installs, git's history and hooks, the release, other people's processes, NVDA and
  live runs, the guards' own files, and what an agent never does. The rows are data, read by this script and by
  GuardTests, which feeds this script every row's examples and thirty everyday commands.

  Claude Code gives the call as JSON on standard input: tool_name, tool_input, cwd, and inside a subagent agent_id and
  agent_type (no agent_id is the main session). The answer, as code.claude.com/docs/en/hooks gives it:
    - nothing and exit code 0: the call runs;
    - one sentence per refusing row on the error output and exit code 2: the call is refused, and the sentences go
      to the assistant (what was refused, why, and the right way);
    - for an asking row in the main session, exit code 0 with permissionDecision "ask" as JSON: the maintainer is
      asked. A subagent is never asked (nobody answers there): it is refused, and told to ask the coordinator.
  Any other exit code is a failure of the hook, which the settings entry's "onFailure": "block" turns into a refusal:
  so this script ends with 0 or 2 alone, and whatever it cannot read (no JSON, a field missing, an unknown tool, a
  row it cannot evaluate) it lets pass, except that a row that matched before the fault still refuses.

  How a shell command is read: it is split into its simple commands on ; | & && || newlines and brackets outside
  quotes; a quoted word or a here-string is one word, never a command; a nested shell (powershell -Command,
  -EncodedCommand or -File, cmd /c, bash -c, wsl, Invoke-Expression, Start-Process) is read inside; the program is
  named without its folder and extension, a script with its folders (tools/commit.ps1), and git without the options
  before its verb (git -C . push is git push, with -c settings kept at the end); cd and Set-Location move the folder
  later words are read from; $env:NAME, %NAME% and ~ are expanded. A path rule is matched on the full path with ..
  resolved; the rows marked byName also on a folder's or a file's name in a word. What it cannot see: a command
  built at run time from pieces, what a script or a program does inside, and files a program reads without naming
  them.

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
function Expand-Text([string]$text) {
    if (-not $text) { return '' }
    if ($text.IndexOfAny([char[]]'$%~') -lt 0) { return $text }
    $fromEnvironment = [System.Text.RegularExpressions.MatchEvaluator] {
        param($found)
        $name = $found.Groups[1].Value
        if ($name -eq 'HOME' -and -not $env:HOME) { $name = 'USERPROFILE' }
        $value = [Environment]::GetEnvironmentVariable($name)
        if ($value) { return $value }
        return $found.Value
    }
    $t = [regex]::Replace($text, '\$\{?env:(\w+)\}?', $fromEnvironment, 'IgnoreCase')
    $t = [regex]::Replace($t, '%(\w+)%', $fromEnvironment)
    $t = [regex]::Replace($t, '\$\{?(HOME|USERPROFILE|TEMP|TMP|APPDATA|LOCALAPPDATA)\}?(?!\w)', $fromEnvironment, 'IgnoreCase')
    if ($t -match '^~([\\/]|$)') { $t = $env:USERPROFILE + $t.Substring(1) }
    return $t
}

# A path as a full path, from the folder it is read in: .. and . resolved, Git Bash's /c/ read as C:\. Never throws.
function Get-FullPath([string]$path, [string]$base) {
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

# The simple commands of a command line, each with its words and the statement it belongs to. The mode is the
# shell's: ps (PowerShell: backtick escapes, '' in single quotes, here-strings), bash (backslash escapes) or cmd
# (^ escapes, double quotes alone). A word written to by a redirection (>, >>) is marked Redirect.
function Split-Line([string]$text, [string]$mode) {
    $commands = New-Object System.Collections.Generic.List[object]
    $words = New-Object System.Collections.Generic.List[object]
    $word = New-Object System.Text.StringBuilder
    $state = @{ InWord = $false; Quoted = $false; Pending = $false; Statement = 0 }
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
        & $endWord
        if ($words.Count -gt 0) {
            $commands.Add([pscustomobject]@{ Words = $words.ToArray(); Statement = $state.Statement })
            $words.Clear()
        }
    }
    $n = $text.Length
    $i = 0
    while ($i -lt $n) {
        $c = $text[$i]
        $next = if ($i + 1 -lt $n) { $text[$i + 1] } else { [char]0 }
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
            & $endWord
            $i++
            continue
        }
        if ($c -eq '>') {
            # A stream's number right before it (2>, *>) is no word of the command.
            if ($state.InWord -and -not $state.Quoted -and $word.ToString() -match '^[1-6*]$') { [void]$word.Clear(); $state.InWord = $false }
            & $endWord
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
        if ($c -eq ';' -or $c -eq '|' -or $c -eq '&' -or $c -eq "`n" -or $c -eq '(' -or $c -eq ')' -or $c -eq '{' -or $c -eq '}' -or ($c -eq '`' -and $mode -eq 'bash')) {
            & $endCommand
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
    & $endCommand
    return , $commands.ToArray()
}

# Every simple command of a command line, nested shells read inside, each normalized: its program, its line (the
# program and its words, git's options before the verb taken out), its words, its statement and the folder it runs in.
$wrappers = @('timeout', 'time', 'nice', 'nohup', 'command', 'builtin', 'env', 'exec', 'sudo', 'xargs', 'call')
$found = New-Object System.Collections.Generic.List[object]
$script:calls = 0

function Add-Commands([string]$text, [string]$mode, [int]$depth) {
    if ($depth -gt 4 -or -not $text) { return }
    $script:calls++
    $callId = $script:calls
    foreach ($command in (Split-Line $text $mode)) {
        $all = @($command.Words)
        $k = 0
        while ($k -lt $all.Count) {
            $t = $all[$k].Text
            if ($all[$k].Quoted) { break }
            if ($t -eq '.' -or $t -eq '&' -or $t -match '^\[[\w\.]+\]$') { $k++; continue }
            if ($wrappers -contains $t.ToLowerInvariant()) {
                $k++
                while ($k -lt $all.Count -and $all[$k].Text -match '^(-\S*|\d+[smhd]?|[A-Za-z_]\w*=.*)$') { $k++ }
                continue
            }
            if ($t -match '^[A-Za-z_][A-Za-z0-9_]*=') { $k++; continue }
            if ($t.StartsWith('$') -and $k + 1 -lt $all.Count -and $all[$k + 1].Text -match '^[-+*/]?=$') { $k += 2; continue }
            break
        }
        if ($k -ge $all.Count) { continue }
        $words = @(Get-From $all $k)
        $before = $script:where

        $first = Expand-Text $words[0].Text
        $leaf = Get-Leaf $first
        if ($leaf -match '\.ps1$') { $program = $first.Replace('\', '/') -replace '^(\./)+', '' } else { $program = $leaf -replace '\.(exe|cmd|bat|com)$', '' }
        $program = $program.ToLowerInvariant()
        $rest = @(Get-From $words 1)
        $texts = @($rest | ForEach-Object { $_.Text })

        # A nested shell: what it runs is read as commands of its own.
        $inner = $null
        $innerMode = 'ps'
        if ($program -eq 'powershell' -or $program -eq 'pwsh' -or $program -eq 'powershell_ise') {
            for ($a = 0; $a -lt $texts.Count; $a++) {
                $o = $texts[$a]
                if ($o -match '^[-/](c|co|com|comm|comma|comman|command)$') { $inner = @(Get-From $texts ($a + 1)) -join ' '; break }
                if ($o -match '^[-/](e|ec|en|enc|enco|encod|encode|encoded\w*)$') {
                    try { $inner = [Text.Encoding]::Unicode.GetString([Convert]::FromBase64String($texts[$a + 1])) } catch { $inner = $null }
                    break
                }
                if ($o -match '^[-/](f|fi|fil|file)$') {
                    $inner = @(Get-From $texts ($a + 1) | ForEach-Object { "'" + $_.Replace("'", "''") + "'" }) -join ' '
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

        # Each word once as a path: expanded, with its full path from the folder the command runs in, and its parts.
        $infos = New-Object System.Collections.Generic.List[object]
        foreach ($word in $words) {
            $expanded = Expand-Text $word.Text
            if (-not $expanded.Trim()) { continue }
            $infos.Add([pscustomobject]@{
                    Text = $expanded
                    Spaced = $expanded -match '\s'
                    Full = Get-FullPath $expanded $before
                    Parts = $expanded -split '[\\/]'
                    Redirect = $word.Redirect
                })
        }

        $found.Add([pscustomobject]@{
                Program = $program
                Line = (@($program) + $texts) -join ' '
                Words = $infos.ToArray()
                Statement = "$callId.$($command.Statement)"
                Where = $before
                GitWhere = $gitWhere
            })
    }
}

# The rules of a row's path list, with the places filled in and the slashes made Windows': cached by row and list.
$ruleCache = @{}
function Get-Rules($row, [string]$list) {
    $key = "$($row.id)/$list"
    if ($ruleCache.ContainsKey($key)) { return $ruleCache[$key] }
    $rules = New-Object System.Collections.Generic.List[string]
    foreach ($rule in @($row.$list)) {
        if (-not $rule) { continue }
        $text = [string]$rule
        $known = $true
        foreach ($place in [regex]::Matches($text, '\{(\w+)\}')) {
            $name = $place.Groups[1].Value
            if ($name -eq 'documents' -and -not $places.ContainsKey($name)) { $places[$name] = [Environment]::GetFolderPath('MyDocuments') }
            $value = $places[$name]
            if (-not $value) { $known = $false; break }
            $text = $text.Replace($place.Value, $value.TrimEnd('\'))
        }
        if ($known) { $rules.Add($text.Replace('/', '\')) }
    }
    $ruleCache[$key] = $rules.ToArray()
    return $ruleCache[$key]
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

function Test-RowPath([string]$full, $row) {
    if (-not $full) { return $false }
    $inRepo = Test-Under $full $repo
    $hit = $false
    foreach ($rule in (Get-Rules $row 'paths')) {
        if ($inRepo -and (Test-AboveRepo $rule)) { continue }
        if (Test-Rule $full $rule) { $hit = $true; break }
    }
    if (-not $hit) { return $false }
    foreach ($rule in (Get-Rules $row 'exceptPaths')) {
        if ($inRepo -and (Test-AboveRepo $rule)) { continue }
        if (Test-Rule $full $rule) { return $false }
    }
    return $true
}

# A word of a shell command against a row's path rules: taken as a path from the folder the command runs in; for a
# byName row also by the protected folder's or file's own name among the word's parts. A word with a space in it is
# prose unless it is that path whole.
function Test-Word($info, $row) {
    if ($row.byName -and -not $info.Spaced) {
        foreach ($rule in (Get-Rules $row 'paths')) {
            if ($rule.StartsWith('**')) { continue }
            if ($rule.EndsWith('\**')) {
                if ($info.Parts -contains (Get-Leaf $rule.Substring(0, $rule.Length - 3))) { return $true }
            } elseif ($info.Parts[-1] -eq (Get-Leaf $rule)) {
                return $true
            }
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

# A row's pass for one whole command line (G1: a key's backup piped into the one tool that takes it): one statement
# at the top, no redirection, every command before the last a plain read of a file, the last one the tool.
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
    foreach ($pattern in @($row.exceptPipeInto)) {
        if ([regex]::IsMatch($top[$top.Count - 1].Line, $pattern, 'IgnoreCase')) { return $true }
    }
    return $false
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
                if (-not [regex]::IsMatch($command.Line, $pattern, 'IgnoreCase')) { continue }
                if (-not $plain -and $entry.onMain -and -not (Test-OnMain $command.GitWhere)) { continue }
                if (-not $plain -and $entry.inRepo -and -not (Test-InRepo $command)) { continue }
                return $true
            }
        }
        $how = "$($row.shellPaths)"
        if ($how -eq 'all') {
            foreach ($command in $found) {
                foreach ($word in $command.Words) { if (Test-Word $word $row) { return $true } }
            }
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
    }
    $cwd = Get-FullPath "$($call.cwd)" $repo
    if (-not $cwd) { $cwd = $repo }
    $table = $json.DeserializeObject([IO.File]::ReadAllText((Join-Path $hooks 'claude-guard.json')))

    $shell = $tool -eq 'Bash' -or $tool -eq 'PowerShell'
    $script:where = $cwd
    if ($shell) {
        $mode = if ($tool -eq 'Bash') { 'bash' } else { 'ps' }
        Add-Commands "$($toolInput.command)" $mode 0
    }

    foreach ($row in @($table.rows)) {
        try {
            if (@($row.tools) -notcontains $tool) { continue }
            $who = "$($row.who)"
            if ($who -eq 'subagent' -and -not $subagent) { continue }
            if ($who -ne 'everyone' -and $who -ne 'subagent' -and (-not $subagent -or @($who -split '[ ,]+') -notcontains $agentType)) { continue }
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
