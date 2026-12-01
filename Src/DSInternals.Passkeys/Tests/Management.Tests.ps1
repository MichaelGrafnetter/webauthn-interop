<#
.SYNOPSIS
    Offline Pester coverage for authenticator management cmdlets.
.PARAMETER ModulePath
    Path to the compiled module directory.
.PARAMETER Configuration
    The build configuration of the module being tested.
#>

#Requires -Version 5.1
#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '5.0' }

param(
    [Parameter(Mandatory = $false)]
    [ValidateNotNullOrEmpty()]
    [string] $ModulePath,

    [Parameter(Mandatory = $false)]
    [ValidateNotNullOrEmpty()]
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release'
)

if ([string]::IsNullOrWhiteSpace($ModulePath)) {
    $ModulePath = Join-Path -Path $PSScriptRoot -ChildPath "..\..\..\Build\bin\PSModule\$Configuration\DSInternals.Passkeys" -Resolve -ErrorAction Stop
}

Import-Module -Name $ModulePath -Force -ErrorAction Stop

Describe 'Automatic authenticator management sessions' {
    InModuleScope 'DSInternals.Passkeys.Core' {
        BeforeAll {
            $script:pin = ConvertTo-SecureString 'offline-test-pin' -AsPlainText -Force
            $script:operations = @(
                @{ Name = 'Unlock-PasskeyAuthenticatorSession'; Parameters = @{ Pin = $script:pin; Confirm = $false } },
                @{ Name = 'Get-PasskeyAuthenticatorCapabilities'; Parameters = @{} },
                @{ Name = 'Get-PasskeyAuthenticatorPinPolicy'; Parameters = @{} },
                # The PIN belongs to the parameter set without a session, so it is only passed when the session is owned.
                @{ Name = 'Get-PasskeySecurityKey'; Parameters = @{}; OwnedParameters = @{ Pin = $script:pin } },
                @{ Name = 'Remove-PasskeySecurityKey'; Parameters = @{ CredentialId = [byte[]]@(1); Confirm = $false } },
                @{ Name = 'Set-PasskeyAuthenticatorPin'; Parameters = @{ NewPin = $script:pin; Confirm = $false } },
                @{ Name = 'Set-PasskeyAuthenticatorPinPolicy'; Parameters = @{ MinimumPinLength = 8; Confirm = $false } },
                @{ Name = 'Set-PasskeyAuthenticatorConfiguration'; Parameters = @{ AlwaysUv = $true; Confirm = $false } },
                @{ Name = 'Get-PasskeyAuthenticatorLargeBlob'; Parameters = @{} },
                @{ Name = 'Set-PasskeyAuthenticatorLargeBlob'; Parameters = @{ Data = [byte[]]@(1); Confirm = $false } }
            )
            # Context is a snapshot populated when a session is created, so these two commands have no
            # fail-able session operation to inject after construction.
            $script:failingOperations = $script:operations |
                Where-Object Name -NotIn @('Get-PasskeyAuthenticatorCapabilities', 'Get-PasskeyAuthenticatorPinPolicy')
        }

        AfterAll {
            $script:pin.Dispose()
        }

        BeforeEach {
            $script:session = [System.Runtime.Serialization.FormatterServices]::GetUninitializedObject(
                [DSInternals.Win32.WebAuthn.AuthenticatorManagementSession])
            $script:session | Add-Member -NotePropertyName Fail -NotePropertyValue $false
            $script:session | Add-Member -NotePropertyName Calls -NotePropertyValue 0
            # PIN diagnostics returned by successive AuthenticatePin calls; Unspecified (success) once exhausted.
            $script:session | Add-Member -NotePropertyName PinStatuses -NotePropertyValue @()
            $script:session | Add-Member -NotePropertyName PinAttempts -NotePropertyValue 0
            foreach ($method in @('GetCredentials', 'DeleteCredential', 'GetLargeBlobs', 'SetLargeBlobs')) {
                $script:session | Add-Member -MemberType ScriptMethod -Name $method -Force -Value {
                    $this.Calls++
                    if ($this.Fail) { throw 'Synthetic management failure.' }
                }
            }
            # The context snapshot is now a property; reading it counts as one management call.
            $script:session | Add-Member -MemberType ScriptProperty -Name Context -Force -Value {
                $this.Calls++
                [PSCustomObject]@{
                    PinRetries                       = [uint32] 5
                    MaximumFingerprintCaptureSamples = [uint32] 3
                    PinPolicy                        = $null
                }
            }
            $script:session | Add-Member -MemberType ScriptMethod -Name AuthenticatePin -Force -Value {
                $this.Calls++
                if ($this.Fail) { throw 'Synthetic management failure.' }
                $status = [DSInternals.Win32.WebAuthn.PinAuthenticationStatus]::Unspecified
                if ($this.PinAttempts -lt $this.PinStatuses.Count) { $status = $this.PinStatuses[$this.PinAttempts] }
                $this.PinAttempts++
                [System.ValueTuple]::Create([DSInternals.Win32.WebAuthn.PinAuthenticationStatus] $status, [uint32] 5)
            }
            # Operations that can wait for a touch are started asynchronously and awaited with a progress bar.
            $script:session | Add-Member -MemberType ScriptMethod -Name SetPinAsync -Force -Value {
                $this.Calls++
                if ($this.Fail) { throw 'Synthetic management failure.' }
                [System.Threading.Tasks.Task]::FromResult([DSInternals.Win32.WebAuthn.PinAuthenticationStatus]::Unspecified)
            }
            $script:session | Add-Member -MemberType ScriptMethod -Name ChangePinAsync -Force -Value {
                $this.Calls++
                if ($this.Fail) { throw 'Synthetic management failure.' }
                [System.Threading.Tasks.Task]::FromResult(
                    [System.ValueTuple]::Create([DSInternals.Win32.WebAuthn.PinAuthenticationStatus]::Unspecified, [uint32] 5))
            }
            foreach ($method in @('SetPinPolicyAsync', 'SetAlwaysUvAsync', 'EnableEnterpriseAttestationAsync', 'ResetDeviceAsync')) {
                $script:session | Add-Member -MemberType ScriptMethod -Name $method -Force -Value {
                    $this.Calls++
                    if ($this.Fail) { throw 'Synthetic management failure.' }
                    [System.Threading.Tasks.Task]::CompletedTask
                }
            }
            Mock New-PasskeyAuthenticatorSession { $script:session }
            Mock Remove-PasskeyAuthenticatorSession {}
        }

        It 'makes Session optional on operations but mandatory on Close' {
            foreach ($operation in $script:operations) {
                $attributes = (Get-Command $operation.Name).Parameters['Session'].Attributes |
                    Where-Object { $_ -is [System.Management.Automation.ParameterAttribute] }
                @($attributes | Where-Object Mandatory).Count | Should -Be 0
            }
            (Get-Command Remove-PasskeyAuthenticatorSession).Parameters['Session'].Attributes |
                Where-Object { $_ -is [System.Management.Automation.ParameterAttribute] -and $_.Mandatory } |
                Should -Not -BeNullOrEmpty
        }

        It 'opens and closes one owned session per operation' {
            foreach ($operation in $script:operations) {
                $parameters = $operation.Parameters
                $owned = if ($operation.ContainsKey('OwnedParameters')) { $operation.OwnedParameters } else { @{} }
                $null = & $operation.Name @parameters @owned
            }
            Should -Invoke New-PasskeyAuthenticatorSession -Times 10 -Exactly
            # Unlock hands the session it opened to the caller instead of closing it.
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 9 -Exactly
            # Get-PasskeySecurityKey authenticates before it lists the credentials.
            $script:session.Calls | Should -Be 11
        }

        It 'returns the unlocked session when Unlock opened it' {
            $returned = Unlock-PasskeyAuthenticatorSession -Pin $script:pin
            [object]::ReferenceEquals($returned, $script:session) | Should -BeTrue
            Should -Invoke New-PasskeyAuthenticatorSession -Times 1 -Exactly
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 0 -Exactly
        }

        It 'returns nothing when Unlock is given an existing session' {
            Unlock-PasskeyAuthenticatorSession -Session $script:session -Pin $script:pin | Should -BeNullOrEmpty
            Should -Invoke New-PasskeyAuthenticatorSession -Times 0 -Exactly
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 0 -Exactly
        }

        It 'closes the session Unlock opened and returns nothing when the PIN is rejected' {
            $script:session.PinStatuses = @([DSInternals.Win32.WebAuthn.PinAuthenticationStatus]::PinVerificationFailed)
            $returned = $null
            { $returned = Unlock-PasskeyAuthenticatorSession -Pin $script:pin } | Should -Throw '*PIN is incorrect*'
            $returned | Should -BeNullOrEmpty
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 1 -Exactly
        }

        It 'does not create or close supplied sessions' {
            foreach ($operation in $script:operations) {
                $parameters = $operation.Parameters
                & $operation.Name -Session $script:session @parameters
            }
            Should -Invoke New-PasskeyAuthenticatorSession -Times 0 -Exactly
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 0 -Exactly
            $script:session.Calls | Should -Be 10
        }

        It 'closes owned sessions when operations fail' {
            $script:session.Fail = $true
            foreach ($operation in $script:failingOperations) {
                $parameters = $operation.Parameters
                $owned = if ($operation.ContainsKey('OwnedParameters')) { $operation.OwnedParameters } else { @{} }
                { & $operation.Name @parameters @owned } | Should -Throw '*Synthetic management failure*'
            }
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 8 -Exactly
        }

        It 'does not close supplied sessions when operations fail' {
            $script:session.Fail = $true
            foreach ($operation in $script:failingOperations) {
                $parameters = $operation.Parameters
                { & $operation.Name -Session $script:session @parameters } | Should -Throw
            }
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 0 -Exactly
        }

        It 'uses one session for all pipeline credentials' {
            $first = [DSInternals.Win32.WebAuthn.DiscoverableCredentialDetails]::new()
            $first.CredentialId = [byte[]]@(1)
            $second = [DSInternals.Win32.WebAuthn.DiscoverableCredentialDetails]::new()
            $second.CredentialId = [byte[]]@(2)
            @($first, $second) | Remove-PasskeySecurityKey -Confirm:$false
            Should -Invoke New-PasskeyAuthenticatorSession -Times 1 -Exactly
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 1 -Exactly
            $script:session.Calls | Should -Be 2
        }

        It 'cleans up owned sessions without performing mutations under WhatIf' {
            foreach ($operation in $script:operations | Where-Object { $_.Parameters.ContainsKey('Confirm') }) {
                $parameters = $operation.Parameters
                & $operation.Name @parameters -WhatIf
            }
            Should -Invoke New-PasskeyAuthenticatorSession -Times 6 -Exactly
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 6 -Exactly
            $script:session.Calls | Should -Be 0
        }

        It 'closes the owned session when downstream stops enumeration' {
            $script:session | Add-Member -MemberType ScriptMethod -Name GetCredentials -Force -Value { 1; 2; 3 }
            Get-PasskeySecurityKey -Pin $script:pin | Select-Object -First 1 | Should -Be 1
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 1 -Exactly
        }

        It 'unlocks the session Get-PasskeySecurityKey opens, prompting for a missing PIN' {
            Mock Read-Host { ConvertTo-SecureString 'offline-test-pin' -AsPlainText -Force }
            Get-PasskeySecurityKey
            Should -Invoke Read-Host -Times 1 -Exactly
            $script:session.PinAttempts | Should -Be 1
            Should -Invoke New-PasskeyAuthenticatorSession -Times 1 -Exactly
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 1 -Exactly
        }

        It 'passes the PIN of Get-PasskeySecurityKey through without prompting' {
            Mock Read-Host { throw 'The PIN must not be requested.' }
            Get-PasskeySecurityKey -Pin $script:pin
            Should -Invoke Read-Host -Times 0 -Exactly
            $script:session.PinAttempts | Should -Be 1
        }

        It 'does not list credentials when the PIN is rejected' {
            $script:session.PinStatuses = @([DSInternals.Win32.WebAuthn.PinAuthenticationStatus]::PinVerificationFailed)
            { Get-PasskeySecurityKey -Pin $script:pin } | Should -Throw '*PIN is incorrect*'
            # Only the authentication attempt reached the authenticator, and the owned session was closed.
            $script:session.Calls | Should -Be 1
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 1 -Exactly
        }

        It 'uses a session supplied to Get-PasskeySecurityKey as it is' {
            Get-PasskeySecurityKey -Session $script:session
            Get-PasskeySecurityKey $script:session
            $script:session.PinAttempts | Should -Be 0
            $script:session.Calls | Should -Be 2
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 0 -Exactly
        }

        It 'keeps the PIN and the session of Get-PasskeySecurityKey in separate parameter sets' {
            $command = Get-Command Get-PasskeySecurityKey
            $command.DefaultParameterSet | Should -Be 'NewSession'
            @($command.Parameters['Pin'].ParameterSets.Keys) | Should -Be @('NewSession')
            @($command.Parameters['Session'].ParameterSets.Keys) | Should -Be @('ExistingSession')
            { Get-PasskeySecurityKey -Session $script:session -Pin $script:pin } | Should -Throw
            $script:session.Calls | Should -Be 0
        }

        It 'does not close a session when creation fails' {
            Mock New-PasskeyAuthenticatorSession { throw 'Synthetic selection failure.' }
            { Get-PasskeyAuthenticatorCapabilities } | Should -Throw '*Synthetic selection failure*'
            Should -Invoke Remove-PasskeyAuthenticatorSession -Times 0 -Exactly
        }

        It 'reports a rejected caller-supplied PIN without prompting' {
            Mock Read-Host { throw 'The PIN must not be requested.' }
            $script:session.PinStatuses = @([DSInternals.Win32.WebAuthn.PinAuthenticationStatus]::PinVerificationFailed)
            { Unlock-PasskeyAuthenticatorSession -Session $script:session -Pin $script:pin } | Should -Throw '*PIN is incorrect*'
            Should -Invoke Read-Host -Times 0 -Exactly
            $script:session.PinAttempts | Should -Be 1
        }

        It 'prompts for a missing PIN until the authenticator accepts it' {
            Mock Read-Host { ConvertTo-SecureString 'offline-test-pin' -AsPlainText -Force }
            Mock Write-Warning {}
            $script:session.PinStatuses = @(
                [DSInternals.Win32.WebAuthn.PinAuthenticationStatus]::PinVerificationFailed,
                [DSInternals.Win32.WebAuthn.PinAuthenticationStatus]::PinVerificationFailed)
            { Unlock-PasskeyAuthenticatorSession -Session $script:session } | Should -Not -Throw
            Should -Invoke Read-Host -Times 3 -Exactly
            Should -Invoke Write-Warning -Times 2 -Exactly
            $script:session.PinAttempts | Should -Be 3
        }

        It 'stops prompting when the authenticator accepts no further attempts' {
            Mock Read-Host { ConvertTo-SecureString 'offline-test-pin' -AsPlainText -Force }
            Mock Write-Warning {}
            $script:session.PinStatuses = @(
                [DSInternals.Win32.WebAuthn.PinAuthenticationStatus]::PinVerificationFailed,
                [DSInternals.Win32.WebAuthn.PinAuthenticationStatus]::PinBlocked)
            { Unlock-PasskeyAuthenticatorSession -Session $script:session } | Should -Throw '*PIN is blocked*'
            Should -Invoke Read-Host -Times 2 -Exactly
            $script:session.PinAttempts | Should -Be 2
        }

        It 'cancels authentication without consuming a retry when no PIN is entered' {
            Mock Read-Host { [System.Security.SecureString]::new() }
            { Unlock-PasskeyAuthenticatorSession -Session $script:session } | Should -Throw '*No PIN was entered*'
            $script:session.PinAttempts | Should -Be 0
        }

        It 'does not prompt for a PIN under WhatIf' {
            Mock Read-Host { throw 'The PIN must not be requested.' }
            { Unlock-PasskeyAuthenticatorSession -Session $script:session -WhatIf } | Should -Not -Throw
            Should -Invoke Read-Host -Times 0 -Exactly
            $script:session.PinAttempts | Should -Be 0
        }

        It 'factory-resets through the touch progress helper' {
            Reset-PasskeyAuthenticator -Session $script:session -Confirm:$false
            $script:session.Calls | Should -Be 1
        }
    }
}

