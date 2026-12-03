# Unreleased

- Use English WinGet CLI labels when the installed CLI supports the output-locale
  option; retain legacy parsing for older releases.
- Validate exact COM lookup identity and source, reject ambiguous/truncated matches,
  and improve current-user App Installer activation diagnostics.
- Updated to stable Terminal.Gui 2.6.0. Press F2 to select and copy visible
  text with the terminal, then F2 again to restore Scout mouse controls.
  See the [Terminal.Gui review](../terminal-gui-update-review.md).
- Fixed the critical dependency monitor for stable Terminal.Gui versions and
  enabled exact-pinned SDK reuse in CI and release workflows.
- Updated Markdig, filesystem abstractions, Microsoft.Extensions, xUnit, MTP,
  and the test-only async-interface dependency. Retained the Application Insights
  2.x compatibility bound; MTP 2.5.3 still uses an API removed in 3.x. See the
  [dependency compatibility review](../transitive-dependency-review.md).
- Made cancellation test startup deterministic and retained bounded CI failure
  diagnostics for managed tests and smoke checks.
