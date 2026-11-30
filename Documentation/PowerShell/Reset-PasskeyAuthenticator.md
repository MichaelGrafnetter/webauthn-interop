---
external help file: DSInternals.Passkeys.Core.psm1-help.xml
Module Name: DSInternals.Passkeys
online version: https://github.com/MichaelGrafnetter/webauthn-interop/tree/main/Documentation/PowerShell/Reset-PasskeyAuthenticator.md
schema: 2.0.0
---

# Reset-PasskeyAuthenticator

## SYNOPSIS
Factory-resets the selected authenticator.

## SYNTAX

```
Reset-PasskeyAuthenticator [[-Session] <AuthenticatorManagementSession>] [-Timeout <TimeSpan>] [-WhatIf]
 [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Irreversibly erases all credentials, the PIN, and enrolled biometrics, returning the authenticator to its factory state. Most authenticators only accept a reset shortly after insertion, so you may be prompted to remove and reinsert the device. This is highly destructive and requires confirmation unless `-Confirm:$false` is specified. `-WhatIf` prevents dispatch to the authenticator. A progress bar is displayed while the authenticator waits for the touch that confirms the reset; the reset is canceled when the timeout elapses.

## EXAMPLES

### EXAMPLE 1
```powershell
Reset-PasskeyAuthenticator -Session $session
```

### EXAMPLE 2
```powershell
Reset-PasskeyAuthenticator -Session $session -WhatIf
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
Maximum time to wait for the reset to be confirmed by touching the authenticator. The default is 60 seconds.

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

## NOTES
High-impact confirmation is enabled by default. A reset cannot be undone; every passkey on the authenticator stops working with the relying parties it was registered for.

## RELATED LINKS

[Remove-PasskeySecurityKey](Remove-PasskeySecurityKey.md)

[Clear-PasskeyAuthenticatorFingerprint](Clear-PasskeyAuthenticatorFingerprint.md)

