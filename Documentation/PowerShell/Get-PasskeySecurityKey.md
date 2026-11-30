---
external help file: DSInternals.Passkeys.Core.psm1-help.xml
Module Name: DSInternals.Passkeys
online version: https://github.com/MichaelGrafnetter/webauthn-interop/tree/main/Documentation/PowerShell/Get-PasskeySecurityKey.md
schema: 2.0.0
---

# Get-PasskeySecurityKey

## SYNOPSIS
Lists discoverable credentials on the selected authenticator.

## SYNTAX

### NewSession (Default)
```
Get-PasskeySecurityKey [-Pin <SecureString>] [<CommonParameters>]
```

### ExistingSession
```
Get-PasskeySecurityKey [[-Session] <AuthenticatorManagementSession>] [<CommonParameters>]
```

## DESCRIPTION
Returns read-only credential records with the raw credential ID, relying-party ID, user name, and display name. When the authenticator and the Windows build report them, records also carry the user ID, COSE algorithm, large-blob key, and the resident-credential and credential-protection flags; otherwise these are empty.

Listing credentials requires PIN authentication. If the `-Session` parameter is omitted, a session is opened, unlocked through `Unlock-PasskeyAuthenticatorSession`, and closed after the command. An existing session is used as it is and must already be unlocked; the `-Pin` parameter cannot be combined with the `-Session` parameter.

## EXAMPLES

### EXAMPLE 1
```powershell
Get-PasskeySecurityKey
```

Selects a security key, prompts for its PIN, and lists its discoverable credentials.

### EXAMPLE 2
```powershell
Get-PasskeySecurityKey -Session $session
```

Lists the discoverable credentials using an existing, already unlocked session.

## PARAMETERS

### -Pin
The PIN used to unlock the automatically opened session, passed through to Unlock-PasskeyAuthenticatorSession. If omitted, the PIN is requested interactively.

```yaml
Type: SecureString
Parameter Sets: NewSession
Aliases:

Required: False
Position: Named
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Session
An existing, already unlocked authenticator session. If omitted, a session is opened and unlocked automatically and closed after the command.

```yaml
Type: AuthenticatorManagementSession
Parameter Sets: ExistingSession
Aliases:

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

### DSInternals.Win32.WebAuthn.DiscoverableCredentialDetails
## NOTES

## RELATED LINKS

[Get-PasskeyWindowsHello](Get-PasskeyWindowsHello.md)

[Remove-PasskeySecurityKey](Remove-PasskeySecurityKey.md)

[Unlock-PasskeyAuthenticatorSession](Unlock-PasskeyAuthenticatorSession.md)
