# Key bindings — mirrors zsh 81-key-bindings

# PSReadLine is already imported by 30-settings.ps1 — check the loaded-module
# list (fast) rather than re-scanning disk with -ListAvailable.
if (Get-Module -Name PSReadLine) {

    # Ctrl+Right / Ctrl+Left word navigation (mirrors ^[[1;5C / ^[[1;5D)
    Set-PSReadLineKeyHandler -Chord Ctrl+RightArrow -Function ForwardWord
    Set-PSReadLineKeyHandler -Chord Ctrl+LeftArrow  -Function BackwardWord

    # History search with Up/Down arrow (mirrors zsh history-search-backward/forward)
    Set-PSReadLineKeyHandler -Key UpArrow   -Function HistorySearchBackward
    Set-PSReadLineKeyHandler -Key DownArrow -Function HistorySearchForward

    # Forward-delete (mirrors zsh's explicit ^[[3~ -> delete-char binding).
    # EditMode Emacs normally leaves this as PSReadLine's own default already,
    # but pin it explicitly so it can't be silently lost to a future rebind.
    Set-PSReadLineKeyHandler -Key Delete -Function DeleteChar

    # Reset any keys that may have been bound by a previous profile version
    Set-PSReadLineKeyHandler -Key Spacebar -ScriptBlock {
        param($key, $arg)
        [Microsoft.PowerShell.PSConsoleReadLine]::Insert(' ')
    }
    Set-PSReadLineKeyHandler -Key Enter -ScriptBlock {
        param($key, $arg)
        [Microsoft.PowerShell.PSConsoleReadLine]::AcceptLine()
    }
    Set-PSReadLineKeyHandler -Key Escape -ScriptBlock {
        param($key, $arg)
        [Microsoft.PowerShell.PSConsoleReadLine]::RevertLine()
    }

    # Ctrl+D: exit when buffer is empty, otherwise delete char (mirrors clever_logout_widget)
    Set-PSReadLineKeyHandler -Chord Ctrl+d -ScriptBlock {
        param($key, $arg)
        $line   = $null
        $cursor = $null
        [Microsoft.PowerShell.PSConsoleReadLine]::GetBufferState([ref]$line, [ref]$cursor)
        if ($line.Length -eq 0) {
            [Microsoft.PowerShell.PSConsoleReadLine]::AcceptLine()
            exit
        } else {
            [Microsoft.PowerShell.PSConsoleReadLine]::DeleteChar()
        }
    }

}
