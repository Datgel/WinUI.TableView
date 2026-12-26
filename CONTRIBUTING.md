# ✨ Contributing to WinUI.TableView

Thank you for your interest in contributing to **WinUI.TableView**! We welcome all contributions and appreciate your help in making this project better for everyone.

---

## ❔ Questions

Please search existing [Discussions](../../discussions) first to see if your question has already been answered. If not, feel free to start a new discussion for general questions. Keep GitHub issues focused on actionable bug reports and enhancements.

---

## 🐛 Reporting Bugs

Before reporting a bug, please search existing [Issues](../../issues) to see if it has already been reported. If you find a similar issue, add any additional details as a comment. If not, please [open a new issue](../../issues/new?template=bug_report.md) and provide as much detail as possible to help us reproduce and fix the problem.

---

## 💡 Suggesting Features

Please search existing [Issues](../../issues) and [Discussions](../../discussions) to see if your feature has already been suggested. If you find a similar request, consider adding your thoughts to the existing conversation. If not, please [open a feature request](../../issues/new?template=feature_request.md) and describe your idea.

---

## 🚀 Pull Requests

Before creating a Pull Request, please start a Discussion or open an Issue to describe your planned changes. This helps the maintainers and community provide feedback early and ensures your contribution aligns with the project goals. You can skip this step for minor fixes like typos or small documentation updates.

- Do NOT open pull requests from your `main` branch. Always create a new feature ( for example `add-cell-tests` ) in your fork before submitting a PR.
- Ensure your changes are tested with both WinUI 3 and Uno Platform targets.
- Add or update unit tests and integration tests to cover your changes.
- Complete the PR checklist, and ensure your code is tested with both targets.
- Update documentation as needed to reflect your changes.
- If you change the library's public API, regenerate the C++ forwarding code (see below).

### Public API changes and C++

C++ apps use the table through a native component (`native/`) whose forwarding code in `native/Generated` is generated from the library's public API. After adding, changing, or removing a public member of `TableView`, a column, an event argument type, or a public enum, run:

```powershell
.\tools\generate-native.ps1
```

and commit the updated files in `native/Generated`. CI fails with "out of date" when they don't match the library. If the script reports a member with no mapping, see [`tools/README.md`](tools/README.md) for the options.

