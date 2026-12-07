<#
  Decides how much of the build/test pipeline to run and sets the RUN_TIER pipeline variable.
    none : nothing to build or test (docs/meta-only change, or required PR label missing)
    docs : build only, no GSA install and no tests
    full : everything
  Only pull request builds are tiered; CI pushes, schedules and manual runs are always 'full'.
#>
param(
  # When set, PR builds only run if the PR carries this GitHub label
  [string]$RequiredLabel = '',
  # Only require the label on PRs into these target branches (empty = all targets)
  [string[]]$LabelRequiredForTargets = @()
)

$noneRules = @(
  '*.md', 'LICENSE', '.gitignore', '.gitattributes', '.pre-commit-config.yaml', '.github/*'
)
$docsRules = @('DocsGeneration/*', 'DocsGeneratorCLI/*', 'DocsGenerationE2ETests/*')

function Test-Match([string]$file, [string[]]$rules) {
  foreach ($rule in $rules) {
    if ($file -like $rule) { return $true }
  }
  return $false
}

function Get-RunTier([string[]]$files) {
  $tier = 'none'
  foreach ($file in $files) {
    $file = $file.Replace('\', '/')
    if (Test-Match $file $noneRules) { continue }
    if (Test-Match $file $docsRules) { $tier = 'docs'; continue }
    return 'full'
  }
  return $tier
}

# Returns $true/$false, or $null when the labels could not be read
function Test-PullRequestLabel([string]$label) {
  $repo = $env:BUILD_REPOSITORY_NAME
  $number = $env:SYSTEM_PULLREQUEST_PULLREQUESTNUMBER
  $uri = "https://api.github.com/repos/$repo/issues/$number/labels"
  try {
    $labels = Invoke-RestMethod -Uri $uri -Headers @{ 'User-Agent' = 'azure-pipelines' } -UseBasicParsing
    return [bool]($labels | Where-Object { $_.name -eq $label })
  } catch {
    return $null
  }
}

function Write-Tier([string]$tier, [string]$reason) {
  Write-Output "RUN_TIER=$tier ($reason)"
  Write-Output "##vso[task.setvariable variable=RUN_TIER]$tier"
}

# Allow dot-sourcing for local testing without side effects
if ($MyInvocation.InvocationName -eq '.') { return }

if ($env:BUILD_REASON -ne 'PullRequest') {
  Write-Tier 'full' "build reason '$env:BUILD_REASON'"
  return
}

$targetBranch = "$env:SYSTEM_PULLREQUEST_TARGETBRANCH" -replace '^refs/heads/', ''
$labelApplies = $LabelRequiredForTargets.Count -eq 0 -or $LabelRequiredForTargets -contains $targetBranch
if ($RequiredLabel -and $labelApplies) {
  $hasLabel = Test-PullRequestLabel $RequiredLabel
  if ($null -eq $hasLabel) {
    Write-Output "##vso[task.logissue type=warning]Could not read PR labels. Running anyway."
  } elseif (-not $hasLabel) {
    Write-Tier 'none' "PR has no '$RequiredLabel' label"
    return
  }
}

# PR builds check out the merge commit; its first parent is the target branch tip
$files = git diff --name-only HEAD^1 HEAD
if ($LASTEXITCODE -ne 0) {
  Write-Tier 'full' 'could not diff against target branch'
  return
}
Write-Output "Changed files:"
$files | ForEach-Object { Write-Output "  $_" }
Write-Tier (Get-RunTier $files) 'changed files'
