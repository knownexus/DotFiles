using System;
using System.Collections.Generic;
using System.Management.Automation.Subsystem;
using System.Management.Automation.Subsystem.Prediction;
using System.Threading;

public sealed class SignatureHintPredictor : ICommandPredictor
{
    public Guid   Id          { get; } = new Guid("3d5b8f9a-1c2e-4d6f-a7b8-9c0d1e2f3a4b");
    public string Name        => "SignatureHints";
    public string Description => "Inline argument placeholder hints for custom shell functions";
    public Dictionary<string, string>? FunctionsToDefine => null;

    // Every known alias — including no-param ones — so prefix matching works for all of them.
    private static readonly string[] AllCommands = new[]
    {
        // File system
        "ls", "l", "ll", "la", "lla", "cd", "mcd", "tre", "rm", "rmr", "md",
        "touch", "open", "v", "vb", "odx", "odx1", "remspace", "cp", "mv", "copy", "view",
        "..", "...", "....",
        // Navigation
        "cdh", "go-repos", "rp", "rpa", "rpam", "rpn", "rpnm", "rpc", "rpp", "rpm", "rpnc",
        // Search
        "g", "g1", "g2", "rgs", "rgs1", "rgs2", "fch", "fchs", "psgrep", "which",
        // Shell
        "sb", "r", "c", "fr", "path", "brk", "aliases", "gitaliases", "allaliases", "cheat",
        "keys", "keybindings", "doctor",
        "build-predictor", "compreload",
        // SSH
        "ssh", "ssx",
        // Scripts
        "merge-explorer", "grev",
        // Workspace / trash
        "repos-status", "trash-restore", "trash-empty",
        // Git — project
        "make-project",
        // Git — status / info
        "gstat", "g!", "git!", "gbl", "gs", "gits", "gitsn", "gsl",
        "gl", "gitl", "gl2", "gitl2", "gitlg", "gitlg2",
        // Git — staging / committing
        "ga", "gita", "gau", "gitau", "gc", "git-commit", "gitca", "gca",
        "gitcm", "uncommit", "gdf", "gdfs", "gdf1",
        "gres", "gitres", "gress", "gitrmc", "ignoreme", "dontignoreme", "localignore",
        "gar", "gaw", "gaw1",
        // Git — branch / checkout
        "gitb", "gitc", "gitcb", "gitcd", "grh",
        // Git — fetch / pull
        "gitf", "gitpl",
        // Git — push / remote
        "gitcp", "pushdr", "pushdr-f", "gclean", "gpf", "gpfs", "gcl", "gitfp", "gitpf", "gp1",
        "gru", "grpo", "giturl", "gitremote-reset", "remote!",
        // Git — stash
        "gp", "git-stash-pop", "gst", "gstl", "stash", "stashp",
        // Git — rebase
        "gri", "grim", "grsi", "rebaseon", "grof",
        "grd", "grm", "grmi", "gro", "groi", "grod", "gromi",
        "gitra", "gitra2", "gitrc", "groot", "gup",
        // Git — reverted
        "grev-clean", "grev-scan",
        // Git — misc
        "rs", "update", "updated",
        // Git — worktree
        "gws",
        "wt-go", "wt-gof", "wt-list", "wt-feature", "wt-fix", "wt-c", "gitcf",
        "wt-done", "wt-done-f", "wt!", "wt-prune", "wt-setup", "wt-init", "wt-convert", "wt-workspace", "wt-default-base", "fix-fetch-refspecs",
    };