Describe 'Authenticator touch progress' {
    InModuleScope 'DSInternals.Passkeys.Core' {
        BeforeEach {
            Mock Write-Progress {}
        }

        It 'is internal to the module' {
            (Get-Module -Name DSInternals.Passkeys).ExportedCommands.Keys | Should -Not -Contain 'Wait-PasskeyAuthenticatorTouch'
        }

        It 'returns the result of an operation that completes immediately without drawing progress' {
            Wait-PasskeyAuthenticatorTouch -Operation { param($token) [System.Threading.Tasks.Task]::FromResult(42) } |
                Should -Be 42
            Should -Invoke Write-Progress -Times 0 -Exactly
        }

        It 'shows progress while the operation is pending and completes it afterwards' {
            Wait-PasskeyAuthenticatorTouch -Operation { param($token) [System.Threading.Tasks.Task]::Delay(700, $token) } |
                Should -BeNullOrEmpty
            Should -Invoke Write-Progress -ParameterFilter { -not $Completed -and $SecondsRemaining -gt 0 }
            Should -Invoke Write-Progress -Times 1 -Exactly -ParameterFilter { $Completed }
        }

        It 'rethrows the original error of a failed operation' {
            $failed = [System.Threading.Tasks.TaskCompletionSource[int]]::new()
            $failed.SetException([System.InvalidOperationException]::new('Synthetic touch failure.'))
            { Wait-PasskeyAuthenticatorTouch -Operation { param($token) $failed.Task } } |
                Should -Throw -ExceptionType ([System.InvalidOperationException]) -ExpectedMessage '*Synthetic touch failure*'
        }

        It 'cancels the operation and reports a timeout' {
            $script:touchToken = $null
            {
                Wait-PasskeyAuthenticatorTouch -Timeout ([timespan]::FromMilliseconds(600)) -Operation {
                    param($token)
                    $script:touchToken = $token
                    [System.Threading.Tasks.Task]::Delay([timespan]::FromMinutes(5), $token)
                }
            } | Should -Throw -ExceptionType ([System.TimeoutException])
            $script:touchToken.IsCancellationRequested | Should -BeTrue
            Should -Invoke Write-Progress -Times 1 -Exactly -ParameterFilter { $Completed }
        }

        It 'rejects a non-positive timeout' {
            { Wait-PasskeyAuthenticatorTouch -Timeout ([timespan]::Zero) -Operation { param($token) [System.Threading.Tasks.Task]::CompletedTask } } |
                Should -Throw
        }
    }
}

