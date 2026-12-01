---
external help file: DSInternals.Passkeys.Core.psm1-help.xml
Module Name: DSInternals.Passkeys
online version: https://github.com/MichaelGrafnetter/webauthn-interop/tree/main/Documentation/PowerShell/New-PasskeyAuthenticatorSession.md
schema: 2.0.0
---

# New-PasskeyAuthenticatorSession

## SYNOPSIS
Selects an authenticator and creates a disposable management session.

## SYNTAX

```
New-PasskeyAuthenticatorSession [[-Transports] <AuthenticatorTransport>] [-Timeout <TimeSpan>]
 [<CommonParameters>]
```

## DESCRIPTION
Selects the authenticator once. A progress bar is displayed while Windows waits for the security key to be connected and touched; the selection is canceled when the timeout elapses. Opening a session does not authenticate or prompt for a PIN. Management requires WebAuthnApi.IsAuthenticatorManagementSupported and uses private Windows APIs which may break after Windows servicing. This command is also available under the `Open-PasskeyAuthenticatorSession` alias.

## EXAMPLES

### EXAMPLE 1
```powershell
$session = New-PasskeyAuthenticatorSession
try { Get-PasskeyAuthenticatorCapabilities -Session $session } finally { Remove-PasskeyAuthenticatorSession $session }
```

## PARAMETERS

### -Timeout
Maximum time to wait for the security key to be selected by touch. The default is 60 seconds.

```yaml
Type: TimeSpan
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: [timespan]::FromSeconds(60)
Accept pipeline input: False
Accept wildcard characters: False
```

### -Transports
Optional transport mask used during selection.

```yaml
Type: AuthenticatorTransport
Parameter Sets: (All)
Aliases:
Accepted values: NoRestrictions, USB, NFC, BLE, Test, Internal, Hybrid, SmartCard

Required: False
Position: 1
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### CommonParameters
This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable, -InformationAction, -InformationVariable, -OutVariable, -OutBuffer, -PipelineVariable, -Verbose, -WarningAction, and -WarningVariable. For more information, see [about_CommonParameters](http://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

## OUTPUTS

### DSInternals.Win32.WebAuthn.AuthenticatorManagementSession
## NOTES

## RELATED LINKS

[Remove-PasskeyAuthenticatorSession](Remove-PasskeyAuthenticatorSession.md)
[Get-PasskeyAuthenticatorCapabilities](Get-PasskeyAuthenticatorCapabilities.md)