    private static string[]? GetSig(string cmd) => cmd switch
    {
        // ── File system ──────────────────────────────────────────────────────────
        "ls" or "l" or "ll"         => new[] { "[path]", "[-Recurse]", "[-Filter <glob>]" },
        "la" or "lla"               => new[] { "[path]", "[-Recurse]", "[-Filter <glob>]" },
        "cd"                        => new[] { "<path>" },
        "mcd"                       => new[] { "<path>" },
        "tre"                       => new[] { "[path]" },
        "rm"  or "rmr"              => new[] { "<path>" },
        "md"                        => new[] { "<path>" },
        "touch"                     => new[] { "<path>" },
        "open"                      => new[] { "<path>" },
        "v"                         => new[] { "<file>" },
        "odx" or "odx1"             => new[] { "<file>" },
        "remspace"                  => new[] { "<path>" },
        "cp" or "mv"                => new[] { "<path>", "<destination>" },
        "view"                      => new[] { "<file>" },

        // ── Search ───────────────────────────────────────────────────────────────
        "g"   or "g1"  or "g2"      => new[] { "<pattern>", "[path]" },
        "rgs" or "rgs1" or "rgs2"   => new[] { "<pattern>" },
        "fch" or "fchs"             => new[] { "<pattern>" },
        "psgrep"                    => new[] { "<name>" },
        "which"                     => new[] { "<command>" },

        // ── Shell utilities ──────────────────────────────────────────────────────
        "fr"                        => new[] { "<find>", "<replace>", "[path]" },
        "compreload"                => new[] { "<command>" },

        // ── SSH ──────────────────────────────────────────────────────────────────
        "ssh" or "ssx"              => new[] { "<host>", "[args]" },

        // ── Workspace / trash ────────────────────────────────────────────────────
        "gws"                       => new[] { "[status|add|build|test|--demo|--snapshot|--config|--help]" },
        "repos-status"              => new[] { "[root]" },
        "trash-restore"             => new[] { "<name>" },

        // ── Git — project ────────────────────────────────────────────────────────
        "make-project"              => new[] { "<name>", "[-Licence MIT|GPL-2|GPL-3|Apache-2|LGPL-2.1]" },

        // ── Git — status / info ──────────────────────────────────────────────────
        "gbl"                       => new[] { "<file>" },
        "gs"  or "gits"             => new[] { "[commit]" },
        "gitsn"                     => new[] { "[commit]" },
        "gsl"                       => new[] { "[commit]" },
        "gl"  or "gitl"
            or "gl2" or "gitl2"
            or "gitlg" or "gitlg2"  => new[] { "[options]" },

        // ── Git — staging / committing ───────────────────────────────────────────
        "ga"  or "gita"
            or "gau" or "gitau"     => new[] { "<file>" },
        "gc"  or "git-commit"       => new[] { "[-m <message>]" },
        "gitcm"                     => new[] { "<message>" },
        "gdf"                       => new[] { "[commit|file]" },
        "gres" or "gitres"
            or "gress" or "gitrmc"  => new[] { "<file>" },
        "ignoreme"
            or "dontignoreme"       => new[] { "<file>" },
        "localignore"               => new[] { "<pattern> [pattern ...]" },
        "gar"                       => new[] { "[repo-name]" },
        "gaw1"                      => new[] { "<include-pattern>" },

        // ── Git — branch / checkout ──────────────────────────────────────────────
        "gitb"                      => new[] { "[branch]" },
        "gitc"                      => new[] { "<branch>" },
        "gitcb"                     => new[] { "<branch>" },
        "grh"                       => new[] { "[commit]" },

        // ── Git — fetch / pull ───────────────────────────────────────────────────
        "gitf"                      => new[] { "[remote]" },
        "gitpl"                     => new[] { "[remote]", "[branch]" },

        // ── Git — push / remote ──────────────────────────────────────────────────
        "gitcp"                     => new[] { "<commit>" },
        "pushdr"                    => new[] { "<remote-branch>" },
        "pushdr-f"                  => new[] { "<remote-branch>" },
        "gpfs"                      => new[] { "<sha>" },
        "gcl"                       => new[] { "<name|owner/name|url> [dir]" },
        "gclean"                    => new[] { "[path]" },
        "grof"                      => new[] { "<branch>" },

        // ── Git — rebase ─────────────────────────────────────────────────────────
        "gri"  or "grim"            => new[] { "[target|HEAD~N]" },
        "grsi"                      => new[] { "[source-branch]" },
        "rebaseon"                  => new[] { "<branch-fragment>" },

        // ── Git — reverted changes ───────────────────────────────────────────────
        "grev"                      => new[] { "<commitA>", "<commitB>" },
        "grev-clean"                => new[] { "<commitA>", "<commitB>", "[-DryRun]" },
        "grev-scan"                 => new[] { "[range]" },

        // ── Git — stash ──────────────────────────────────────────────────────────
        "gst" or "stash"            => new[] { "[message]" },

        // ── Git — worktree ───────────────────────────────────────────────────────
        "wt-go" or "wt-done"
            or "wt-done-f"          => new[] { "<name>" },
        "wt-feature"                => new[] { "<ticket-id>", "<desc>", "[-Base <branch>]" },
        "wt-fix"                    => new[] { "<ticket-id>", "<desc>", "[-Base <branch>]" },
        "wt-c"                      => new[] { "<branch>" },
        "wt-setup" or "wt-init"     => new[] { "<branches>", "[-Name <n>]", "[-CloneUrl <url>]" },
        "wt-convert"                => new[] { "[-WhatIf]" },
        "wt-workspace"              => new[] { "-Path", "<path>", "-Repos", "<url,...>", "-Branches", "<branch,...>" },
        "wt-default-base"           => new[] { "[branch]" },
        "fix-fetch-refspecs"        => new[] { "[root]" },
        // wt-gof, gitcf, copy, cheat, keys, doctor, c, .., ..., .... take no arguments — no entry needed

        _                           => null,
    };

    // Commands with subcommands: each entry is (subcommand, remaining args).
    // Typing just the command lists every form; typing a subcommand hints its
    // own arguments instead of the command's generic signature.
    private static readonly Dictionary<string, (string Sub, string[] Sig)[]> SubCommands =
        new(StringComparer.OrdinalIgnoreCase)
    {
        ["gws"] = new[]
        {
            ("status",     new[] { "[--json]", "[--root <path>]" }),
            ("add",        new[] { "<name>", "<path>" }),
            ("build",      Array.Empty<string>()),
            ("test",       Array.Empty<string>()),
            ("--demo",     Array.Empty<string>()),
            ("--snapshot", new[] { "[width]", "[height]" }),
            ("--config",   new[] { "<path>" }),
            ("--help",     Array.Empty<string>()),
        },
    };

