---
external help file: DSInternals.Passkeys.Core.psm1-help.xml
Module Name: DSInternals.Passkeys
online version: https://github.com/MichaelGrafnetter/webauthn-interop/tree/main/Documentation/PowerShell/Add-PasskeyAuthenticatorFingerprint.md
schema: 2.0.0
---

# Add-PasskeyAuthenticatorFingerprint

## SYNOPSIS
Enrolls a fingerprint on the selected authenticator.

## SYNTAX

```
Add-PasskeyAuthenticatorFingerprint [[-Session] <AuthenticatorManagementSession>] [-Timeout <TimeSpan>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Performs an interactive fingerprint enrollment, capturing samples one at a time until the authenticator reports that enrollment is complete. Touch the fingerprint sensor when prompted; each capture returns quality feedback. The authenticator must support biometric enrollment and usually requires prior PIN authentication (see `Unlock-PasskeyAuthenticatorSession`). If the command is interrupted or fails mid-enrollment, the in-progress enrollment is cancelled. Per-sample feedback appears as progress; the final `FingerprintEnrollmentResult` is returned. `-WhatIf` prevents dispatch to the authenticator.

## EXAMPLES

### EXAMPLE 1
```powershell
Unlock-PasskeyAuthenticatorSession -Session $session -Pin (Read-Host 'PIN' -AsSecureString)
Add-PasskeyAuthenticatorFingerprint -Session $session
```

### EXAMPLE 2
```powershell
Add-PasskeyAuthenticatorFingerprint -Session $session -Timeout ([timespan]::FromSeconds(30))
```

## PARAMETERS

### -Session
An existing authenticator session. If omitted, a session is opened automatically and closed after the command.

```yaml
Type: AuthenticatorManagementSession
Parameter Sets: (All)
Aliases:

Required: False
Position: 1
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Timeout
Per-sample capture timeout. Zero (the default) requests the authenticator's native default. Negative values are rejected.

```yaml
Type: TimeSpan
Parameter Sets: (All)
Aliases:

Required: False
Position: Named
Default value: [timespan]::Zero
Accept pipeline input: False
Accept wildcard characters: False
```

### -Confirm
Prompts you for confirmation before running the cmdlet.

```yaml
Type: SwitchParameter
Parameter Sets: (All)
Aliases: cf

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -WhatIf
Shows what would happen if the cmdlet runs. The cmdlet is not run.

```yaml
Type: SwitchParameter
Parameter Sets: (All)
Aliases: wi

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### CommonParameters
This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable, -InformationAction, -InformationVariable, -OutVariable, -OutBuffer, -PipelineVariable, -Verbose, -WarningAction, and -WarningVariable. For more information, see [about_CommonParameters](http://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

## OUTPUTS

### DSInternals.Win32.WebAuthn.FingerprintEnrollmentResult
## NOTES
A session opened implicitly by this command is not authenticated. Open and unlock a session explicitly when the authenticator requires a PIN for biometric enrollment.

## RELATED LINKS

[Clear-PasskeyAuthenticatorFingerprint](Clear-PasskeyAuthenticatorFingerprint.md)

[Unlock-PasskeyAuthenticatorSession](Unlock-PasskeyAuthenticatorSession.md)

[Get-PasskeyAuthenticatorCapabilities](Get-PasskeyAuthenticatorCapabilities.md)

