<#
.SYNOPSIS
The patterns that name a place in src by its type and its member, for the page scripts that name one:
tools\outside-calls.ps1 (a call's place) and tools\security.ps1 (the place of a rule's comment).

.DESCRIPTION
Dot-source it: . (Join-Path $PSScriptRoot 'place-patterns.ps1'). It sets two regular expressions in the caller's
scope and gives one function:

  $declaration      a line that declares a member (a method, a property, a constructor), its name in group 1;
                    never a type, a field kept readonly or const, an event or a delegate.
  $typeDeclaration  a line that declares a class, a record, a struct or an interface, its name in group 1.
  Get-OuterType     the outermost type declared on line $index or above it: the least indented type declaration, so
                    that a nested record declared earlier in the class does not pass for the class.

Both pages name a place alike because both read it with these: before 2026-12-23 security.ps1 kept a copy of the
patterns and of the type's search, with a comment saying so, and no test held the copies equal. The script stays ASCII
(Windows PowerShell 5.1 reads it as ANSI).

.EXAMPLE
  . (Join-Path $PSScriptRoot 'place-patterns.ps1')
  $type = Get-OuterType $lines ($index - 1)

.ROLE
  Group: helper
  For: scripts
  Example: . .\tools\place-patterns.ps1
#>

$declaration = [regex]'^\s*(?:(?:public|private|protected|internal|static|async|override|virtual|sealed|partial|unsafe|extern)\s+)+(?!class\b|record\b|struct\b|interface\b|enum\b|readonly\b|const\b|event\b|delegate\b)[\w<>\[\],.?()\s]*?\b(\w+)\s*(?:\(|=>|\{|$)'
$typeDeclaration = [regex]'^\s*(?:\w+\s+)*(?:class|record|struct|interface)\s+(\w+)'

# The outermost type declared on line $Index or above it; $null when there is none.
function Get-OuterType([string[]]$Lines, [int]$Index) {
    $type = $null
    $typeIndent = [int]::MaxValue
    for ($j = $Index; $j -ge 0; $j--) {
        $t = $typeDeclaration.Match($Lines[$j])
        if ($t.Success) {
            $indent = $Lines[$j].Length - $Lines[$j].TrimStart().Length
            if ($indent -lt $typeIndent) { $type = $t.Groups[1].Value; $typeIndent = $indent }
        }
    }
    return $type
}
