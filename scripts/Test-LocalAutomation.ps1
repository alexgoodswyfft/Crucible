# Run from the repository root after building the Release solution.
param([Parameter(Mandatory)][string]$PulumiDirectory)

$ErrorActionPreference = 'Stop'
$null = Get-Command docker -ErrorAction Stop
$dotnet = (Get-Command dotnet -ErrorAction Stop).Source
$PulumiDirectory = (Resolve-Path -LiteralPath $PulumiDirectory).ProviderPath
$pulumi = Join-Path $PulumiDirectory $(if ($IsWindows) { 'pulumi.exe' } else { 'pulumi' })
$cli = 'src/Crucible.Cli/bin/Release/net10.0/Crucible.Cli.dll'
$probe = 'scripts/LocalStackProbe.cs'
$root = [IO.Directory]::CreateTempSubdirectory('crucible-automation-').FullName
$saved = @{}
$versions = @('PATH', 'LOCALAPPDATA', 'XDG_STATE_HOME', 'PULUMI_HOME', 'PULUMI_BACKEND_URL',
    'DOCKER_CONFIG', 'DOCKER_HOST', 'DOCKER_CONTEXT', 'BUILDX_BUILDER', 'PULUMI_ACCESS_TOKEN')
foreach ($name in $versions) {
    $saved[$name] = [Environment]::GetEnvironmentVariable($name)
}

function Invoke-Checked {
    param([string]$Executable, [string[]]$Arguments)
    $result = & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Executable returned exit $LASTEXITCODE"
    }
    $result
}

function Invoke-Probe {
    param([string]$Action, [string]$Workspace, [string]$Service, [string]$File, [string]$ErrorPattern)
    $command = @('run', '--configuration', 'Release', '--no-build', '--file', $probe, '--', $Action, $Workspace, $Service)
    if ($File) {
        $command += $File
    }

    $result = & $dotnet @command 2>&1 | Out-String
    $code = $LASTEXITCODE
    if ($result.Contains($secretValue, [StringComparison]::Ordinal) -or $result.Contains($wrongValue, [StringComparison]::Ordinal) -or $result.Contains($secondValue, [StringComparison]::Ordinal)) {
        throw 'A probe exposed a passphrase.'
    }
    if ($ErrorPattern) {
        if ($code -ne 1 -or $result -notmatch $ErrorPattern) {
            throw "Unexpected probe failure for $ErrorPattern (exit $code): $result"
        }
        Write-Host "$Action/$Service, exit $code, $($result.Trim())"
        return
    }

    if ($code -ne 0) {
        throw "Probe $Action/$Service returned exit ${code}: $($result.Trim())"
    }
    $data = $result | ConvertFrom-Json
    Write-Host "$Action/$Service, exit $code, stack $($data.StackName), backend $($data.BackendPath)"
    $data
}

function Get-Inventory {
    @(
        Invoke-Checked docker @('container', 'ls', '--all', '--no-trunc', '--format', 'container {{.ID}}')
        Invoke-Checked docker @('image', 'ls', '--all', '--no-trunc', '--format', 'image {{.ID}} {{.Repository}}:{{.Tag}}')
        Invoke-Checked docker @('network', 'ls', '--no-trunc', '--format', 'network {{.ID}}')
        Invoke-Checked docker @('volume', 'ls', '--format', 'volume {{.Name}}')
    ) | Sort-Object
}

function Get-Tree {
    param([string]$Directory)
    Get-ChildItem -Force -Recurse -LiteralPath $Directory | ForEach-Object {
        $relative = [IO.Path]::GetRelativePath($Directory, $_.FullName)
        if ($_.PSIsContainer) {
            "dir $relative"
        } else {
            "file $relative $((Get-FileHash -LiteralPath $_.FullName).Hash)"
        }
    } | Sort-Object
}

function Set-StateParent {
    param([string]$Parent)
    if ($IsWindows) { $env:LOCALAPPDATA = $Parent } else { $env:XDG_STATE_HOME = $Parent }
}