    private static string Join(string head, string[] sig) =>
        sig.Length > 0 ? head + " " + string.Join(" ", sig) : head;

    public bool CanAcceptFeedback(PredictionClient client, PredictorFeedbackKind feedback) => false;

    public SuggestionPackage GetSuggestion(
        PredictionClient client, PredictionContext context, CancellationToken token)
    {
        var text  = context.InputAst.Extent.Text;
        var parts = text.TrimEnd().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0) return default;

        var cmd = parts[0];
        var sig = GetSig(cmd);

        var suggestions = new List<PredictiveSuggestion>();

        // Subcommand-aware hints (e.g. "gws", "gws st", "gws add foo").
        if (SubCommands.TryGetValue(cmd, out var subs))
        {
            var typed = text.TrimEnd();
            if (parts.Length == 1)
            {
                foreach (var (sub, subSig) in subs)
                    suggestions.Add(new PredictiveSuggestion(Join(typed + " " + sub, subSig)));
            }
            else
            {
                var exact = Array.Find(subs, x => x.Sub.Equals(parts[1], StringComparison.OrdinalIgnoreCase));
                if (exact.Sub != null)
                {
                    var provided = parts.Length - 2;
                    if (provided < exact.Sig.Length)
                        suggestions.Add(new PredictiveSuggestion(Join(typed, exact.Sig[provided..])));
                }
                else if (parts.Length == 2)
                {
                    var head = typed[..(typed.Length - parts[1].Length)];
                    foreach (var (sub, subSig) in subs)
                        if (sub.StartsWith(parts[1], StringComparison.OrdinalIgnoreCase))
                            suggestions.Add(new PredictiveSuggestion(Join(head + sub, subSig)));
                }
            }
            sig = null; // generic signature superseded by the subcommand hints above
        }

        // Exact command match — append remaining argument hints. Doesn't
        // return early: some commands (e.g. "g", the grep-search alias) are
        // themselves complete valid commands AND a prefix of many other
        // commands ("gs", "gst", "g!", ...) -- short-circuiting here used to
        // mean typing "g" only ever showed the grep hint and never the git
        // aliases sharing that prefix. Both are shown together instead.
        if (sig != null)
        {
            var provided = parts.Length - 1;
            if (provided < sig.Length)
            {
                var suggestion = text.TrimEnd();
                for (var i = provided; i < sig.Length; i++)
                    suggestion += " " + sig[i];
                suggestions.Add(new PredictiveSuggestion(suggestion));
            }
        }

        // Flag / subcommand hints for external tools (git, docker, devenv, ...)
        // and the git aliases that forward to them -- see CommandHints.cs.
        var hints = new List<string>();
        CommandHints.Collect(text, hints, 200);
        foreach (var hint in hints)
            if (!suggestions.Exists(s => s.SuggestionText.Equals(hint, StringComparison.OrdinalIgnoreCase)))
                suggestions.Add(new PredictiveSuggestion(hint));

        // Partial prefix — suggest other known commands that start with the
        // typed text. Only fires when the user has typed a single word (no
        // space yet), and either it's at least 2 characters or it's itself a
        // known command (e.g. "g") -- the latter is what surfaces the
        // longer git aliases sharing that prefix; a bare unrecognized single
        // character otherwise stays quiet to avoid noise.
        if (parts.Length == 1 && (cmd.Length >= 2 || Array.IndexOf(AllCommands, cmd) >= 0))
        {
            // Collect and sort first -- AllCommands is grouped by category
            // (file system, git, worktree, ...), not alphabetical, so taking
            // the first 15 matches in array order would silently favor
            // whichever category happens to come first instead of showing
            // the alphabetically nearest matches.
            var matches = new List<string>();
            foreach (var known in AllCommands)
            {
                if (known.StartsWith(cmd, StringComparison.OrdinalIgnoreCase) && known != cmd)
                    matches.Add(known);
            }
            matches.Sort(StringComparer.OrdinalIgnoreCase);

            foreach (var known in matches)
            {
                var knownSig = GetSig(known);
                var full = knownSig != null && knownSig.Length > 0
                    ? known + " " + string.Join(" ", knownSig)
                    : known;

                suggestions.Add(new PredictiveSuggestion(full));
                if (suggestions.Count >= 25) break;
            }
        }

        if (suggestions.Count > 0)
            return new SuggestionPackage(suggestions);

        return default;
    }

    public void OnCommandLineAccepted (PredictionClient client, IReadOnlyList<string> history)           { }
    public void OnSuggestionDisplayed (PredictionClient client, uint session, int countOrIndex)          { }
    public void OnSuggestionAccepted  (PredictionClient client, uint session, string acceptedSuggestion) { }
    public void OnCommandLineExecuted (PredictionClient client, string commandLine, bool success)        { }
}