Describe 'Authenticator management PowerShell surface' {
    BeforeAll {
        $module = Get-Module -Name DSInternals.Passkeys
        $managementSessionType = [DSInternals.Win32.WebAuthn.AuthenticatorManagementSession]
        $uninitializedSession = [System.Runtime.Serialization.FormatterServices]::GetUninitializedObject($managementSessionType)
    }

    It 'exports all planned management commands' {
        $expectedCommands = @(
            'New-PasskeyAuthenticatorSession',
            'Remove-PasskeyAuthenticatorSession',
            'Unlock-PasskeyAuthenticatorSession',
            'Get-PasskeySupportedTransport',
            'Get-PasskeyAuthenticatorCapabilities',
            'Get-PasskeyAuthenticatorPinPolicy',
            'Get-PasskeySecurityKey',
            'Remove-PasskeySecurityKey',
            'Set-PasskeyAuthenticatorPin',
            'Set-PasskeyAuthenticatorPinPolicy',
            'Set-PasskeyAuthenticatorConfiguration',
            'Get-PasskeyAuthenticatorLargeBlob',
            'Set-PasskeyAuthenticatorLargeBlob'
        )

        $exportedCommands = @(Get-Command | Select-Object -ExpandProperty Name)
        foreach ($name in $expectedCommands) {
            $exportedCommands | Should -Contain $name
        }
    }

    It 'does not expose an API-version bypass' {
        (Get-Command New-PasskeyAuthenticatorSession).Parameters.ContainsKey('AllowUntestedApiVersion') | Should -BeFalse
        (Get-Command Get-PasskeySupportedTransport).Parameters.ContainsKey('AllowUntestedApiVersion') | Should -BeFalse
    }

    It 'exports the platform authenticator command and its compatibility aliases' {
        (Get-Command Get-PasskeyPlatformAuthenticator).CommandType | Should -Be 'Function'
        foreach ($name in @('Get-PasskeyAuthenticator', 'Get-PasskeyWindowsHelloAuthenticator')) {
            $alias = Get-Command $name
            $alias.CommandType | Should -Be 'Alias'
            $alias.ResolvedCommand.Name | Should -Be 'Get-PasskeyPlatformAuthenticator'
        }
    }

    It 'exports the session commands and their Open/Close aliases' {
        foreach ($pair in @(
            @{ Alias = 'Open-PasskeyAuthenticatorSession'; Command = 'New-PasskeyAuthenticatorSession' },
            @{ Alias = 'Close-PasskeyAuthenticatorSession'; Command = 'Remove-PasskeyAuthenticatorSession' }
        )) {
            (Get-Command $pair.Command).CommandType | Should -Be 'Function'
            $alias = Get-Command $pair.Alias
            $alias.CommandType | Should -Be 'Alias'
            $alias.ResolvedCommand.Name | Should -Be $pair.Command
        }
    }

    It 'uses explicit disposable sessions' {
        [System.IDisposable].IsAssignableFrom($managementSessionType) | Should -BeTrue
        (Get-Command Remove-PasskeyAuthenticatorSession).Parameters['Session'].Attributes |
            Where-Object { $_ -is [System.Management.Automation.ParameterAttribute] -and $_.ValueFromPipeline } |
            Should -Not -BeNullOrEmpty
        (Get-Command Get-PasskeyAuthenticatorCapabilities).Parameters.ContainsKey('Session') | Should -BeTrue
    }

    It 'accepts SecureString PIN inputs without prompt parameters' {
        $pinParameter = (Get-Command Unlock-PasskeyAuthenticatorSession).Parameters['Pin']
        $pinParameter.ParameterType | Should -Be ([System.Security.SecureString])
        # The PIN is optional when unlocking; it is requested interactively if omitted.
        @($pinParameter.Attributes |
            Where-Object { $_ -is [System.Management.Automation.ParameterAttribute] -and $_.Mandatory }).Count | Should -Be 0
        (Get-Command Set-PasskeyAuthenticatorPin).ParameterSets.Name | Should -Contain 'Initial'
        (Get-Command Set-PasskeyAuthenticatorPin).ParameterSets.Name | Should -Contain 'Change'
        (Get-Command Unlock-PasskeyAuthenticatorSession).Parameters.ContainsKey('Credential') | Should -BeFalse
    }

    It 'protects every authenticator mutation with WhatIf before dispatch' {
        $pin = ConvertTo-SecureString 'offline-test-pin' -AsPlainText -Force
        $bytes = [byte[]]@(1, 2, 3)

        { Unlock-PasskeyAuthenticatorSession -Session $uninitializedSession -Pin $pin -WhatIf } | Should -Not -Throw
        { Remove-PasskeySecurityKey -Session $uninitializedSession -CredentialId $bytes -WhatIf } | Should -Not -Throw
        { Set-PasskeyAuthenticatorPin -Session $uninitializedSession -NewPin $pin -WhatIf } | Should -Not -Throw
        { Set-PasskeyAuthenticatorPin -Session $uninitializedSession -CurrentPin $pin -NewPin $pin -WhatIf } | Should -Not -Throw
        { Set-PasskeyAuthenticatorPinPolicy -Session $uninitializedSession -MinimumPinLength 8 -WhatIf } | Should -Not -Throw
        { Set-PasskeyAuthenticatorConfiguration -Session $uninitializedSession -AlwaysUv -WhatIf } | Should -Not -Throw
        { Set-PasskeyAuthenticatorConfiguration -Session $uninitializedSession -EnableEnterpriseAttestation -WhatIf } | Should -Not -Throw
        { Set-PasskeyAuthenticatorLargeBlob -Session $uninitializedSession -Data $bytes -WhatIf } | Should -Not -Throw

        foreach ($name in @(
            'Unlock-PasskeyAuthenticatorSession',
            'Remove-PasskeySecurityKey',
            'Set-PasskeyAuthenticatorPin',
            'Set-PasskeyAuthenticatorPinPolicy',
            'Set-PasskeyAuthenticatorConfiguration',
            'Set-PasskeyAuthenticatorLargeBlob',
            'Add-PasskeyAuthenticatorFingerprint',
            'Clear-PasskeyAuthenticatorFingerprint',
            'Reset-PasskeyAuthenticator'
        )) {
            (Get-Command $name).Parameters['WhatIf'].ParameterType | Should -Be ([switch])
        }
    }

    It 'asks for confirmation by default only before removals and factory reset' {
        # Only ConfirmImpact High prompts with the default $ConfirmPreference.
        $expectedImpact = @{
            'Unlock-PasskeyAuthenticatorSession'    = [System.Management.Automation.ConfirmImpact]::Low
            'Set-PasskeyAuthenticatorPin'           = [System.Management.Automation.ConfirmImpact]::Low
            'Set-PasskeyAuthenticatorPinPolicy'     = [System.Management.Automation.ConfirmImpact]::Medium
            'Set-PasskeyAuthenticatorConfiguration' = [System.Management.Automation.ConfirmImpact]::Medium
            'Add-PasskeyAuthenticatorFingerprint'   = [System.Management.Automation.ConfirmImpact]::Low
            'Remove-PasskeySecurityKey'             = [System.Management.Automation.ConfirmImpact]::High
            'Set-PasskeyAuthenticatorLargeBlob'     = [System.Management.Automation.ConfirmImpact]::Medium
            'Clear-PasskeyAuthenticatorFingerprint' = [System.Management.Automation.ConfirmImpact]::High
            'Reset-PasskeyAuthenticator'            = [System.Management.Automation.ConfirmImpact]::High
        }

        foreach ($name in $expectedImpact.Keys) {
            $binding = (Get-Command $name).ScriptBlock.Attributes |
                Where-Object { $_ -is [System.Management.Automation.CmdletBindingAttribute] }
            $binding.ConfirmImpact | Should -Be $expectedImpact[$name]
        }
    }

    It 'lets callers limit how long selection and reset wait for a touch' {
        foreach ($name in @('New-PasskeyAuthenticatorSession', 'Reset-PasskeyAuthenticator')) {
            (Get-Command $name).Parameters['Timeout'].ParameterType | Should -Be ([timespan])
        }
    }

    It 'preserves a large-blob result as one byte-array object' {
        [byte[]] $data = @(1, 2, 3, 4)
        $result = & $module { param($bytes) Write-PasskeyManagementByteArray -Data $bytes } -bytes $data
        $result.GetType() | Should -Be ([byte[]])
        $result.Length | Should -Be 4
        $result[0] | Should -Be 1
    }

    It 'supports credential-object pipeline input and raw or Base64Url identifiers' {
        $remove = Get-Command Remove-PasskeySecurityKey
        $remove.ParameterSets.Name | Should -Contain 'ByCredentialId'
        $remove.ParameterSets.Name | Should -Contain 'ByCredential'
        $remove.Parameters['CredentialId'].ParameterType | Should -Be ([object])
        $remove.Parameters['InputObject'].ParameterType |
            Should -Be ([DSInternals.Win32.WebAuthn.DiscoverableCredentialDetails])
    }
}