function Set-ProtectedSecret {
    param([string]$File, [string]$Value)
    [IO.File]::WriteAllText($File, $Value)
    if ($IsWindows) {
        $acl = Get-Acl -LiteralPath $File
        $acl.SetAccessRuleProtection($true, $false)
        $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User
        $acl.SetAccessRule([Security.AccessControl.FileSystemAccessRule]::new($sid, 'FullControl', 'Allow'))
        Set-Acl -LiteralPath $File -AclObject $acl
    } else {
        [IO.File]::SetUnixFileMode($File, [IO.UnixFileMode]::UserRead -bor [IO.UnixFileMode]::UserWrite)
    }
}

try {
    $env:PULUMI_ACCESS_TOKEN = $null
    if ($IsMacOS) { throw 'The isolated state-home override in this harness is supported on Windows and Linux.' }
    $context = Invoke-Checked docker @('context', 'show')
    $endpoint = Invoke-Checked docker @('context', 'inspect', '--format', '{{.Endpoints.docker.Host}}', '--', $context)
    if (($IsWindows -and !$endpoint.StartsWith('npipe:////./pipe/')) -or
        (!$IsWindows -and !$endpoint.StartsWith('unix:///'))) {
        throw 'Select an existing local Docker context before running the inventory.'
    }

    $beforeDocker = @(Get-Inventory)
    $beforeDocker | ForEach-Object { Write-Host "Initial $_" }
    $beforeBuildx = Invoke-Checked docker @('buildx', 'version')
    $beforeVersion = Invoke-Checked docker @('version', '--format', '{{.Client.Version}} {{.Server.Version}}')
    $daemon = Invoke-Checked docker @('info', '--format', '{{.ID}}')
    Write-Host "Docker $beforeVersion, $beforeBuildx, engine $daemon"
    Write-Host "Pulumi $(Invoke-Checked $pulumi @('version'))"
    Invoke-Checked $dotnet @('build', $probe, '--configuration', 'Release') | Out-Null

    $env:PATH = "$PulumiDirectory$([IO.Path]::PathSeparator)$($saved.PATH)"
    $workspaces = [IO.Directory]::CreateDirectory((Join-Path $root 'workspaces')).FullName
    $caseSensitive = !$IsWindows
    if ($IsWindows) {
        $null = & fsutil file SetCaseSensitiveInfo $workspaces enable 2>&1
        $caseSensitive = $LASTEXITCODE -eq 0
    }
    $firstName = 'One'
    $secondName = if ($caseSensitive) { 'one' } else { 'two' }
    Write-Host "Case-sensitive root fixture enabled: $caseSensitive"
    $one = [IO.Directory]::CreateDirectory((Join-Path $workspaces $firstName)).FullName
    $two = [IO.Directory]::CreateDirectory((Join-Path $workspaces $secondName)).FullName
    $state = [IO.Directory]::CreateDirectory((Join-Path $root 'state')).FullName
    $stateRoot = Join-Path $state $(if ($IsWindows) { 'Crucible' } else { 'crucible' })
    Set-StateParent $state
    foreach ($workspace in @($one, $two)) {
        Invoke-Checked $dotnet @($cli, 'init', $workspace) | Out-Null
        Invoke-Checked $dotnet @($cli, 'service', 'create', 'api', '--template', 'aspnet-api', '--workspace', $workspace) | Out-Null
    }
    Invoke-Checked $dotnet @($cli, 'service', 'create', 'other', '--template', 'aspnet-api', '--workspace', $one) | Out-Null
    if ($IsWindows) {
        Invoke-Checked $dotnet @($cli, 'service', 'create', 'native', '--template', 'aspnet-api', '--workspace', $two) | Out-Null
    }
    $beforeOne = @(Get-Tree $one)
    $beforeTwo = @(Get-Tree $two)
    $secret = Join-Path $root protected.txt
    $wrong = Join-Path $root other-passphrase.txt
    $secondFile = Join-Path $root second-passphrase.txt
    $secretValue = [guid]::NewGuid().ToString('N')
    $wrongValue = [guid]::NewGuid().ToString('N')
    $secondValue = [guid]::NewGuid().ToString('N')
    Set-ProtectedSecret $secret $secretValue
    Set-ProtectedSecret $wrong $wrongValue
    Set-ProtectedSecret $secondFile $secondValue

    Set-StateParent $one
    Invoke-Probe create $one api $secret 'inside the workspace'
    if (((Get-Tree $one) -join "`n") -cne ($beforeOne -join "`n")) { throw 'Inside-workspace rejection wrote files.' }
    $alias = Join-Path $root alias
    $aliasType = if ($IsWindows) { 'Junction' } else { 'SymbolicLink' }
    $null = New-Item -ItemType $aliasType -Path $alias -Target $one
    try {
        Set-StateParent $alias
        Invoke-Probe create $one api $secret 'inside the workspace'
        if (((Get-Tree $one) -join "`n") -cne ($beforeOne -join "`n")) { throw 'An aliased state root wrote to the workspace.' }
    } finally {
        [IO.Directory]::Delete($alias)
    }
    Set-StateParent $state
    Invoke-Probe reopen $one api $secret 'No existing stack'
    $env:PULUMI_BACKEND_URL = "https://$wrongValue.invalid"
    Invoke-Probe create $one api $secret 'Conflicting ambient'
    $env:PULUMI_BACKEND_URL = $null
    if (Test-Path -LiteralPath $stateRoot) { throw 'A rejected operation created state.' }

    $env:PATH = $saved.PATH
    if (!(Get-Command pulumi -ErrorAction SilentlyContinue)) {
        Invoke-Probe create $one api $secret 'required Pulumi CLI 3.282.0 is unavailable'
    }
    $env:PATH = "$PulumiDirectory$([IO.Path]::PathSeparator)$($saved.PATH)"
    Invoke-Probe create $one api (Join-Path $root 'missing-file') 'credential file is missing'
    $single = Invoke-Probe create $one api $secret
    $reopened = Invoke-Probe reopen (Join-Path $one '.') api $secret
    $second = Invoke-Probe create $two api $secondFile
    $third = Invoke-Probe create $one other $wrong
    if ($single.StackName -cne $reopened.StackName -or
        $single.BackendPath -cne $reopened.BackendPath -or
        $single.DockerEngineId -cne $daemon -or
        @(@($single.StackName, $second.StackName, $third.StackName) | Select-Object -Unique).Count -ne 3 -or
        !$single.BackendPath.StartsWith($stateRoot + [IO.Path]::DirectorySeparatorChar)) {
        throw 'Unexpected persisted stack identity or backend.'
    }

    $env:PULUMI_HOME = Join-Path $stateRoot pulumi
    Invoke-Checked $pulumi @('plugin', 'install', 'resource', 'docker', '5.3.0') | Out-Null
    $plugins = Invoke-Checked $pulumi @('plugin', 'ls', '--json') | ConvertFrom-Json
    if (!($plugins | Where-Object { $_.kind -eq 'resource' -and $_.name -eq 'docker' -and $_.version -eq '5.3.0' })) {
        throw 'Docker provider plugin version was not verified.'
    }
    Write-Host 'Docker provider plugin 5.3.0 installed in the owned Pulumi home.'
    $env:PULUMI_HOME = $null

    Invoke-Probe create $one api $secret 'already has local metadata'
    Invoke-Probe reopen $one api $wrong 'backend, stack metadata and original passphrase'
    Invoke-Probe reopen $one api (Join-Path $root 'missing-file') 'credential file is missing'
    $engineFile = Join-Path (Split-Path $single.BackendPath -Parent) 'docker-engine'
    [IO.File]::WriteAllText($engineFile, 'fixture-other-daemon')
    try {
        Invoke-Probe reopen $one api $secret 'differs from the engine recorded'
    } finally {
        [IO.File]::WriteAllText($engineFile, $daemon)
    }

    $metadata = Join-Path $single.BackendPath '.pulumi'
    $foreignMetadata = Join-Path $one 'linked-test-metadata'
    Move-Item -LiteralPath $metadata -Destination $foreignMetadata
    try {
        $null = New-Item -ItemType $aliasType -Path $metadata -Target $foreignMetadata
        $aliasInventory = @(Get-Tree $one)
        Invoke-Probe reopen $one api $secret 'local stack metadata entry is linked'
        if (((Get-Tree $one) -join "`n") -cne ($aliasInventory -join "`n")) { throw 'A linked backend wrote to the workspace.' }
    } finally {
        if (Test-Path -LiteralPath $metadata) { [IO.Directory]::Delete($metadata) }
        Move-Item -LiteralPath $foreignMetadata -Destination $metadata
    }

    $selection = Join-Path $stateRoot 'pulumi/workspaces'
    $foreignSelection = Join-Path $one 'linked-test-selection'
    Move-Item -LiteralPath $selection -Destination $foreignSelection
    try {
        $null = New-Item -ItemType $aliasType -Path $selection -Target $foreignSelection
        $aliasInventory = @(Get-Tree $one)
        Invoke-Probe reopen $one api $secret 'local stack metadata entry is linked'
        if (((Get-Tree $one) -join "`n") -cne ($aliasInventory -join "`n")) { throw 'A linked Pulumi home wrote to the workspace.' }
    } finally {
        if (Test-Path -LiteralPath $selection) { [IO.Directory]::Delete($selection) }
        Move-Item -LiteralPath $foreignSelection -Destination $selection
    }

    $checkpoint = Join-Path $single.BackendPath ".pulumi/stacks/crucible-local/$($single.StackName).json"
    $checkpointHash = (Get-FileHash -LiteralPath $checkpoint).Hash
    Move-Item -LiteralPath $checkpoint -Destination "$checkpoint.saved"
    try {
        Invoke-Probe reopen $one api $secret 'local state or credential file is missing'
        if (Test-Path -LiteralPath $checkpoint) { throw 'Lookup recreated missing state.' }
    } finally {
        Move-Item -LiteralPath "$checkpoint.saved" -Destination $checkpoint
    }

    $fixture = [IO.Directory]::CreateDirectory((Join-Path $root 'docker-config')).FullName
    $env:DOCKER_CONFIG = $fixture
    Invoke-Checked docker @('context', 'create', 'crucible-test-remote', '--docker', 'host=ssh://example.invalid') | Out-Null
    $env:DOCKER_CONTEXT = 'crucible-test-remote'
    Invoke-Probe reopen $one api $secret 'does not use a local Unix socket or Windows named pipe'
    $env:DOCKER_CONTEXT = $null
    $buildx = [IO.Directory]::CreateDirectory((Join-Path $fixture 'buildx')).FullName
    $defaultEndpoint = Invoke-Checked docker @('context', 'inspect', '--format', '{{.Endpoints.docker.Host}}', '--', 'default')
    $currentBuilder = @{ Key = $defaultEndpoint; Name = 'remote-fixture'; Global = $false } | ConvertTo-Json -Compress
    $builderSelection = Join-Path $buildx 'current'
    [IO.File]::WriteAllText($builderSelection, $currentBuilder)
    Invoke-Probe reopen $one api $secret 'custom Docker builder is selected'
    Remove-Item -LiteralPath $builderSelection
    $defaults = [IO.Directory]::CreateDirectory((Join-Path $buildx 'defaults')).FullName
    $key = [Convert]::ToHexStringLower([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($defaultEndpoint))).Substring(0, 20)
    [IO.File]::WriteAllText((Join-Path $defaults $key), 'remote-fixture')
    Invoke-Probe reopen $one api $secret 'custom Docker builder is configured'
    $env:DOCKER_CONFIG = $saved.DOCKER_CONFIG
    $env:DOCKER_CONTEXT = $saved.DOCKER_CONTEXT
    $env:BUILDX_BUILDER = 'remote-fixture'
    Invoke-Probe reopen $one api $secret 'Unsupported Docker target override'
    $env:BUILDX_BUILDER = $null

    if ($IsWindows) {
        $identity = $two + [char]0 + 'native'
        $hash = [Convert]::ToHexStringLower([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($identity)))
        $nativeTarget = "Crucible/svc-$hash"
        try {
            $native = Invoke-Probe create $two native
            $nativeReopen = Invoke-Probe reopen $two native
            if ("Crucible/$($native.StackName)" -cne $nativeTarget -or $nativeReopen.StackName -cne $native.StackName) {
                throw 'Unexpected native credential target.'
            }
        } finally {
            Invoke-Checked cmdkey @("/delete:$nativeTarget") | Out-Null
            Write-Host 'Removed the owned Windows Credential Manager entry.'
        }
    }

    $inaccessible = [IO.Directory]::CreateDirectory((Join-Path $root inaccessible)).FullName
    [IO.File]::WriteAllText((Join-Path $inaccessible (Split-Path $stateRoot -Leaf)), 'directory collision')
    Set-StateParent $inaccessible
    Invoke-Probe reopen $one api $secret 'required local directory is occupied'
    if ($IsWindows) {
        $deniedParent = [IO.Directory]::CreateDirectory((Join-Path $root 'denied-state')).FullName
        $originalAcl = Get-Acl -LiteralPath $deniedParent
        $deniedAcl = Get-Acl -LiteralPath $deniedParent
        $user = [Security.Principal.WindowsIdentity]::GetCurrent().User
        $deniedAcl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($user, 'CreateDirectories,CreateFiles', 'Deny'))
        Set-Acl -LiteralPath $deniedParent -AclObject $deniedAcl
        try {
            Set-StateParent $deniedParent
            Invoke-Probe create $one api $secret 'inaccessible, unsupported, or already in use'
        } finally {
            Set-Acl -LiteralPath $deniedParent -AclObject $originalAcl
        }
    }
    Set-StateParent $state
    if (((Get-Tree $one) -join "`n") -cne ($beforeOne -join "`n") -or ((Get-Tree $two) -join "`n") -cne ($beforeTwo -join "`n")) {
        throw 'The workspace inventory changed during stack operations.'
    }

    $moved = Join-Path $root moved
    Move-Item -LiteralPath $one -Destination $moved
    Invoke-Probe reopen $moved api $secret 'No existing stack'
    if ((Get-FileHash -LiteralPath $checkpoint).Hash -cne $checkpointHash) { throw 'The stack checkpoint changed after a failed lookup.' }
    if (((Get-Tree $moved) -join "`n") -cne ($beforeOne -join "`n")) { throw 'Moving or looking up the workspace changed its inventory.' }

    Get-ChildItem -Force -Recurse -LiteralPath $stateRoot -File |
        Where-Object { $_.FullName -notlike "$stateRoot*plugins*" } |
        ForEach-Object {
            $content = [IO.File]::ReadAllText($_.FullName)
            if ($content.Contains($secretValue, [StringComparison]::Ordinal) -or
                $content.Contains($wrongValue, [StringComparison]::Ordinal) -or
                $content.Contains($secondValue, [StringComparison]::Ordinal)) {
                throw 'Private state contained a plaintext passphrase.'
            }
            Write-Host "Persisted $([IO.Path]::GetRelativePath($stateRoot, $_.FullName))"
        }
    if ((@(Get-Inventory) -join "`n") -cne ($beforeDocker -join "`n")) { throw 'Docker inventory changed.' }
    Write-Host 'Final Docker IDs and tags match the initial inventory.'

    $env:PATH = if ($IsWindows) { Split-Path $dotnet -Parent } else { Join-Path $root 'no-tools' }
    if (Get-Command docker,pulumi -ErrorAction SilentlyContinue) { throw 'Provisioning tools are still on the test PATH.' }
    Invoke-Probe reopen $moved api $secret 'No existing stack'
    Invoke-Probe reopen $two api $secret 'required docker executable is unavailable'
    Invoke-Checked $dotnet @('test', '--solution', 'Crucible.slnx', '--configuration', 'Release', '--no-build',
        '--filter-class', 'Crucible.Core.Tests.GoldenPathTests', '--minimum-expected-tests', '1')
} finally {
    foreach ($name in $versions) {
        [Environment]::SetEnvironmentVariable($name, $saved[$name])
    }
    $resolved = (Resolve-Path -LiteralPath $root).ProviderPath
    $temporary = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
    if (!$resolved.StartsWith($temporary, [StringComparison]::OrdinalIgnoreCase) -or
        !([IO.Path]::GetFileName($resolved).StartsWith('crucible-automation-', [StringComparison]::Ordinal))) {
        throw 'Refusing cleanup outside the owned temporary root.'
    }
    Remove-Item -LiteralPath $resolved -Recurse -Force
    if (Test-Path -LiteralPath $root) { throw 'Owned test files remain.' }
    Write-Host 'Removed the owned test root.'
}
