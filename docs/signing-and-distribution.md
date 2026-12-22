# Signing and distribution

## Current release plan

WinGet is the preferred way to install Scout. The [community package](https://github.com/microsoft/winget-pkgs/pull/451328)
first shipped at version 1.1.2.

```powershell
winget install Harder.WinGetScout
```

WinGet uses the complete portable ZIP for x64 or ARM64. GitHub Releases hosts
these ZIPs, standalone executables, SHA-256 checksums, and build attestations
for direct download. The release workflow generates WinGet manifests from the
ZIPs it downloads back from the published release. The ZIPs and executables
are currently unsigned.

WinGet verifies the ZIP against `InstallerSha256`, extracts it into a managed portable package directory, and makes the `wingetscout` command available on `PATH`. That provides installation, upgrade, and uninstall behavior; **WinGet does not sign the executable or grant it a trusted publisher identity**. A first run may still encounter Windows reputation warnings. A published GitHub checksum or attestation proves different things from a Windows code signature.

Signed **MSIX** is a later distribution option. It supplies Windows package identity for the out-of-process WinGet COM backend and needs a certificate trusted by the target PC. Its Native AOT build also ships `Microsoft.Management.Deployment.winmd` so WinRT can resolve the projected types; identity alone is insufficient. The release workflow builds and signs MSIX only when all signing settings below exist. At present it signs the MSIX package, **not** the portable ZIP's executable. The build modes and activation check are documented in the [README](../README.md#backends-and-capabilities).

## Releases and WinGet updates

GitHub releases can ship while a WinGet submission is under review. Bump
`WinGetScout.csproj` to a new version, merge it into `main`, and push a matching
`vMAJOR.MINOR.PATCH` tag on that commit. The release workflow checks the version and
main ancestry, stages and verifies all assets, and publishes the release.
Add version-specific notes in `docs/releases/<version>.md`; the workflow includes
them alongside download instructions and GitHub's generated change list.
Use the [1.1.0 release notes](releases/1.1.0.md) as an example of a feature
inventory. For each release, add versioned notes, update the README and website
release notices and download links, and refresh UI captures from that source.
Do not describe main-only features as part of an older download.
Keep published assets immutable: an existing WinGet manifest's URLs and hashes
must continue to identify the same bytes. Publish a new version for fixes.

For stable releases, the workflow downloads the published ZIPs back and saves
their three-file WinGet manifest set as the `winget-manifests-<version>` workflow
artifact. To regenerate and validate that set locally:

```powershell
$tag = gh release view --repo harder/wingetscout --json tagName --jq '.tagName'
if ($LASTEXITCODE -ne 0) { throw 'Could not find the latest published release' }
$version = $tag.TrimStart('v')
pwsh ./packaging/prepare-winget-submission.ps1 -Version $version
```

The helper requires `gh`, a GitHub login, and `winget`. Test installation in
Windows Sandbox using the published ZIPs. After installation, open a new terminal
so it sees the updated user `PATH`, and use `Get-Command wingetscout` to verify the
command alias resolves to the installed package. Run `wingetscout --smoke`,
`wingetscout --comdiag`, and test uninstall. For a local-manifest install before catalog acceptance,
uninstall with `winget uninstall --manifest <manifest-directory>`; the final
community package ID may not yet resolve. See Microsoft's
[submission and Sandbox validation instructions](https://learn.microsoft.com/en-us/windows/package-manager/package/repository).

Keep the package ID `Harder.WinGetScout`. Each WinGet PR contains only one
version's three YAML files under `manifests/h/Harder/WinGetScout/<version>/`.
Submit each new version in a separate PR and keep the accepted versions' files.
The WinGet catalog can lag GitHub Releases while a new manifest is reviewed
and indexed. After publication, refresh the source and verify the version with
`winget show --exact --id Harder.WinGetScout --source winget`.

## Get a publicly trusted signature for MSIX

The workflow is wired to [Azure Artifact Signing](https://learn.microsoft.com/en-us/azure/artifact-signing/quickstart), previously called Azure Trusted Signing. Its Basic tier currently costs about US$10 per month; check [Microsoft's current pricing](https://learn.microsoft.com/en-us/azure/artifact-signing/how-to-change-sku) before creating an account. Public Trust is available to individual developers in the US and Canada, and to organizations in Microsoft's listed regions. For individual validation, the Azure billing account must be **Individual**, and its legal name and address must match the government ID used for verification.

1. **Prepare Azure.** Sign in to an Azure subscription. In **Subscriptions → Resource providers**, register `Microsoft.CodeSigning`. Check the subscription's billing account type, legal name, and sold-to address before starting individual validation.
2. **Create an Artifact Signing account.** In the Azure portal, open **Artifact Signing Accounts → Create**, select the subscription and a supported region, and choose the Basic tier unless you need more capacity. Record the account name and its **Account URI** endpoint.
3. **Validate your identity.** Give your Azure user the **Artifact Signing Identity Verifier** role if needed. On the account's **Identity validations** page, create an **Individual → Public** request (or the matching organization request), then complete Microsoft's verification steps. Wait until its status is **Completed**. [Microsoft's quickstart](https://learn.microsoft.com/en-us/azure/artifact-signing/quickstart) has the current portal screens and document requirements.
4. **Create a Public Trust certificate profile.** On **Certificate profiles**, create a profile using the completed validation. Record its name and copy the **Certificate Subject Preview** exactly. The MSIX manifest publisher must match that subject; put the exact value in `MSIX_PUBLISHER`.
5. **Create a signing identity for CI.** Register a Microsoft Entra application and create a service principal plus client secret. Assign that service principal the **Artifact Signing Certificate Profile Signer** role, preferably at the certificate-profile scope. Record its tenant ID, application/client ID, and client-secret **value**. Follow [Microsoft's role assignment guide](https://learn.microsoft.com/en-us/azure/artifact-signing/tutorial-assign-roles) and [service-principal setup](https://learn.microsoft.com/en-us/azure/developer/github/connect-from-azure-secret). Keep the secret outside Git and rotate it before expiry.
6. **Configure this repository.** In GitHub **Settings → Secrets and variables → Actions**, add these repository **secrets**:

   | Secret | Value |
   | --- | --- |
   | `AZURE_TENANT_ID` | Entra directory/tenant ID |
   | `AZURE_CLIENT_ID` | Application/client ID of the signing service principal |
   | `AZURE_CLIENT_SECRET` | Its client-secret value |

   Add these repository **variables**:

   | Variable | Value |
   | --- | --- |
   | `AZURE_SIGNING_ENDPOINT` | Account URI shown in Azure, for example `https://eus.codesigning.azure.net/` |
   | `AZURE_SIGNING_ACCOUNT` | Artifact Signing account name |
   | `AZURE_SIGNING_PROFILE` | Public Trust certificate-profile name |
   | `MSIX_PUBLISHER` | Exact certificate subject from the profile preview |

7. **Validate with a new release.** The workflow rejects partial configuration, signs both MSIX architectures with `azure/artifact-signing-action`, and runs `signtool verify /pa` before publishing. Inspect the release's signed MSIX and install it on a clean test PC **without importing a development certificate**. Confirm the displayed publisher and run the COM diagnostics. A self-signed MSIX from `packaging/build-msix.ps1 -SelfSigned` is only for local testing and requires explicit trust on test devices.

Microsoft's [MSIX signing guide](https://learn.microsoft.com/en-us/windows/msix/package/sign-msix-package-guide) explains the distinction between development and production signatures. A valid public signature identifies the publisher and enables reputation to build; it does **not** promise an immediate SmartScreen pass for a new app.

## Portable ZIP signing later

If Windows reputation warnings for ZIP users become a priority, sign each `wingetscout.exe` **before** compressing and hashing the ZIPs. That needs an additional, separately tested workflow change. Signing the MSIX alone does not sign the ZIP executable, and submitting a ZIP manifest to WinGet does not make it signed. Any signed ZIP must get a new release version and new manifest hashes; published release assets are immutable.