[How to create a pull request from a fork (GitHub Docs)](https://help.github.com/en/github/collaborating-with-issues-and-pull-requests/creating-a-pull-request-from-a-fork)

---

## 🧪 Running Tests

The test projects live in `tests/WinUI.TableView.Tests` and `tests/WinUI.TableView.Tests.Uno`, mirroring the sample project layout. The Uno test app links the same test source files as the WinUI test host. Run the suite on Uno Desktop with:

```powershell
dotnet run --project tests\WinUI.TableView.Tests.Uno\WinUI.TableView.Tests.Uno.csproj --configuration Debug --framework net10.0-desktop -- --exit-after-tests
```

To build the shared tests for another Uno target, run the following command with `net10.0-browserwasm`, `net10.0-android`, or `net10.0-ios` as the framework:

```powershell
dotnet build tests\WinUI.TableView.Tests.Uno\WinUI.TableView.Tests.Uno.csproj --configuration Debug --framework net10.0-browserwasm
```

Both `[TestMethod]` and `[UITestMethod]` are discoverable as MSTest methods on Uno. The Uno app runs both kinds of tests on its UI thread; use the app command above to execute the suite.

Tests that depend on behaviour only the WinUI platform has are excluded with `#if WINDOWS`. The Uno suite runs the same tests as WinUI apart from those few: how text that overflows its cell is measured, and an unloaded table being collected (a table with columns is not collected on Uno, as before the row host), and, in the browser only, reading pixels back with `RenderTargetBitmap`, which the DOM renderer cannot do. Grouping and row selection run on both.

To run only some tests, add `--filter=<text>` after the `--` in the desktop command above, or `?--filter=<text>` to the page address in the browser. It runs the tests whose `Class.Method` name contains the text.

### CI execution

`ci-build.yml` first builds and packs the library for all its targets in an independent build job. WinUI, Uno Desktop, WebAssembly, Android, and iOS test jobs depend on that build and then run in parallel. NuGet publishing waits for the build and all five test jobs to pass. Each Uno job fails if the test host reports failures, executes no tests, or does not finish.

WebAssembly tests use Uno's browser DOM renderer and run in headless Chromium. The Skia browser renderer in the pinned Uno version throws during startup before a window is available; Desktop, Android, and iOS retain Skia. After building the Release WASM target, run:

```powershell
cd tests\WinUI.TableView.Tests.Uno
npm ci
npx playwright install chromium
npm run test:wasm
```

Android and iOS jobs build Debug test apps and execute them on a tablet emulator/simulator. With the matching app built and Android's `adb` or macOS's `xcrun` available, run `python tests/WinUI.TableView.Tests.Uno/ci/run_mobile_tests.py android` or `python3 tests/WinUI.TableView.Tests.Uno/ci/run_mobile_tests.py ios`. The iOS job pins the .NET 10.0.100 workload set and Xcode 26.0.1 and uses an iOS 26.0 iPad simulator.

The Android test app embeds managed assemblies in its APK, including in Debug, so it can run after a standalone `adb install` without IDE fast deployment. Its native application creates the Uno test host and supplies the splash screen's AppCompat theme. The iOS test app enables the SDK's required `PublishTrimmed` pipeline but uses `MtouchLink=None` to preserve all assemblies and reflection-discovered tests.

CI passes `-p:UnoTestTargetFramework=<framework>` to limit restore and build to that Uno target without changing the library's target frameworks. Console logs and WASM JUnit results are uploaded as job artifacts.

---

## 🧪 Testing Dev Packages

For every pull request, the CI build packs a dev package and attaches it to the workflow run as the **NuGet Packages** artifact. Download it from the run's summary page in the Actions tab to test your changes before they are merged. The package includes the native part C++ apps use.

After a pull request is merged, the build of `main` publishes its dev package to NuGet.org once all test jobs pass.

**Version Format:** `0.0.{buildnumber}-dev` (e.g., `0.0.1234-dev`)

---

## 📝 Code Style

- Follow the existing coding conventions and structure.
- Write clear, concise commit messages.
- Include comments where necessary.

---

## 💙 Thank You

Thank you for being a part of the WinUI.TableView community. Every contribution counts!

---

## Datgel fork: publishing `Datgel.WinUI.TableView`

This fork (`Datgel/WinUI.TableView`) repacks upstream plus Datgel's patches as
**`Datgel.WinUI.TableView`** on the internal `datgel-github` feed
(`https://nuget.pkg.github.com/Datgel/index.json`), which Datgel.Hub restores from.
The working branch is `datgel/v<X.Y.Z>-patched` (today `datgel/v1.5.0-patched`); fork
PRs target it, never `main` (which mirrors upstream).

**Two lines side by side (DH-2969, 2026-11-17; Uno 7 line re-cut on upstream v1.5.2 2026-11-19):**

| Line | Base | Uno / WinAppSDK | TFMs | Versions |
|---|---|---|---|---|
| `datgel/v1.5.0-patched` | upstream v1.5.0 | Uno 6 / WinAppSDK 1.8 | net8/9/10 (+ `-windows`) | 1.5.0.x (Hub until it adopts Uno 7) |
| `datgel/v1.5.2-patched` | upstream v1.5.2 (re-cut 2026-11-19, DH-2969) plus the fork patches of the DH-2825 re-cut and DH-5839 | Uno 7 / WinAppSDK 2.x | `net10.0`, `net10.0-windows10.0.19041.0` | 1.5.2.x |
| `datgel/v2.0.0-patched` | upstream v2.0.0 (cut 2026-12-26, DH-8706); the table is no longer a `ListView` | Uno 7 / WinAppSDK 2.x | `net10.0`, `net10.0-windows10.0.19041.0` | 2.0.0.x |

The version's `X.Y.Z` picks the line, so a 1.5.2.x tag can only publish an Uno 7 build and a
1.5.0.x tag only an Uno 6 one. A line's first version has no same-line package on the feed, so its
`lib/` layout is compared with the other line's and a difference is a warning, not a failure.
A fix that both lines need is made twice (one PR per line). `datgel/v1.5.1-patched` (cut on
upstream main after v1.5.1) was superseded by the v1.5.2 re-cut before anything was published from it.

Publishing is done by `.github/workflows/datgel-publish.yml` (DH-2508), never from a dev box.

**Cut a release** once the fork PR is merged into `datgel/v<X.Y.Z>-patched`:

```powershell
git fetch origin
git tag datgel-v1.5.0.7 origin/datgel/v1.5.0-patched   # next free 4th part
git push origin datgel-v1.5.0.7
```

Then bump `Datgel.WinUI.TableView` in Hub's `Directory.Packages.props` to that version.

What the workflow enforces:

- The version is explicit and 4-part (`Major.Minor.Build.Revision`, optional `-prerelease`);
  `X.Y.Z` must name a `datgel/vX.Y.Z-patched` branch, and the commit must be on it.
- A version already on the feed is refused before anything is built - versions are immutable.
- The package is packed the way every earlier version was: a separate
  `dotnet restore -p:Configuration=Release`, then VS MSBuild `-t:Pack`
  (`dotnet pack` cannot build the `-windows10.0.19041` TFMs), with `PackageId`,
  `Version` and the fork's `RepositoryUrl` overridden.
- The `lib/` file set must equal the newest published version's (21 files today) unless
  `allow_layout_change` is set; dependency-group changes are reported as warnings.
- After the push it downloads the package back from the feed and requires the SHA-256 to
  match what was packed, then prints the feed's version list.

**Dry run** (nothing pushed): every PR into `datgel/v*-patched` runs it. It packs, checks
the package, and proves the workflow token can still publish by re-pushing the newest
version already on the feed and requiring `409 Conflict`.

A manual run (`workflow_dispatch`, `version` + `push` inputs) is also defined, but GitHub
only offers it once the workflow file is on the repository's default branch (`main`, the
upstream mirror), so the tag is the release path.

Tags are `datgel-v*`, never `v*`: upstream's `cd-build.yml` publishes `v*` tags to nuget.org.
The assembly is **strong-named** with the committed `src/Datgel.WinUI.TableView.snk` (2048-bit,
public key token `1be46287a3c9dbc5`) in every configuration, and the workflow refuses a package
whose DLLs lack that token (DH-2532). The test project is signed with the same key, which is why
`InternalsVisibleTo` names the full public key. It is not Authenticode-signed, and it is never
obfuscated (a WinUI/XAML assembly). Versions up to 1.5.0.6 were not strong-named.
