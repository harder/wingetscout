# Other places to list Scout for WinGet

Use the [latest published release](https://github.com/harder/wingetscout/releases/latest)
and the [website previews](https://wingetscout.com/#themes).
The [WinGet community package](https://github.com/microsoft/winget-pkgs/pull/451328) is registered as `Harder.WinGetScout`.
Confirm the current catalog version before submitting version-specific copy.

Package-manager distribution targets WinGet only. The directories below are for
project discovery and promotion.

## 1. Awesome TUIs

1. Search the [list](https://github.com/rothgar/awesome-tuis) and its open PRs for `wingetscout` and `Scout for WinGet`.
2. Fork the repository, edit `README.md`, and insert this entry alphabetically in the **Productivity** section's Markdown list. Its maintainers ask for interactive, maintained terminal programs that do not simply wrap another interactive program. Scout is an interactive interface over WinGet's API and CLI.
3. Open a PR titled `Add Scout for WinGet` and link to the website or screenshot in the description.

Ready-to-paste README entry:

```markdown
- [Scout for WinGet](https://github.com/harder/wingetscout) Interactive Windows TUI for finding, installing, and updating WinGet packages.
```

Suggested PR body:

> Adds Scout for WinGet, an open-source Windows terminal interface for WinGet. It supports package search and details, install and upgrade workflows, pins, saved sets, and update checks. The repository includes releases and screenshots: https://wingetscout.com/.

## 2. Terminal Trove

Use [Terminal Trove's submission form](https://terminaltrove.com/submit/). It prefers cross-platform tools but does not require them; state clearly that Scout runs on Windows. The form requires a PNG preview and install instructions that refer to an existing package repository. Check its full list first to avoid a duplicate. The normal submission queue is free.

| Field | Copy or select |
| --- | --- |
| Name | Scout for WinGet |
| URL | wingetscout.com |
| Tagline | Find and manage WinGet packages from an interactive Windows terminal app. |
| Source code | https://github.com/harder/wingetscout |
| Primary language | C# |
| License | MIT |
| Project type | Open source |
| Preview PNG | https://wingetscout.com/media/scout-sage-search.png |
| Preview GIF | https://wingetscout.com/media/scout-search-demo.gif |
| Categories | `tui`, `cli`, `package-managers`, `windows`, `system-tools` |
| Install | Windows / WinGet: `winget install Harder.WinGetScout` |
| Author | Yes; supply your own contact email in the form |

**Description (100–400 characters):**

> Scout for WinGet is an interactive terminal app for managing Windows software through WinGet. Search packages, inspect details, install, upgrade, uninstall, and manage pins in one keyboard-friendly interface. It uses the WinGet COM API when available and falls back to the CLI.

**2–3 standout features (60–400 characters):**

> Review selected installs or upgrades with per-package progress; inspect run diagnostics and retry unfinished requests after fresh review; copy or save backend and source reports.

**What makes this different (50–500 characters):**

> Scout keeps package lists, details, and actions together in a terminal UI, reducing command memorization and context switching. It combines WinGet's structured COM API with a CLI fallback, keeps selection scope and progress visible, and offers diagnostic reports and reviewed retries for unfinished work.

**Who is this for / when to use it (60–300 characters):**

> Windows users who prefer a terminal and want to discover packages, compare details, review upgrades, and manage installed software without repeatedly composing WinGet commands.

The screenshots and GIF show sample packages captured in safe mock mode. Label them as demos if the form offers a notes field. Terminal Trove's form asks for a personal email; that must be supplied by you.

## 3. AlternativeTo

1. Create or sign in to an [AlternativeTo](https://alternativeto.net/) account and verify its email address.
2. Open the top-right user menu and choose **Suggest new application**. Search first so you do not create a duplicate.
3. Fill the application fields below. Use the **Official website** and **Source code** fields for links; AlternativeTo forbids links in the prose description.
4. Submit for review. After approval, use **Contribute to this page → Suggest Alternatives** on relevant package-manager interfaces if they genuinely share Scout's main use case. Avoid presenting Scout as a replacement for WinGet's package engine.

| Field | Copy or select |
| --- | --- |
| Name | Scout for WinGet |
| Official website | https://wingetscout.com/ |
| Source code | https://github.com/harder/wingetscout |
| Platform | Windows |
| License | Free and Open Source (MIT) |
| Creator/developer | Kevin Harder |
| Tags, if offered | WinGet, package manager, terminal, TUI, software updates |
| Icon, if requested | `site/favicon.svg` (vector and square) |
| Screenshot, if requested | `site/media/scout-sage-search.png` |

Suggested description, with no URLs:

> Scout for WinGet is a free, open-source terminal interface for Windows package management. Browse and search WinGet packages, inspect details, review installs and upgrades, manage installed apps and pins, and save package sets. It can check for updates on a schedule and show optional Windows notifications. Its keyboard-friendly layout keeps package information and actions together, while using the WinGet COM API where available and falling back to the WinGet CLI.

AlternativeTo's regular review queue may be slow. The site offers optional paid priority review, which speeds review but does not guarantee acceptance. Its [FAQ](https://alternativeto.net/faq/) explains the submission and review process.
