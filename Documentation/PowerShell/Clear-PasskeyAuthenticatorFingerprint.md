---
external help file: DSInternals.Passkeys.Core.psm1-help.xml
Module Name: DSInternals.Passkeys
online version: https://github.com/MichaelGrafnetter/webauthn-interop/tree/main/Documentation/PowerShell/Clear-PasskeyAuthenticatorFingerprint.md
schema: 2.0.0
---

# Clear-PasskeyAuthenticatorFingerprint

## SYNOPSIS
Removes all enrolled fingerprints from the selected authenticator.

## SYNTAX

```
Clear-PasskeyAuthenticatorFingerprint [[-Session] <AuthenticatorManagementSession>] [-WhatIf] [-Confirm]
 [<CommonParameters>]
```

## DESCRIPTION
Deletes every fingerprint template on the authenticator; individual fingerprints cannot be removed. This is destructive and requires confirmation unless `-Confirm:$false` is specified. The authenticator usually requires prior PIN authentication (see `Unlock-PasskeyAuthenticatorSession`). `-WhatIf` prevents dispatch to the authenticator.

## EXAMPLES

### EXAMPLE 1
```powershell
Clear-PasskeyAuthenticatorFingerprint -Session $session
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
High-impact confirmation is enabled by default. Authenticate explicitly beforehand if required.

## RELATED LINKS

[Add-PasskeyAuthenticatorFingerprint](Add-PasskeyAuthenticatorFingerprint.md)

[Unlock-PasskeyAuthenticatorSession](Unlock-PasskeyAuthenticatorSession.md)

