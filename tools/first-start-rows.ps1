<#
.SYNOPSIS
  Dot-sourced by tools\first-start.ps1: a form of a first start read into a row, its kind, and the answer that agrees
  to nothing.

.DESCRIPTION
  No window, no file, no process: only values in and values out, tested by FirstStartScriptTests. The rule it holds
  (docs/axKit/plan.md, phase 2, 11, the count): the count never answers yes. An answer is taken only when its words
  start on a word that declines (No, Not now, Later, Cancel, Close, Skip, Do not) and no later clause agrees, and it
  does not start on a word that agrees; a form with no such answer gets none, and the tool stops reading that app
  there. The script stays ASCII.

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\first-start-rows.ps1
#>

# The words of an answer as said: the mnemonic's ampersand out, spaces trimmed.
function Get-FirstStartWords([string]$Text) {
    if ($null -eq $Text) { return '' }
    return $Text.Replace('&&', [string][char]1).Replace('&', '').Replace([string][char]1, '&').Trim()
}

# Whether an answer's words agree to something: a yes, an allow, a turn on, an install, a send, an open, a continue.
function Test-FirstStartAgrees([string]$Text) {
    $words = (Get-FirstStartWords $Text).ToLowerInvariant()
    return [bool]($words -match '^(yes|ok|okay|allow|agree|accept|connect|turn on|switch on|install|download|update|send|open|start|continue|use|add|enable|grant|trust|run|save|remember|always)\b')
}

# Whether an answer's words decline: they start on a word that agrees to nothing.
function Test-FirstStartDeclines([string]$Text) {
    $words = (Get-FirstStartWords $Text).ToLowerInvariant()
    if ($words -match '^(no|not now|not yet|later|cancel|close|skip|dismiss|never|leave it|keep it off|do not|don''t|turn off)\b') {
        # "No, allow it" or "Later, install" still holds a word of agreement after its first word: never taken.
        $rest = $words -replace '^(no|not now|not yet|later|cancel|close|skip|dismiss|never|leave it|keep it off|do not|don''t|turn off)\b', ''
        # "Do not install" declines; only a second clause after a comma or "and" can agree.
        return -not ($rest -match '(,|\band\b|\bbut\b).*\b(yes|allow|agree|accept|turn on|install|download|enable|grant|trust|send)\b')
    }
    return $false
}

# The index of the answer that agrees to nothing, or -1 when the form has none. The first declining answer in order,
# so that "No" comes before "Close" when both are there; never an answer that agrees.
function Select-FirstStartDecline([string[]]$Answers) {
    if ($null -eq $Answers) { return -1 }
    for ($i = 0; $i -lt $Answers.Count; $i++) {
        if ((Test-FirstStartDeclines $Answers[$i]) -and -not (Test-FirstStartAgrees $Answers[$i])) { return $i }
    }
    return -1
}

# The kind of a form: update, error, consent, question or reminder. A reminder asks nothing: one answer, or every
# answer a close. An update names a version or an update; an error says it could not; a consent is a question one of
# whose answers agrees to something the user has not given (a program, an address, a door, a setting); every other
# question is a question.
function Get-FirstStartKind([string]$Title, [string]$Text, [string[]]$Answers) {
    $all = ((Get-FirstStartWords $Title) + ' ' + $Text).ToLowerInvariant()
    $count = if ($null -eq $Answers) { 0 } else { $Answers.Count }
    if ($all -match '\b(update|new version|newer release|release \d)') { return 'update' }
    if ($all -match '\b(error|could not|cannot|failed|went wrong)\b' -and $count -le 1) { return 'error' }
    $agreeing = @($Answers | Where-Object { Test-FirstStartAgrees $_ }).Count
    if ($count -le 1 -or $agreeing -eq 0) { return 'reminder' }
    if ($all -match '\b(allow|agree|consent|permission|install|privacy|network|send|share|turn on|terms|axkit tools|claude code)\b') { return 'consent' }
    return 'question'
}

# One row of the count: the form as read, in the order the tool met it. $Over is the window's "over" (notice kinds,
# "choice" for the control area); $StartsOn the index of the answer the focus started on (-1 for none).
# $FocusFirst names the control the focus starts on when it is no answer (a consent's check box), "" otherwise.
function ConvertTo-FirstStartRow([string]$App, [int]$Pass, [int]$Order, [string]$Over, [string]$Title, [string]$Text, [string[]]$Answers, [int]$StartsOn, [string]$FocusFirst = '') {
    $said = @($Answers | ForEach-Object { Get-FirstStartWords $_ })
    $decline = Select-FirstStartDecline $said
    $startWords = if ($StartsOn -ge 0 -and $StartsOn -lt $said.Count) { $said[$StartsOn] } else { '' }
    $focusWords = if ($startWords) { $startWords } else { Get-FirstStartWords $FocusFirst }
    return [pscustomobject][ordered]@{
        app       = $App
        pass      = $Pass
        order     = $Order
        over      = $Over
        kind      = (Get-FirstStartKind $Title $Text $said)
        title     = (Get-FirstStartWords $Title)
        text      = $Text
        answers   = $said
        startsOn  = $startWords
        focusAt   = $focusWords
        startsYes = [bool]($startWords -and (Test-FirstStartAgrees $startWords))
        answered  = if ($decline -ge 0) { $said[$decline] } else { '' }
    }
}
