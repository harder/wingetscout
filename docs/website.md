# Scout for WinGet website

The public site at [wingetscout.com](https://wingetscout.com/) is built from `site/` with plain HTML, CSS, and JavaScript. [GitHub Pages](../.github/workflows/pages.yml) validates site changes in pull requests and deploys them when they reach `main`.

Run `python3 site/build.py` from the repository root to build `site/_build/` and check local files and anchors. The Pages workflow uses the same command.

## Refresh the product captures

The four theme PNGs and two short GIFs in `site/media/` come from the real app in
safe `--mock` mode and show sample packages.

The 1.2.0 captures use the frozen [catalog snapshot](../src/MockData/README.md),
with real package metadata and observed installed/available versions. Operations
remain simulated in safe `--mock` mode.

The search demo finds Neovim, marks it, opens Actions, reviews its ready-to-install
plan, and inspects Details. The upgrades demo marks two packages, reviews their
plan, inspects Details, and opens backend/source diagnostics. Both cancel the
plans without executing packages. The Moss still shows two marked upgrades,
the one-cell current/selected indicators, and the selection-aware footer.

Build the current branch, install [tuirec](https://github.com/tui-cs/tuirec),
then run on Windows:

```powershell
dotnet build WinGetScout.csproj -c Release -f net11.0
./site/capture-themes.ps1 -AppPath ./bin/Release/net11.0/wingetscout.exe
python3 site/build.py
```

You can also capture the `net11.0` mock UI on Linux with PowerShell and the
Linux build of tuirec. Pass `-AppPath ./bin/Release/net11.0/wingetscout` and set
`DOTNET_ROOT` if you installed the pinned SDK in a custom location.

Pass `-TuirecPath <path-to-tuirec>` when it is not on `PATH`. The script records at 140 × 34 terminal cells with the application's current column layout. It temporarily enables true color for the child process. Inspect every capture before committing it, especially the text, selection state, and column widths. If a layout change ships in a new release, regenerate the media from that source and update the version labels and image dimensions.

The recorder also saves raw demo casts under `publish/capture-evidence/` for
checking the review and cancellation steps. Use `-EvidenceDirectory` to choose
a different evidence folder. Review representative GIF frames as well as each PNG.

Keep the homepage's new-release section, documentation, README shortcuts, and
[release notes](releases/1.2.0.md) aligned. Feature the WinGet install command on the homepage and installation guide.
The manual download guide links to the latest published release so its link works while a new build is being published. Keep the repository's source link in the header and footer of both pages. The documentation sidebar and
section IDs are checked by the site build; check both pages at desktop and narrow
mobile widths after changing their contents.

The repository's Pages settings hold the custom domain and HTTPS configuration; `site/CNAME` and `site/sitemap.xml` record the public URL used by the build.
