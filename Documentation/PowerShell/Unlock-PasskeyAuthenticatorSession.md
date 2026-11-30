---
external help file: DSInternals.Passkeys.Core.psm1-help.xml
Module Name: DSInternals.Passkeys
online version: https://github.com/MichaelGrafnetter/webauthn-interop/tree/main/Documentation/PowerShell/Unlock-PasskeyAuthenticatorSession.md
schema: 2.0.0
---

# Unlock-PasskeyAuthenticatorSession

## SYNOPSIS
Authenticates to the selected authenticator using a PIN.

## SYNTAX

```
Unlock-PasskeyAuthenticatorSession [[-Session] <AuthenticatorManagementSession>] [[-Pin] <SecureString>]
 [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION
Authentication is explicit; other commands never authenticate implicitly. Failed authentication consumes a PIN retry. The command never caches the PIN. `-WhatIf` neither prompts for the PIN nor submits it.

If the `-Session` parameter is omitted, a session is opened automatically and, once unlocked, returned to the caller, who must close it with `Remove-PasskeyAuthenticatorSession`. The session is closed automatically if authentication fails. Nothing is returned when an existing session is supplied.

If the PIN is supplied through the `-Pin` parameter, it is submitted exactly once and a rejected PIN is reported as an error.

If the `-Pin` parameter is omitted, the PIN is requested interactively. After an incorrect PIN, the prompt is repeated for as long as the authenticator accepts further attempts. Enter an empty PIN or press Ctrl+C to stop. Repeated incorrect PINs can temporarily or permanently block the authenticator.

## EXAMPLES

### EXAMPLE 1
```powershell
$session = Unlock-PasskeyAuthenticatorSession
try { Get-PasskeySecurityKey -Session $session } finally { Remove-PasskeyAuthenticatorSession -Session $session }
```

Selects a security key, prompts for its PIN, and returns the unlocked session.

### EXAMPLE 2
```powershell
Unlock-PasskeyAuthenticatorSession -Session $session
```

Prompts for the PIN of an existing session and repeats the prompt after an incorrect PIN.

### EXAMPLE 3
```powershell
Unlock-PasskeyAuthenticatorSession -Session $session -Pin (Read-Host 'PIN' -AsSecureString)
```

Submits a caller-supplied PIN exactly once.

## PARAMETERS

### -Pin
Caller-supplied PIN as a SecureString. If omitted, the PIN is requested interactively.

```yaml
Type: SecureString
Parameter Sets: (All)
Aliases:

Required: False
Position: 2
Default value: None
Accept pipeline input: False
Accept wildcard characters: False
```

### -Session
An existing authenticator session. If omitted, a session is opened automatically and returned after it has been unlocked.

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

### DSInternals.Win32.WebAuthn.AuthenticatorManagementSession
## NOTES

## RELATED LINKS
