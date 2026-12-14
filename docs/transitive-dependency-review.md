# Transitive dependency review

## December 14 servicing and upstream review

The .NET 10 branch uses SDK 10.0.405 and runtime 10.0.16. Update the five
Microsoft.Extensions references, System.Text.Json, and the private test
Microsoft.Bcl.AsyncInterfaces reference to 11.0.1. Update
System.IO.Abstractions to 23.1.1 and xUnit to 4.0.4. The JSON reference applies
to the cross-platform and Windows targets in both COM modes. Regenerate
the portable, Identity, and test lockfiles together so SDK and package
servicing are included in published binaries and locked restores.
MTP stays on 2.5.3 with its Application Insights 2.x compatibility bound.
See the [.NET 10 servicing notes](https://github.com/dotnet/core/blob/main/release-notes/10.0/10.0.16/10.0.16.md)
and [xUnit release notes](https://xunit.net/releases/v3/4.0.4).

The .NET 11 branch uses SDK 11.0.101 and runtime 11.0.1. Its shared
framework supplies the patched System.Text.Json, logging, and options
assemblies. Configuration, Binder, and Json stay explicit at 11.0.1.
Filesystem and test packages use the same versions as .NET 10.
See the [.NET 11 servicing notes](https://github.com/dotnet/core/blob/main/release-notes/11.0/11.0.1/11.0.1.md).

- **WinGet 1.30.320.** Scout already negotiates English CLI output on
  supported WinGet builds. Redirected calls retain the ambiguity error
  even with experimental interactive selection enabled. Source priority
  is a WinGet setting, and Scout keeps explicit sources when the user
  chooses one. Scout reviews and runs batch items individually, so the
  new multi-package `--ignore-unavailable` flag is unnecessary.
  The release also fixes REST matching and portable install and alias
  handling. These fixes are available through the installed 1.30.320 CLI.
  Contract 30 adds installer release dates and dependency-only installs.
  Retain the bundled 1.29.380 pair until a matching stable ComInterop
  projection is published. See the [release notes](https://github.com/microsoft/winget-cli/releases/tag/v1.30.320)
  and [contract IDL](https://github.com/microsoft/winget-cli/blob/v1.30.320/src/Microsoft.Management.Deployment/PackageManager.idl).
- **Terminal.Gui.** Keep the current stable 2.6.0 pin. The
  [2.6.1-develop.35 source comparison](https://github.com/tui-cs/Terminal.Gui/compare/5cc059119ba9d2c8d8d8db3bb2f7980d7cea6118...4dffc1a44b1bb26c646943695541429b9c196dc5)
  includes wide-grapheme mouse selection in TextField, invariant shifted
  key mapping, and ListView layout changes. The input fixes apply to
  Scout through Terminal.Gui when released. Scout's existing summary
  rows fit on one line and need no new ListView layout API.
  The preview passed all 776 .NET 10 tests and the mock startup smoke
  in an isolated checkout. A separate .NET 11 trial passed all 796 tests
  and mock startup as well.
- **TextMateSharp.** The 3.0.1 core and grammar pair passed a .NET 10
  scratch build, tests, and Linux Native AOT mock startup. It replaces
  native Onigwrap with the managed GregsEx engine. Keep Terminal.Gui's
  declared 2.0.5 pair until upstream adopts the new engine or syntax
  highlighting itself is validated on Windows. See the
  [upstream engine overview](https://github.com/danipen/TextMateSharp#textmatesharp).
- **Filesystem abstractions.** The
  [23.1.1 patch](https://github.com/TestableIO/System.IO.Abstractions/releases/tag/v23.1.1)
  adjusts test-provider behavior such as file sharing and filename handling.
  Scout uses the runtime wrappers, so there is no call-site change.

## December 2: .NET 11 migration rebase

The .NET 11 branch is rebased on main after the Terminal.Gui 2.6.0,
System.IO.Abstractions 23.1.0, CI action, native-selection, and WinGet CLI/COM
compatibility changes. The old 23.0.1-only commit is superseded by main.
Keep the matched 1.29.380 WinGet COM pair. All three lockfiles are regenerated
for the exact 11.0.100 SDK.

### Package and runtime review

- The [official SDK release index](https://builds.dotnet.microsoft.com/dotnet/release-metadata/11.0/releases.json)
  reports SDK 11.0.100/runtime 11.0.0 as the current GA releases (STS).
  NuGet's outdated report across both application TFMs and the test TFM
  finds only InProcCom 1.30.310 and Application Insights 3.2.0; neither
  is a compatible migration requirement. InProcCom still lacks a matched
  projection, and MTP 2.5.3 still requires the Application Insights 2.x API.
- The .NET 11 shared framework supplies Logging.Abstractions, Options,
  Configuration.Abstractions, DI abstractions, FileProviders.Abstractions,
  Primitives and DiagnosticSource. Restore prunes those package references
  in the .NET 11 graph. Configuration, Binder and Json remain external
  11.0.0 packages and are retained; ILCompiler/ILLink resolve to 11.0.0
  from the SDK. Keep the private Bcl.AsyncInterfaces 11.0.0 override for
  xUnit's transitive dependency (its interfaces are already in the runtime).
  xUnit 4.0.3 and MTP 2.5.3 remain current.
- The [GA hardware compatibility change](https://learn.microsoft.com/dotnet/core/compatibility/jit/11/minimum-hardware-requirements)
  raises the x64 JIT/AOT baseline to x86-64-v2. The final documentation
  leaves the ARM64 minimum unchanged; updated ReadyToRun targets are not
  minimum CPU requirements. The README now reflects the GA guidance.
- The [GA compatibility list](https://learn.microsoft.com/dotnet/core/compatibility/11)
  includes stricter URI parsing and invalid TimeOnly format/style arguments.
  Scout accepts data through Uri.TryCreate and uses a constant valid
  HH:mm format/DateTimeStyles.None. In the installed .NET 11 runtime,
  TimeOnly.TryParseExact also accepted 24:00 as midnight; preserve the
  Task Scheduler canonical 00:00–23:59 contract by checking round-trip
  formatting. Tests exercise valid and invalid schedule times and IPv6
  URL validation. Additional clipping tests compare
  the low-allocation implementation against Terminal.Gui 2.6.0 widths.
- Windows process startup already uses .NET 11's suspended start, separate
  argument list, explicit handle inheritance and SafeProcessHandle methods.
  Retain the Job Object and native POSIX group containment: the new generic
  Process capture APIs do not establish the same bounded-output and
  descendant-cleanup guarantees.
- Runtime Async and AOT size tuning remain opt-in evaluation candidates.
  The prior controlled Linux measurements showed no meaningful startup
  improvement. Do not enable them globally without measuring Windows
  x64/ARM64 behavior, including COM and cancellation. The runtime's
  intrinsic dispatch and code generation improvements apply automatically.

Local rebase validation: 794 managed tests and 17 Node tests passed. Locked
restore, both managed Windows COM modes, Linux x64 Native AOT publish and
mock smoke passed with SDK 11.0.100. Hosted Windows Native AOT and process
containment checks validate the rebased commit separately. Native AOT mock
startup does not exercise the Windows child-process launcher. Before release,
run the published binary on Windows x64 and ARM64 with `--dump list` and test
cancellation of a read-only CLI search. Check `--comdiag` and `--comsmoke` in
the full portable build and after registering the Identity MSIX; live install
and upgrade operations require separate validation.

## December 2 follow-up: CI SDK acquisition and WinGet COM

### Setup .NET 6.1.0

The [action's pinned implementation](https://github.com/actions/setup-dotnet/blob/0f4a354dd5547a28c70b7853dbd95d5b67886e73/src/installer.ts)
checks the requested SDK and a runnable host under its install directory before
going online when `check-latest: false`. The
[global.json resolver](https://github.com/actions/setup-dotnet/blob/0f4a354dd5547a28c70b7853dbd95d5b67886e73/src/setup-dotnet.ts)
retains the exact version with `rollForward: disable`. All six setup steps
(CI, CodeQL and release) now opt into local reuse. A missing SDK still downloads;
NuGet caching and the SDK/lockfile pins remain unchanged. Revisit if the
repository switches to floating versions or cross-architecture installs.
Executing the pinned action bundle locally against SDK 10.0.403 confirmed
the early return, reported the exact SDK version, and skipped the download.

The [previous CI run](https://github.com/harder/wingetscout/actions/runs/46797978067)
spent 8 seconds in Linux setup, 43 in Windows build/test, 24 in x64 AOT and
37 in ARM64 AOT (including package-cache restore in the Windows jobs).
All downloaded the exact SDK; the LTS runtime pre-pass already found the
installed runtime in roughly 1–2 seconds per job. Keep
`skip-lts-prepass` at its default false: the small cold-path saving does not
justify dropping the stable-host safeguard, especially when migrating to
.NET 11. On a matching local SDK the check-latest fast path skips the pre-pass
anyway. No claim of a cold-run speedup is made.

### WinGet 1.30.310 is not a .NET 11 prerequisite

Checked both [ComInterop](https://api.nuget.org/v3-flatcontainer/microsoft.windowspackagemanager.cominterop/index.json)
and [InProcCom](https://api.nuget.org/v3-flatcontainer/microsoft.windowspackagemanager.inproccom/index.json)
version indexes on December 2. Only InProcCom has 1.30.310; the newest matching
pair remains 1.30.100-preview. Keep the released 1.29.380 pair for the .NET 11
migration ([#94](https://github.com/harder/wingetscout/pull/94)), rather than
combining a runtime change with a mismatched COM engine. Reconcile that draft
with main's 2.6.0 and filesystem 23.1.0 versions when integrating it.

The normalized
[1.29.380 IDL](https://github.com/microsoft/winget-cli/blob/v1.29.380/src/Microsoft.Management.Deployment/PackageManager.idl)
to [1.30.310 IDL](https://github.com/microsoft/winget-cli/blob/v1.30.310/src/Microsoft.Management.Deployment/PackageManager.idl)
diff has only two changes: the contract changes from 29 to 30, and
`InstallOptions.InstallDependenciesOnly` is added. No existing interfaces
or members are removed. This is additive ABI evidence, not validation of
mismatched packages or a guarantee that the registered server supports it.
The projection supplies the managed API and Identity build's metadata;
the engine supplies separate native deployment assets for the portable build.
A successful mock AOT smoke cannot establish live activation or install behavior.
The workflow-lint test now checks the two project package pins match, so a
one-sided Dependabot update cannot pass this gate even if mock builds succeed.

The [release candidate notes](https://github.com/microsoft/winget-cli/releases/tag/v1.30.310)
also call out [open issue #6694](https://github.com/microsoft/winget-cli/issues/6694):
multi-alias portable installs can fail and leave stale installed-package
registration, blocking later installs. That is directly relevant to Scout's
install/upgrade flows and another reason not to ship this RC. The release
does contain worthwhile REST source matching/pagination fixes, portable alias
improvements and [COM empty-enumeration handling](https://github.com/microsoft/winget-cli/pull/6496)
for manual activation without a registered package. The latter returns an error
instead of terminating the client; it does not establish SYSTEM support.

Future work, separately from .NET 11:

- CLI `--output-locale en-US` can make headings and diagnostic labels
  predictable without changing manifest locale. Version/capability-gate it
  independently of the bundled engine; keep existing parser fallbacks. Do
  not modify global WinGet settings. This is the highest-value follow-up and
  doesn't need a new COM projection.
- Contract-30 dependencies-only install merits a dedicated opt-in action
  and review/result text, not an automatic default. Guard at runtime for
  Identity deployments on older registered App Installer. Existing
  `InstallAsync` reports the requested package as installed; reusing that
  success wording would be incorrect.
- Source priority changes ambiguity resolution, not the API contract.
  Keep Scout's explicit source/ID matching. Multi-package
  `--ignore-unavailable` is not needed by the current per-package reviewed
  batch workflow, which already records skipped/missing packages.
- Wait for a matching stable projection and engine and resolution of the
  portable regression. Independently validate locked restores, both AOT
  architectures and packaging modes, live `--comdiag`/`--comsmoke` on
  portable and registered MSIX, then reviewed representative installs,
  upgrades, downloads and cancellations on a disposable Windows test host.

## November 18 follow-up

Reviewed Dependabot PRs #83 and #89–#93 together. The selected updates are
Markdig 1.6.0, System.IO.Abstractions 23.0.0 (with its matching wrappers and
Testably filesystem interface 11.0.0), Microsoft.Extensions roots 11.0.0,
xUnit 4.0.3, MTP and its extensions 2.5.3, and the private test-only
Microsoft.Bcl.AsyncInterfaces 11.0.0 reference.

The Extensions 11.0.0 packages include net10.0 assets. The filesystem packages
also retain net10.0, and AsyncInterfaces retains netstandard assets. These
package versions do not require changing Scout's .NET 10 target or its pinned
10.0.403 SDK. Keep all three lockfiles synchronized: the original application
PRs changed only the portable lockfile, leaving both the test project's
referenced-project graph and the Identity graph stale. Their NU1004 failures
were correct locked-restore rejections; do not bypass locked mode.

### Useful fixes and adoption decisions

- [xUnit 4.0.3](https://xunit.net/releases/v3/4.0.3) fixes false premature-crash
  detection and improves MTP cleanup-failure attribution and argument validation.
  Scout's existing runner benefits without application changes. The release
  also fixes result-file generation and assembly-fixture AOT compilation; Scout
  currently runs managed tests, so the latter is not proof about shipping AOT.
- MTP 2.5.3's [package-pinned source comparison](https://github.com/microsoft/testfx/compare/933377f07ac4bded77e820b0beef7d27e805cd89...0b1d8b5f7b2186835e2cf26292f3478f7cca087e)
  includes cancellation/cleanup corrections and handling of uncorrelated
  JSON-RPC errors without prematurely ending MTP sessions. Its source changelog
  is stale; the published NuGet metadata establishes the 2.5.3 version. Keep
  Platform, MSBuild, telemetry, and TRX abstractions on the same patch.
- [Markdig 1.6.0](https://github.com/xoofx/markdig/releases/tag/1.6.0) adds an
  opt-in table-of-contents extension and fixes normalization of custom containers
  and footnotes. Scout uses Terminal.Gui's Markdown renderer for help and links,
  not Markdown.Normalize. Do not enable TOC merely because the parser supports
  it: Terminal.Gui's custom rendering pipeline would need separate validation.
  Existing rendered-link, literal-text, wrapping, resize, and scroll tests cover
  the integration actually used here.
- [System.IO.Abstractions 23.0.0](https://github.com/TestableIO/System.IO.Abstractions/releases/tag/v23.0.0)
  adds .NET 11 support and changes mock file/directory metadata to load lazily.
  Scout does not consume TestingHelpers, so that mock fix has no direct product
  effect. New hard-link/null-handle wrapper APIs are conditional additions;
  Scout's .NET 10 file-dialog integration needs no new API calls. Keep the
  abstraction, wrappers, and interface aligned and retain the actual SaveDialog
  cancellation test.
- Reviewed the [Extensions 11 compatibility changes](https://learn.microsoft.com/dotnet/core/compatibility/11#extensions)
  against Terminal.Gui source `84ea67cb4b43c3e711b54dfb46d3facce078f292`.
  Its configuration helpers add JSON streams and bind simple settings; the
  reviewed path does not use chained configuration providers, file-provider
  reload callbacks, async options validation, or generic-host background
  services. No Scout change is needed to opt into those unrelated features.
  Retain explicit package references because Scout still targets .NET 10;
  inclusion in the .NET 11 shared framework does not apply to this target.

### Application Insights remains constrained

Closed #83 without merging. MTP 2.5.3 still depends on Application Insights
2.23.0, and its
[AppInsightTelemetryClient](https://github.com/microsoft/testfx/blob/0b1d8b5f7b2186835e2cf26292f3478f7cca087e/src/Platform/Microsoft.Testing.Extensions.Telemetry/AppInsightTelemetryClient.cs)
still calls `TrackEvent(name, properties, metrics)`. Application Insights 3.x
[removed that overload](https://github.com/microsoft/ApplicationInsights-dotnet/blob/v3.2.0/BreakingChanges.md#trackevent).
Preserve `[2.23.0,3.0.0)` even when ordinary tests are green. Revisit after the
consuming MTP extension migrates its compiled API usage.

### Validation

The combined graph passes all 757 .NET tests and 14 CI-script tests on Linux
using the pinned SDK. Windows compilation and locked restores of both
architectures in both COM modes are checked separately. PR CI must pass the
Windows test suite and x64/ARM64 portable and Identity Native AOT publish/smoke
jobs before merging. Mock/AOT checks do not establish live COM activation or
interactive terminal parity.

## November 1 baseline

Reviewed November 1, 2026, after the Terminal.Gui `.183` update reached main.
The direct package references, SDK, and GitHub Actions were current, but their
transitive minimum versions left 22 compatible package updates available.

## Selected updates

| Package family | Before | Selected | Reason and compatibility review |
| --- | --- | --- | --- |
| Markdig | 1.4.2 | 1.5.1 | [1.5.0](https://github.com/xoofx/markdig/releases/tag/1.5.0) fixes Unicode whitespace and escaping; [1.5.1](https://github.com/xoofx/markdig/releases/tag/1.5.1) fixes quote/fence indentation, list/thematic-break parsing, disabled HTML output, and autolink schemes. Its breaking rename of `ParseSetexHeadings` is not used by Scout or Terminal.Gui at source commit `84ea67cb4b43c3e711b54dfb46d3facce078f292`; all five Terminal.Gui source files using Markdig were inspected. Existing rendered Details-link tests cover the actual integration. |
| Microsoft.Extensions.* | 10.0.13; Logging.Abstractions 10.0.7 | 10.0.14 | Align configuration, binder, JSON, logging, options, and their dependent libraries with the serviced .NET 10 family already used by SDK 10.0.403. Five root references promote all 12 affected Extensions packages together. No application API migration is needed. |
| System.IO.Abstractions and TestableIO wrappers | 22.2.0 | 22.3.0 | The [release](https://github.com/TestableIO/System.IO.Abstractions/releases/tag/v22.3.0) promotes Testably.Abstractions.FileSystem.Interface from 10.3.0 to 10.4.0 and includes upstream maintenance updates. Keep the abstraction and both wrapper packages aligned; Scout's real diagnostics SaveDialog and cancellation tests exercise the integration. |
| Microsoft.Testing.Platform and extensions | 2.5.1 | 2.5.2 | The [source changelog](https://github.com/microsoft/testfx/blob/933377f07ac4bded77e820b0beef7d27e805cd89/docs/Changelog-Platform.md) fixes invocation working-directory preservation for controller-launched ordinary test hosts and relative settings paths. NuGet publishes stable 2.5.2 even though this source changelog still labels it unreleased. Keep Platform, MSBuild, Telemetry, and TrxReport.Abstractions on the same patch. |
| Microsoft.Bcl.AsyncInterfaces (tests only) | 6.0.0 | 10.0.14 | Update the xUnit common-library dependency for this net10.0 test project. Keep the reference private to the test project; it is not an application dependency. |

The application promotes only the parent packages needed to select the newer
graph: Markdig, System.IO.Abstractions, and five Microsoft.Extensions roots.
The test project promotes the MTP MSBuild/Telemetry/TRX roots and async-interface
package. Explicit references make these overrides visible to Dependabot;
regenerating a lockfile alone would select the upstream minimum versions again.
Regenerate portable, Identity, and test lockfiles together. Remove overrides
when the parent packages raise their minimums to compatible reviewed versions.

Dependabot groups Extensions and file-system packages, and includes MTP in the
existing xUnit group so related components can be reviewed together.

## Application Insights 3.2.0 is incompatible with the current test telemetry

The remaining major update is Microsoft.ApplicationInsights `2.23.0` to `3.2.0`.
This is not a compatible transitive substitution for the current runner:

- MTP 2.5.2's
  [AppInsightTelemetryClient](https://github.com/microsoft/testfx/blob/933377f07ac4bded77e820b0beef7d27e805cd89/src/Platform/Microsoft.Testing.Extensions.Telemetry/AppInsightTelemetryClient.cs)
  calls `TelemetryClient.TrackEvent(name, properties, metrics)`.
- Application Insights 3.x
  [removes that three-argument overload](https://github.com/microsoft/ApplicationInsights-dotnet/blob/v3.2.0/BreakingChanges.md#trackevent).
  The 3.2.0 package API documentation and source expose the two-argument
  `TrackEvent(name, properties)` instead. Its broader
  [migration](https://github.com/microsoft/ApplicationInsights-dotnet/blob/v3.2.0/MigrationGuidance.md)
  also replaces telemetry infrastructure with OpenTelemetry/Azure Monitor.

The precompiled MTP telemetry extension would call a missing method if forced
onto 3.x. Declare a private `[2.23.0,3.0.0)` test-package compatibility range.
Wait for an MTP extension that migrates this call before updating to 3.x;
ordinary test success alone would not prove that telemetry still works.

## Other audit results

- Terminal.Gui `.183` remains the latest develop publication by NuGet timestamp.
  The numerically higher `2.6.0-develop.61` is older.
- Both WinGet COM packages remain at latest stable `1.29.380`. Newer packages
  are previews; their latest versions differ between projection and engine.
- xUnit `4.0.2` and .NET 10 SDK `10.0.403` are current.
- Every GitHub Actions pin matches its latest action release. For CodeQL,
  compare `v4.*` action releases rather than `codeql-bundle-*` releases; the
  generic GitHub latest-release endpoint returns a bundle tag. The pinned
  action remains latest `v4.39.1`.
- Use the signing action's canonical `azure/artifact-signing-action` repository
  name, as documented in its pinned README. The former
  `azure/trusted-signing-action` name redirects there. Keep the identical
  `c7ab2a863ab5f9a846ddb8265964877ef296ee82` v2.0.0 commit and existing inputs.

## Validation

The updated graph passes all 757 tests on Linux x64 with SDK 10.0.403,
including rendered links, file-dialog cancellation, workflow reviews, UI
dispatch, shutdown, and list resizing. Adding the Application Insights range
keeps its resolved version at 2.23.0. Both Windows targets compile with zero
warnings/errors. All four architecture/mode locked restore graphs, graceful
mock startup with empty stderr, monitor tests, site/link build, and whitespace
checks pass. The final stable audit finds no application updates and only the
incompatible Application Insights major update in tests. PR CI supplies
Windows x64/ARM64 portable and Identity Native
AOT publishes and published mock startup; these do not establish live COM
activation or interactive terminal parity.

The signing action's actual Azure-backed execution requires configured signing
credentials; the canonical-name change keeps the existing action code and
configuration.

Recheck the stable update inventory with:

```sh
dotnet package list --project WinGetScout.csproj --outdated --include-transitive --format json
dotnet package list --project tests/WinGetScout.Tests.csproj --outdated --include-transitive --format json
```

Only the deliberately constrained Application Insights 3.x update should
remain in the stable package inventory.
