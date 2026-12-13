# Verification

Dated entries describe the revision tested. Older executable names, commands,
and implementation references below are historical, not current instructions.

## Current test tiers

- `build.cmd test` / `./build.sh test`: routine fast Rust core/SDK, native CLI
  metadata/smoke, documentation and catalog checks. Uses unoptimized, isolated
  bootstrap output. Compiler integrations, process/consumer workflows and
  installer/release acceptance are excluded; .NET/Go/doinstall are not required.
- `test-all`: complete prior gate with inspected release build, all native
  integration suites, C#/Go execution and SDK tests, prebuilt-tool installer
  acceptances, release checks, formatting/lint, docs and catalog. CI and release
  promotion require this tier; use it for affected cross-language/build/tooling
  changes and periodically during development.
- `test-sdks`, `test-go`, and focused Cargo/.NET tests: targeted integration
  feedback. Standalone `verify` still requires a prior inspected release build;
  a fast `test` pass cannot supply that prerequisite.

Complete verification prints named phase starts and elapsed times. Some tests
deliberately trigger errors such as ambiguous target names; the final test
summary and exit status determine success, rather than isolated error text.

Development scratch belongs below the cleanup-excluded `/tmp/_code` root.
On Unix, use a real directory owned by your account with no group or other
write access. The launcher and CLI refuse unsafe roots without changing their
permissions. On shared hosts, set `DOTASK_DEV_TEMP_ROOT` to a private directory
under a trusted parent before invoking the launcher.
The launchers supply that process-local temp root to all children; nested
launchers reuse it. Cargo output mirrors the checkout path under this root;
`.NET` output follows the user-level MSBuild policy. C# fixtures, native snapshots,
TRX reports, task compiler caches and staging also remain protected. Before
direct Cargo/.NET tests, set TEMP/TMP (Windows) or TMPDIR (Unix) to that root.
Keep supplied prebuilt tools there too. No persistent environment setting changes.
Finished application and package inventories are delivered to
`artifacts/releases/<os>-<arch>/`; caches and intermediates stay external.
Native installer fixtures use the physical spelling behind the protected root
because DoInstall refuses junctions in installation/extraction paths.

## Protected generated output and delivery (2026-11-13)

Windows x64 passed `build.cmd test` (72 fast cases plus docs/catalog) and the
native build/tests from `build.cmd test-all --doinstall-tools PATH` (111 cases,
including compiler integration). After correcting staging/fixture-path issues,
standalone `build.cmd verify --doinstall-tools PATH` completed the remaining gate:
Rust SDK/release checks, both prebuilt-tool Go installer acceptances, all 395
C# tests with no failures/skips, task formatting, docs, catalog and whitespace.
The C# phase took 246.7 seconds including build/restore. This was a resumed
complete gate, not one uninterrupted successful `test-all` invocation.

`build.cmd stage-build --deliver` copied the inspected native command/helper,
license and all three SDK inventories into `artifacts/releases/windows-x64/`.
Delivered hashes matched the inspected staging inventory, and the delivered CLI
executed the basic example. Repeating delivery preserved every existing package
and checksum file. A real Windows junction in an SDK destination was refused
without writing into its target. Native file-action regressions also covered
root aliases and refusal of links beneath the declared root.

`build.cmd create-dotask-installer --reuse-build --doinstall-tools PATH` passed
portable extraction/consumer execution, self-extracting installer creation,
temporary install/run/uninstall, private-content inspection and persistent-PATH
checks. Delivered SHA256SUMS verified. Cargo target/build directories and evaluated
MSBuild bin/obj/publish paths remain beneath `/tmp/_code`. Actionlint 1.7.11 and
Bash syntax checks passed. Git Bash needed execution outside the local sandbox
because its signal pipe was denied there. Native Linux/macOS execution was not
run locally; their existing CI gates remain the platform evidence requirement.

## Fast/full split timing (2026-10-29)

Windows x64 passed the 66-case fast tier plus documentation/catalog checks in
4.51 seconds with cached outputs, including launcher/bootstrap/staging (3.1
seconds inside the task). The first compile of the new unoptimized profile took
32.86 seconds including those checks. Fast verification does not invoke .NET,
Go or prebuilt installer tools and does not replace the inspected release build.

Complete native build/tests and the final complete `verify` phase passed,
including all 386 .NET tests with zero failures/skips, both prebuilt-tool Go
installer acceptances, SDK/release checks, strict lint/format, docs, catalog and
whitespace. Regressions cover fast selection/failure/release-output isolation,
mandatory complete-CI commands, full-gate forwarding/failures, and protected
child-temp propagation/default path length. A long/short prefix comparison
confirmed two shared-task persistence errors only with the longer Windows
prefix; the short excluded root passes the same assertions. Persistent temp
settings and evaluated Cargo/MSBuild output paths are unchanged.

The successful .NET integration phase took 214.4 seconds, with about 210 seconds
in test execution. The helper and test assemblies were already up to date for
restore/build. The per-case TRX report shows what the integration work includes:

| Case | Elapsed |
| --- | ---: |
| Complete-gate option forwarding and failure fixtures | 54.02 s |
| C# recorded-installer workflow | 28.61 s |
| Self-extracting package/install/launch/uninstall workflow | 28.55 s |
| Rust/C# nested calls, snapshots and cycles | 28.29 s |

Cases can overlap; these durations are not additive. `test-sdks` prints the
protected TRX location for each run. Native Linux/macOS acceptance was not run.

## Go tasks and bundled SDK (2026-10-23)

Windows x64 passed the complete gate using installed Go 1.26.6 and the existing
checksum-pinned doinstall v0.1.1 Windows tools, supplied through the command-line
option rather than an inherited tools variable:

```powershell
.\build.cmd test --doinstall-tools C:\tmp\dotask-release-pinned-tools-20261021\tools
```

The gate passed 106 Rust cases, 328 .NET Release tests, the standard-library Go
SDK tests, strict Clippy, Rust/Go formatting, required docs, catalog freshness and
Git whitespace. The generic native phase excludes one fixture requiring explicit
prebuilt tools; required `test-go` invokes that fixture separately and checks
that Cargo did not replace the inspected native executables. The 106 total
includes that successful explicit invocation. All 49 focused integration cases
also passed, including Go/Rust/C#/Go nesting and direct/nested Go cancellation
with uncooperative descendants and context cleanup. Actionlint 1.7.11 passed.

Dedicated physical CLI/helper/Go-SDK fixtures used a PATH containing only the
installed Go tools and native Rust/Cargo/.NET traps. They exercised Go orchestration
calling the precompiled creator, which called a Go staging task before native
self-extracting assembly. Artifact creation, return, recording, finding, launching
and post-assembly failure protection passed without invoking a forbidden tool.
The fixture had neither a Rust SDK nor a .NET helper. Hostile consumer Go module,
workspace, flags, target and cache settings (including GOCACHEPROG=cargo) did not participate; task/support/SDK
changes, concurrent compilation, missing/unsupported compiler diagnostics,
Unicode/empty/quoted arguments, process exits and shared helper relocation were
covered. No generated manifests or binaries appeared in consumer source.

Local `create-dotask-installer --reuse-build` acceptance produced a portable ZIP
and self-extracting setup. Both actual deliveries passed Go/Rust/C#/YAML task
execution and native downstream packaging; temporary install/uninstall left
persistent PATH and active installations unchanged. Inventory, privacy and
checksum checks passed. The staged Go example printed `Hello, Go developer 日本語!`.
Cargo target/build and evaluated .NET output/intermediate/publish paths remained
external. Package version stayed 0.1.3; gostatic was not modified.

Go 1.22 is the declared SDK/compiler minimum; local execution used Go 1.26.6.
Native Linux/macOS acceptance was not performed in this run. The macOS fixture
allows its built-in codesign utility while keeping forbidden language-tool traps
first on PATH. CI provisions a pinned Go compiler explicitly; consumer execution
never provisions one. No push or publication occurred.

## Cancellation probe readiness and cleanup (2026-10-23)

A Windows CancellationKillsTheStartedProcess run failed in TestProject.Dispose.
A surviving Probe.dll process matching the reported failed fixture, with its test
host already exited, confirmed that the test left a child holding its temporary
working directory. The fixture's deletion error masked the earlier test failure.
The original test polled File.Exists before reading/parsing a PID written directly
to that path; an incomplete read or another readiness failure could skip
cancellation. The existing process runner already kills and awaits the child
when cancellation is requested.

The test now publishes complete markers by rename and always cancels/awaits the
runner in finally before fixture disposal. Its added early-failure case deliberately
exposes an empty PID marker while the child is alive, verifies the original
FormatException survives, and verifies the child has exited before directory
cleanup. Fixture deletion remains strict: no retry or suppressed IOException
hides a leaked child.

Both normal and incomplete-marker cases passed 20 consecutive focused runs
(40 cases), using:

    dotnet test dotask.slnx -c Release --no-build --no-restore --nologo -m:1 -nr:false --filter FullyQualifiedName~CancellationKillsTheStartedProcess

The full Windows build.cmd test gate then passed 98 Rust tests and 324 .NET
Release tests, strict Clippy, task formatting, docs, catalog freshness and whitespace.

## Precompiled installer creator (2026-10-23)

Windows x64 passed build.cmd test: 98 Rust tests and 323 .NET Release tests,
strict Clippy, task formatting, documentation, catalog freshness and whitespace.
The four new compiler-free creator cases also passed a focused rerun after
strengthening the post-assembly failure assertion:

    dotnet test dotask.slnx -c Release --nologo -m:1 -nr:false --filter FullyQualifiedName~NativeCreatorBuildsGathersRecordsAndInstallsWithoutLanguageSdks

Those cases use a standalone physical CLI/helper distribution with no SDK files.
PATH contains only prebuilt doinstall tools and SDK overrides point to missing
locations. They cover ordinary/self-extracting assembly, explicit tools/discovery,
a nested working directory, Unicode paths, target settings/defaults, immutable
nested context, deterministic build metadata, disabled steps, recursive gathering,
custom filenames, validation, temporary install/uninstall, collision refusal,
and preservation of the successful-build record after a final packaging failure.
Existing SDK integration cases still verify nested InstallerArtifact returns.

build.cmd create-dotask-installer --reuse-build --output NEW_EXTERNAL_DIRECTORY
passed with the existing checksum-pinned doinstall v0.1.1 tools. Portable ZIP
and self-extracting payload inventories/hashes match and include the native
dotask-doinstall-create-installer helper. Both the portable CLI and a temporarily
installed dotask command shim created a downstream installer with Cargo/Rust and
.NET unavailable on PATH. Nested declarative preparation, actual artifact
recording, installer validation, install/uninstall, binary privacy scans,
checksums, and unchanged persistent user/machine PATH checks passed.

Debian 13 x64 passed 82 native CLI/helper tests and strict all-target Clippy:

    cargo test --package dotask-cli --locked -- --skip published_csharp_tasks_compile_with_native_host_without_execution
    cargo clippy --package dotask-cli --all-targets --locked -- -D warnings

The changed Unix bootstrap also passed ./build.sh help _/doinstall/create-installer,
building and staging both native executables without .NET.

The one filtered test requires .NET, which is absent from this Linux environment;
a complete Linux SDK/release gate is not claimed. A separate native acceptance
copied the prebuilt CLI/helper and an existing matching doinstall v0.1.0 tools
archive into temporary directories. With PATH restricted to those native tools
and invalid SDK overrides, declarative preparation/gather/self-extracting assembly,
deterministic version/stamp, validation, payload comparison, temporary
install/uninstall, and unchanged shell-profile hashes passed. Direct __exec
operation 3 and a separate symlink entry point both returned a valid invocation-local
InstallerArtifact after nested tasks, without a source compiler. No doinstall source builds or downloads were
performed.

Evaluated Windows Cargo target_directory/build_directory remain
C:/tmp/_rust/dotask/target; Linux uses /tmp/_rust/dotask/target.
Evaluated .NET BaseOutputPath, BaseIntermediateOutputPath and PublishDir remain
under C:/tmp/_dotnet. Canonical/installed declarative adapters match byte for byte;
the catalog and tracking now reference only the .task entry, with no old Rust
creator or source support file. Windows/Linux release assembly enforces helper
inventory, and Linux checks executable mode and the glibc 2.35 baseline for both
native executables.

This run did not repeat Ubuntu 22.04 release packaging or macOS acceptance.
Hosted Actions, pushing and publication remain unperformed. The package version
remains 0.1.2; active installations were unchanged.

## Main-push native release automation (2026-10-21)

Windows x64 `build.cmd test` passed 96 Rust tests (CLI, SDK and release driver)
and 319 .NET Release tests, strict Clippy, formatting, docs, catalog freshness
and whitespace checks. Native portable ZIP and self-extracting installer
acceptance passed with doinstall v0.1.1's checksum-verified published tools.
Both representations ran Rust, C# and YAML tasks with fresh external caches and
source SDK overrides removed, used the declarative adapter to package a second
application, exercised the Rust installer artifact adapter, installed/uninstalled
in temporary roots, and left persistent user/machine PATH unchanged. Their
expanded payload inventories/hashes matched and passed ASCII/UTF-16 privacy scans.

Ubuntu 22.04 x64 / glibc 2.35 passed `./build.sh test`: 98 Rust and 319 .NET
Release tests plus the same required checks. Acceptance ran natively in a Docker
container with init for normal orphan-process reaping. Its extracted tar.gz and
self-extracting installer passed the same portable/installed SDK, downstream
package/install/uninstall checks. The native command retains mode 0755. Evaluated
Cargo target/build paths remain `/tmp/_rust/dotask/target`; .NET evaluated
output/intermediate/publish remain under `/tmp/_dotnet`.

The collector accepted both real platform outputs and all seven combined asset
checksums passed. It refused publishing these dirty-source review builds before
creating output. Clean hosted CI rebuilds the committed version for publication.
Windows packaging was exercised through the native cmd workflow step, including
quoted output paths. Updated publisher/shell boundary tests pass on both systems.

Release-driver tests cover unsafe/duplicate archive paths, links, executable
modes, malformed self-extracting footers, private paths/credential patterns,
stable version validation, and collection failures for wrong commits, dirty
source, unpinned tools, missing files and tampering. Actual publisher shell tests
use a fake GitHub CLI and cover new/existing releases, commit/version conflicts,
incomplete drafts, network failures, metadata mismatch and failed uploads. No
real tags or releases are created by those tests. Actionlint 1.7.11 passed.

Clean Linux verification exposed two pre-existing assumptions: missing .NET SDK
guidance depended on a previously staged helper, and outer-workflow timeout probes
inherited the repository runner's Unix process-group owner. Execution now checks
the shared SDK prerequisite first; standalone probes clear inherited group owners
without weakening nested cancellation/timeout policy.
Console-control tests run in a nonparallel collection so they cannot cancel an
unrelated installer integration test during the gate.

Evaluated Windows Cargo target/build paths remain `C:/tmp/_rust/dotask/target`;
.NET output/intermediate/publish remain under `C:/tmp/_dotnet`. The committed CLI
version stays 0.1.2. GitHub-hosted workflow execution, local macOS acceptance,
main promotion, pushing and actual publication have not been performed here.

## Shared local task flow and stable CLI version (2026-10-21)

`build.cmd create-dotask-installer --doinstall-tools <verified-v0.1.1-tools>`
passed on Windows x64: 87 Rust tests and 319 .NET Release tests, strict Clippy,
task formatting, required docs, shared catalog freshness and Git whitespace.
The Windows tools archive SHA256 was
`1f80fcf8289e071a48654e58755cc6d5a15753ebf8e06b4990df07610021455d`.

Shared Rust acceptance covers absent/successful/failing verify hooks, disabling
the hook, ambiguity, invalid metadata and recursion, plus literal arguments,
unchanged package versions and refusal of modified inspected executables.
Repository orchestration checks require each extra verification stage, forward
configuration/tool paths, preserve exit codes and prevent rebuilding/recursion.
Bootstrap tests prove successful and failed bootstrap compilation preserve an
existing release artifact. Test-built executables are inspected after Cargo's
dev-dependency feature unification before their hashes can be used for staging.

The self-extracting installer was created outside source from the inspected
binary, full Rust/.NET SDK layout and matching license. The local install task
selected its successful-build record, installed into temporary app/bin roots,
and ran both Rust and C# tasks with a fresh cache and no source SDK overrides.
Installed version/build time matched the packaged binary. Temporary uninstall
passed, and persistent user/machine PATH stayed unchanged. Doinstall correctly
refused a junction-containing extraction destination; successful acceptance used
the actual system temporary directory. No active installation was changed.

`build.cmd run --args '[\"--version\"]'` built/scanned/staged once and printed
the SemVer/build-time identity. `update-version --dry-run` previewed 0.1.0 to
0.1.1 without changing either version file. Conflicting source/prebuilt tool
options and a source-local staging path failed without creating output or
altering the prior installer record. Actionlint 1.7.11 passed the retained
Windows/Linux/macOS verification workflow. Native Linux/macOS/ARM64 execution
was not performed locally. Cargo target/build directories evaluate under
C:/tmp/_rust/dotask/target; .NET output/intermediate/publish stay under
C:/tmp/_dotnet. The package version remains 0.1.0.

## Reusable Rust task catalog (2026-10-20)

`build.cmd verify --doinstall-tools <verified-v0.1.1-portable-tools-directory>`
passed on Windows x64: 319 .NET Release and 86 Rust/native tests, formatting,
strict Clippy, documentation, catalog freshness and Git whitespace checks.
The supplied Windows tools archive came from doinstall's v0.1.1 release and
matched its published SHA256SUMS. Cargo target/build directories remain under
C:/tmp/_rust/dotask/target; evaluated .NET output/intermediate/publish paths
remain under C:/tmp/_dotnet.

Five Rust catalog tests use this checkout's CLI/SDK, normal add/sync management,
and disposable projects. They cover dependency closure, shared support/README
ownership, unchanged no-op tracking, refusal to overwrite edits on upstream
updates, execution without catalog/cache availability, build/run/test version
preservation, explicit patch/minor/major preparation, literal application
arguments/exit codes, and stopping after Clippy/private-content failures.
Source-helper unit cases cover strict versions, source bytes, UTC dates and
UTF-8/UTF-16 privacy markers. Managed copies remain byte-identical after builds.

No active installation, persistent PATH or application package version changed.
Native Linux/macOS/ARM64 acceptance of this task group is not claimed here.

## Downloaded text and blank Markdown bodies (2026-10-18)

`build.cmd verify --doinstall-tools
C:/Users/kodyb/AppData/Local/Programs/doinstall/app/0.1.0-26289-1952` passed on
Windows x64: 319 .NET Release and 81 Rust/native tests, formatting, clippy,
documentation, catalog freshness, and Git whitespace checks. Cargo output remains
under C:/tmp/_rust/dotask/target and evaluated .NET output/intermediate/publish
paths remain under C:/tmp/_dotnet.

Twelve native HTTP/workflow tests and six frontmatter unit tests cover UTF-8
text, explicit Windows-1252 fallback, optional 404 versus server errors,
pagination refusal, typed body-content references, nonblank-body preservation,
ATX/Setext removal without deleting fenced examples, UTF encodings/CRLF,
disabled filenames, stale hashes, and byte/mtime no-op repeats. Consumer fixtures
also exercised the complete static-site rebuild, skipped README requests for
authored/commented bodies, missing READMEs, and edits made during a download.

No active installation, PATH change, publication, or push occurred. Native
Linux/macOS/ARM64 execution remains unverified.

## Dotask self-extracting delivery (2026-10-16)

`build.cmd create-dotask-installer` passed doinstall's full verification and
dotask's full gate on Windows x64: 319 .NET Release and 75 dotask Rust/native
tests, formatting, clippy, documentation, catalog freshness, and whitespace.
The recipe forwards the matching staged builder, runtime, and launcher template
to the existing self-extracting assembly task. Evaluated .NET outputs remain
under C:/tmp/_dotnet and Cargo under C:/tmp/_rust/dotask/target.

The generated delivery directory contained only `dotask-setup-v<version>-se.exe`.
The configured `install` task selected that launcher and passed `--validate`
with explicit retained extraction. Separate temporary-root installation,
installed-command launch, SDK payload checks, and retained-engine uninstall
passed; the extracted payload remained available. Persistent user and machine
PATH values were unchanged. No active installation or push occurred. Native
Linux/macOS/ARM64 acceptance of this recipe change remains unverified.

## Installed doinstall builder discovery (2026-10-16)

`build.cmd verify --doinstall-tools C:/tmp/doinstall-self-install-tools` passed
319 .NET Release tests and 75 Rust/native tests on Windows x64, plus formatting,
clippy, documentation, catalog freshness, and Git whitespace checks. Both
directory and self-extracting GUI workflows passed with no doinstall settings
and only the prebuilt builder added to the child process's PATH. Explicit tool
selections still passed. Sources and installed creator copies match after
tool-managed sync; the catalog/tracking hashes were regenerated.

Separate acceptance installed doinstall's own self-extracting package into
temporary roots, exposed its builder command shim only to the test child, and
ran the documented consumer recipe without project tool-path settings. The
creator queried real sibling runtime/template paths, created and recorded a
self-extracting application installer, and validation passed. The temporary
tools were uninstalled; persistent user/machine PATH values were unchanged.
The self-installer itself is owned and verified by the separate doinstall
repository. No active installation, publishing, push, or remote CI run occurred;
the new pinned doinstall dependency must be published before CI can fetch it.
Cargo and evaluated .NET outputs remain external. Native Linux acceptance of
this adapter change is unverified; macOS/ARM64 testing is deferred.

## Composable HTTP/JSON project-page workflows (2026-10-16)

`build.cmd verify --doinstall-tools C:/tmp/dotask-se-tools` passed on Windows x64:
317 .NET Release tests, 75 Rust/native tests, formatting, clippy, documentation,
catalog freshness, and whitespace checks. Evaluated MSBuild output/intermediate/
publish directories remain under C:/tmp/_dotnet; Cargo remains under
C:/tmp/_rust/dotask/target.

On Windows x64, eight native HTTP/workflow integration tests and four focused
frontmatter unit tests passed. The documented GitHub task executed against local
HTTP fixtures without language tools on PATH. Coverage includes encoded queries,
pagination, failed later pages, redirects/cross-origin links, repeated links,
size/page limits, timeouts, metadata-only help, typed JSON filtering/projection,
lexical nested loops, reserved field/placeholder names, child task calls, and
uninterpreted referenced data. Existing native declarative tests also passed.

File coverage verifies creation, field ownership policies, ID mismatch refusal,
unknown fields/comments/body preservation, quoted timestamps, explicit nulls and
false values, no-op bytes/mtime, CRLF, UTF-8 BOM, UTF-16 LE/BE, and refusal of
unsupported source layouts. These are atomic per-file edits, not batch rollback.

A live GitHub run created 58 public non-fork project pages in a disposable
directory. A second run preserved an authored fixeol summary/comment, screenshot,
Markdown notes/image, exact file bytes, and modification time. Sixty-eight local
Markdown link targets and 32 anchors passed checks. No website checkout, active
installation, or user PATH changed. Native Linux/macOS/ARM64 execution remains
unverified; repository renames in this example require manual filename changes.

## Self-extracting doinstall shared adapters (2026-10-16)

On Windows x64, `build.cmd verify --doinstall-tools C:/tmp/dotask-se-tools`
passed all 317 .NET Release tests and 63 Rust/native tests, formatting, clippy,
documentation, catalog freshness, and Git whitespace checks. The tools were
explicitly built/staged from the separate doinstall checkout; the CI source pin
is `1a1567568393f6557c597bd2b618f4bd75ecf7fc`. No CI run or push was performed;
that dependency must be published before remote CI can fetch it.

Both declarative assembly tasks ran with no Cargo/.NET SDK on PATH, using either
an explicit builder path or PATH lookup. Tests covered result JSON, new delivery
names, retained extraction, matching YAML, missing tools, invalid templates, and
refusal to replace an existing package. The Rust creator consumed the builder's
actual FilePath for directory and self-extracting custom-named GUI packages.
Generic install, application launch, and temporary shortcuts passed; retained
uninstall then worked after removing the original package. A later packaging failure or absent
result preserved the preceding successful-build record. Omitted optional runtime
lists stayed absent rather than becoming null YAML.

The complete standalone and dotask build/gather documentation recipes both
created, extracted, and validated launchers in disposable projects. Shared
sources/copies matched after tool-managed sync/add; catalog and tracking hashes
were regenerated. Scoped .NET whitespace formatting and 31 local Markdown
links/anchors passed. Cargo outputs remain under C:/tmp/_rust/dotask/target and
C:/tmp/_rust/doinstall/target; evaluated .NET bin/obj/publish paths remain under
C:/tmp/_dotnet. No active installation or user PATH changed. Native Linux/macOS/
ARM64 execution of these adapter changes remains unverified.

## Existing-installer selection and guided setup (2026-10-14)

On Windows x64, `build.cmd create-dotask-installer` completed the whole local
workflow: doinstall's 100 Rust tests at source revision `e5b14d0`, dotask's full
gate with 312 .NET Release tests and 59 Rust tests, rustfmt/clippy, documentation,
catalog freshness, whitespace checks, and actual packaging. The redundant local
`create-installer` wrapper is gone. Canonical and installed shared sources match,
with tool-managed tracking and regenerated catalog hashes.
An earlier overlapping smoke check held the live Cargo executable and blocked
packaging on Windows; the sequential bootstrap rerun above passed.

Eight focused .NET installer/adapter tests and nine SDK unit tests passed.
Coverage includes creation under an arbitrary task name, absence of implicit
creation during install, numeric versions/prereleases, equal-version ambiguity,
bounded matching/discovery, explicit successful-build records, changed/unknown
state refusal, exact argument tokens and failure propagation. Guided setup tests
cover save/decline/EOF, placeholders, noninteractive guidance, concurrent edits,
legacy configuration conflicts, and source-preserving insertion including empty
`settings: {}` from initialization. Separate .NET whitespace formatting and 82
local Markdown links/anchors passed. Evaluated MSBuild output/intermediate/
publish paths remain under `C:\tmp\_dotnet`; Cargo remains under
`C:\tmp\_rust\dotask\target`.

The generated package `dotask-0.1.26287.1803-3d4e6d6-dirty` passed its runtime
`--validate` check. Its successful-build digest matches the installer and its
shipped Rust installer module matches source. The payload excludes doinstall and
its builder. A copied complete dotask command ran the project's configured
`install` with explicit temporary app/bin roots and `add-to-path=false`.
The installed command launched and used its shipped C#/Rust SDKs to write/read
the same build record from a consumer project under a Windows junction ancestor.
Parameterless consumer `install` ran a harmless native fixture using defaults;
both project configuration and build records remained byte-identical. User PATH
was unchanged by installation. The retained uninstaller removed the temporary
app and launcher; its temporary running-engine copy was removed after exit.

Real Windows terminal sessions confirmed discovery, template suggestion,
confirmed save/use, and missing-installer placeholder creation. Comments, UTF-8
BOM, CRLF and absent final newline survived. The placeholder requires editing;
an unattended retry failed without launching or changing it. Current-workflow
temporary tool staging was removed; pre-existing unrelated temporary files were
preserved. Native Linux/macOS/ARM64, elevated UAC/MSI interactions, and remote CI
acceptance remain pending. No active installation, publication or push occurred.

## Declarative archive tasks (2026-10-13)

On Windows x64, `build.cmd verify --doinstall-tools C:/tmp/_rust/doinstall/target/release`
passed 311 .NET Release tests and 39 Rust tests, rustfmt/clippy, docs, catalog and
Git whitespace. All 35 focused archive/process tests and the separate .NET
whitespace-format check, 43 local Markdown links/anchors and final verify-docs
passed. MSBuild output/intermediate/publish remain under
`C:\tmp\_dotnet`; Cargo's evaluated target directory remains
`C:\tmp\_rust\dotask\target`.

Coverage exercises both declarative archive formats, canonical parent/name
references, nested invocation, Unicode/spaces, existing/nested/invalid sources,
archiver failures with partial staging, success without output, racing destination
creation, cleanup, and invalid metadata. Native file-publication tests cover
ordinary-file requirements, no-overwrite publication, directory creation guards,
and Windows case-insensitive source boundaries. Unix-only regressions cover linked
parents and native non-UTF-8 path names; they require a Unix gate and are not
claimed as locally executed.

Real 7-Zip 26.02 created and extracted both ZIP and 7z with the named source folder
and Unicode payload intact. Acceptance used a copied native CLI without SDK
files and PATH limited to the archiver directory. Existing archives retained their
hashes after refused updates, direct nested destinations were refused before
creating source directories, and a Windows junction into the source could not
bypass that guard. Successful creation removed staging. Shared/canonical copies
and catalog hashes match; only archive entries changed in the shared catalog.
Native Linux/macOS/ARM64 acceptance remains pending. No active installation,
publication or push occurred.

## Separately supplied doinstall tools (2026-10-12)

On Windows x64, `build.cmd verify` passed 292 .NET Release tests and 34 Rust tests,
rustfmt, clippy, required docs, catalog freshness and Git whitespace. The separate
`dotnet format dotask.slnx whitespace --no-restore --verify-no-changes` check and
72 local Markdown links/anchors passed. Evaluated MSBuild output/intermediate/
publish paths remain under `C:\tmp\_dotnet`; Cargo's evaluated target directories
remain `C:\tmp\_rust\dotask\target` and `C:\tmp\_rust\doinstall\target`.

Focused native tests run `assemble.task` with a standalone CLI, no SDK files,
and PATH containing only prebuilt doinstall tools. Both the default builder
command and an explicit executable path work. Coverage includes Unicode/spaces,
root-relative paths from a nested invocation, metadata-only help, missing-tool
failure, and collision refusal without overwriting the completed package. The
existing consumer build/gather/install/launch/retained-uninstall test now uses
tool settings and declarative assembly through tool-managed shared copies.

Local acceptance used the latest executable sources at doinstall `65a2d2b`.
Its subsequent adapter-only cleanup is committed as `42679e4`; executable sources
are unchanged. A separately staged matching pair created dotask's installer while
`DOINSTALL_SOURCE` pointed to an unavailable checkout. The packaged runtime hash
matched the supplied runtime; the app payload contained dotask/SDK helpers and no
doinstall tools. Package validation, temporary installation and command launch
passed. The installed dotask command added the shared adapter using an isolated
local catalog/cache and created another native application's installer without
a source-build dependency. That package installed and launched successfully.
Both retained uninstallers removed their temporary installations. User PATH was
compared before/after and remained unchanged.

CI explicitly prepares the separate tools before the dotask gate and packaging.
Its pin is the newest remotely available doinstall commit,
`db11b9e3401e770ab4d491b10aa79ff5501403e1`; later local commits are unpublished.
Native Linux/macOS/Windows ARM64, remote CI and interactive-terminal acceptance
remain pending. No active installation, publication or push occurred.

## Declarative text normalization (2026-10-12)

On Windows x64, `build.cmd verify` passed 290 .NET Release tests and 34 Rust tests,
rustfmt, clippy, required docs, catalog freshness and Git whitespace. The separate
`.NET` whitespace-format check, all six focused text/format tests, 32 local
Markdown links/anchors and `git diff --check` passed. Evaluated MSBuild output,
intermediate and publish directories remain external under `C:\tmp\_dotnet`;
Cargo's evaluated target directory remains `C:\tmp\_rust\dotask\target`.

Native regression coverage asserts all three process argument lists, exact file
patterns/exclusions, LF/CRLF selection, project-root cwd from a nested invocation,
failure exit codes, stopped subsequent passes, missing-tool failure, metadata-only
help and invalid option rejection. The formatter integration test calls a YAML
process task, skips it during verification and propagates its failures.

Real fixeol 3.21 acceptance in temporary projects passed for UTF-16 to UTF-8
conversion, LF/CRLF, `Makefile`, forced batch CRLF and unchanged excluded files.
Those checks used a standalone native dotask without SDK files and only fixeol
on PATH. Only the text/fixeol entry changed in the shared catalog; no repository
copy of this task was installed. Doinstall/Inno sources were untouched.
Native Linux/macOS/ARM64 acceptance remains pending. No active installation,
publication or push occurred.

## Declarative process tasks (2026-10-11)

On Windows x64, `build.cmd verify` passed 286 .NET Release tests and 34 Rust tests,
rustfmt, clippy, required docs, catalog freshness and Git whitespace. The separate
`dotnet format dotask.slnx whitespace --no-restore --verify-no-changes` check passed.
Focused process/Git/cancellation coverage passed all 22 cases.
Final `build.cmd verify-docs`, `git diff --check` and 86 local Markdown
links/anchors passed. Evaluated MSBuild output/intermediate/publish paths remain
under `C:\tmp\_dotnet`; Cargo's evaluated target directory remains
`C:\tmp\_rust\dotask\target`.

Coverage includes literal argument boundaries (empty strings, quotes, backslashes,
newlines, Unicode and shell-like text), root-relative cwd from nested invocations,
parameter/setting references, boolean conditions/defaults, strict malformed YAML,
failure exit codes and stopped subsequent steps. Native Ctrl+C coverage includes
a declarative process with an uncooperative descendant, exit 130 and cleanup.
Shared YAML add, metadata-only help/completion, no-op tracking bytes/comments and
local-edit protection are exercised alongside existing code-task coverage.

A standalone copy of the native executable, with no adjacent SDK files and PATH
restricted to Git, successfully read Git help and ran `git/check --whitespace`
against this checkout. Neither .NET nor Rust task tooling was available to that
process. The canonical and repository-installed Git YAML files are identical;
only Git entries changed in the shared catalog and tracking.

Native Linux/macOS/ARM64, live HTTPS and interactive-terminal acceptance remain
pending. Doinstall/Inno task sources were untouched. No active installation,
publication or push occurred.

## Execution language selector (2026-10-09)

On Windows x64, `build.cmd verify` passed 269 .NET Release tests and 34 Rust tests,
rustfmt, clippy, required docs, catalog freshness and Git whitespace. The separate
`dotnet format dotask.slnx whitespace --no-restore --verify-no-changes` check passed.
The focused execution/completion/shared-task suite passed all 101 cases.
The exact source invocation `build.cmd --use-dir shared-tasks git/check --lang
rust --whitespace` and 83 local Markdown links/anchors passed.

Coverage includes selectors before/after targets, case-insensitive equals values,
root-only filtering with nested calls into another language, literal option-like
parameter values, filtered help/summary and completion with invalid project YAML,
conflicting extensions, missing/invalid/duplicate language values, same-language
ambiguity, reserved option metadata, and rejection of directory/group-language
execution. Existing shared selection tests exercise the common parser too.
Historical completion baselines still require all existing suggestions unchanged;
the additional CLI language suggestion is checked independently.

No selector is stored in configuration or forwarded in nested-call context.
No directory execution, migration, task registration, SDK change, or installer
adapter change was introduced. Native Linux/macOS/ARM64, live HTTPS and interactive
terminal acceptance remain pending. No installation, publication or push occurred.

## Language variants (2026-10-09)

On Windows x64, `build.cmd verify` passed 259 .NET Release tests and 34 Rust tests,
rustfmt, clippy, required docs, catalog freshness and Git whitespace.
`dotnet format dotask.slnx whitespace --no-restore --verify-no-changes` also passed.

New native process coverage exercises qualified full/short/case-insensitive calls,
implementation-specific defaults, metadata-only help/completion, C# to Rust nested
calls, return-cycle failures, and YAML group metadata. Shared tests cover group and
language selection, explicit dependency files, dependency protection, filtered
sync/removal, missing/untracked/locally modified siblings, malformed ownership,
no-op lockfile bytes/comments, and a source changing languages without replacing
an existing implementation. Catalog tests verify distinct variant IDs and refuse
ambiguous requirements before overwriting generated output.

Catalog and lockfile schemas stay at version 1. Existing singleton IDs remain;
new coexisting catalog entries use their exact `.cs`/`.rs` filenames. Previously
tracked implementations retain their keys and revision identity, and an unchanged
source does not cause a tracking rewrite when a sibling appears. Language filters
select roots; explicitly declared dependencies can use another language. Sync
does not install unrecorded siblings. No migration or adoption is performed.

Only the Git catalog entries changed: a new C# implementation and a qualified ID
for the existing Rust implementation. Installed copies, repository tracking,
doinstall and Inno tasks/entries are unchanged. No installation, publication or
push occurred. Native Linux/macOS/ARM64, live HTTPS and interactive terminal
acceptance remain pending independently of the Windows implementation.

## C# executable removal (2026-10-07)

On Windows x64 with .NET SDK 10.0.400 and Rust/Cargo 1.95.0,
`build.cmd verify` passed 250 .NET Release tests and 34 Rust tests (23 native CLI
units, 10 SDK units, and one CLI build-metadata test), rustfmt, clippy,
required documentation, catalog freshness, and Git whitespace. The separate
`dotnet format dotask.slnx whitespace --no-restore --verify-no-changes` check
passed. All 83 relative links/anchors checked in the changed authoritative
Markdown files resolved.

The dependency audit found the retired executable in the solution, test project,
fixture process/nested-call transport, direct internal API tests, root project
setting, unused MSBuild bootstrap hook, Rust completion-script includes, and
current usage/development instructions. Those dependencies were removed;
completion adapters moved byte-for-byte into the native crate. The .NET solution
now contains only the maintained `Dotask.dotnet.dll` helper and tests.

| Coverage formerly tied to the managed CLI | Maintained native coverage |
| --- | --- |
| Help, completion, YAML comparison oracle | 23 fixed pre-removal output baselines plus native help/completion process tests; no executable oracle remains. |
| Discovery, metadata, configuration, binding | Native Rust tests cover supported languages/groups, exclusions, invocation/root anchoring, filename/shortcut collisions, typed values, precedence, invalid input, and metadata isolation. |
| Compilation and execution | Every published C# task compiles through the native compiler without executing it. Process tests cover C# SDK/package/project/include support, external outputs, concurrent immutable snapshots, streams, arguments, failures, nested calls, and cancellation. |
| Groups and wizard internals | Native process group tests and Rust wizard tests cover sequencing, optional absence versus failures, typed/manual parameters, canonical names, back/cancel/EOF, ordering, preview/save, and destination protection. |
| Shared management and recovery | Native process ownership/sync/remove/cache cases, independent test-only wire-format readers, and native partial-batch recovery tests preserve local edits and original tracking bytes. |
| Bootstrap and C# helper process APIs | Argument-forwarding/cleanup fixtures and SDK-built process probes no longer use a managed CLI compiler. An isolated source-runner test covers consumer overrides, nested C# context, same-name tasks across roots, and preparation exit codes. |

The .NET count decreased because duplicate reference/native suites were removed
and internal cases moved into parameterized Rust tests. The removed injected
C# HTTP-client test was not a native network test; local selective-download and
hash-verification cases remain, while live HTTPS acceptance remains pending.

The migration exposed and fixed optional null identity handling, precise
full-name collision diagnostics, recognizable orphan cleanup during an empty
no-op sync, and C# source bootstrap preparation with `--use-dir`. SDK preparation
uses the source checkout's tasks/YAML, with an independent settings snapshot and
call chain; the consumer retains its selected root, settings, and nested calls.

The bare source launcher listed available tasks. The documented source examples
`build.cmd --use-dir examples/basic/.tasks hello -n Ada -c Release` and
`build.cmd --use-dir examples/basic/.tasks write` passed, including the greeting,
nested calls, configuration, and expected `Written by dotask.` output file.
Evaluated `BaseOutputPath`, `BaseIntermediateOutputPath`, and `PublishDir` for the
helper and tests stayed beneath `C:\tmp\_dotnet`; Cargo's evaluated target directory
remained `C:/tmp/_rust/dotask/target`.

This is Windows automated/source-example evidence, not a claim of complete
cross-platform parity. Native Linux/macOS/ARM64, live HTTPS, and interactive
terminal/shell acceptance remain pending. Wizard input/rendering tests and help
Unicode preservation tests do not replace real terminal cancellation and display
width checks. Doinstall and Inno task sources were unchanged; external tools were
executed only for existing verification. No active installation, publication,
or push changed. The CI pin is unchanged; remote acceptance depends on the referenced doinstall
commit being available in its independent repository.


## Independent doinstall extraction (2026-10-07)

Dotask's complete `build.cmd verify` gate passed 419 .NET Release tests and 15
Rust tests on Windows x64, plus formatting, clippy, docs, catalog, and whitespace.
The installer, builder, Windows shim implementation/assets, and runtime behavior
suite now belong to the independent doinstall repository. Its `build.cmd verify`
passed 52 Rust tests plus formatting/clippy/shim integrity and native PE checks,
without dotask or .NET dependencies. The previous shim PE/hash test moved there;
dotask retains external-tool adapter and C# consumer integration coverage.

A temporary dotask package was created using external doinstall tools, with
matching embedded version/stamp/commit/dirty metadata. Temporary install, native
launch, and retained self-uninstall passed. A Windows verbatim staging path exposed
mixed separator handling; the SDK now normalizes explicitly portable paths without
changing raw process arguments or UTF-16 names. Its new regression passes.

Shared adapters are `_/doinstall/*`; generic launching is `_/installer/install`.
Catalog and reviewed installed-copy tracking were regenerated through the native
manager. CI pins doinstall commit `b3150eef78c342e6b81b0d4424ae86c432d50d3b`;
that checkout is unavailable remotely until the new repository is pushed.
All source/build outputs remain separate and external. No active installation,
user PATH, publication, or push changed. Native Linux/macOS/ARM64 acceptance
remains pending. The separate C# reference CLI removal is outside this extraction.


## Configurable creation and nested runtime schema (2026-10-07)

`build.cmd verify` passed all 420 .NET Release tests and 65 Rust tests on Windows
x64, together with formatting, clippy, required docs, catalog, shim hashes, and
Git whitespace. SDK integration verification is now a Rust task invoking the
installed .NET SDK directly. Native test binaries use immutable physical copies
so tests do not lock Cargo's normal output while verification rebuilds it.

Source `.tasks/installer.yaml` uses application metadata, `build-steps`, and
nested `runtime`. The shared Rust creator runs producers and gathers declared
files; the standalone build-machine builder retains `runtime` in the delivered
configuration. Destination executables reject build steps, root-level runtime
fields, and the removed packaging/config-transport commands. Existing install,
ownership, shortcut, recovery, and uninstall regressions pass with the new shape.

The shared consumer test adds the Rust group through the native manager, creates
and installs a GUI application, launches it, verifies shortcuts, deletes the
original package, and uninstalls from retained metadata. Dotask itself was also
created in a temporary output root with matching version/stamp/commit/dirty
metadata. ZIP and 7z retained its named top-level directory; repeating creation
refused the existing directory before executing producers. SDK output selections
are configured in YAML. MSBuild's evaluated bin/obj/publish paths and Cargo's
evaluated target directory remain external. No active installation or user PATH
changed, and nothing was published or pushed. Native Linux/macOS acceptance
remains pending. The retained C# reference CLI is still present in this checkout;
this verification does not claim that its separate removal is complete.


## Installer source configuration and language-specific SDK layout (2026-10-06)

`build.cmd` passed 419 .NET Release tests and 53 Rust tests on Windows x64:
11 installer units, 28 installer workflows, and 14 CLI cases. All required
formatting/clippy/docs/catalog/shim/whitespace gates passed. Bootstrap regressions
check both language-specific helper paths and the absence of a root helper DLL.
The installer transport reads partial YAML without prompting or installing and
rejects non-mapping configuration. The shared consumer workflow uses nested
`settings.installer` configuration.

Dotask's local Rust creator reads `.tasks/installer.yaml`, fills dynamic build
fields in a temporary configuration, and delegates packaging to the maintained
shared creator. A generated package contains exactly four application files:
`dotask.exe`, `sdk/dotnet/Dotask.dotnet.dll`, `sdk/rust/Cargo.toml`, and
`sdk/rust/src/lib.rs`. Source banner, prompts, and interaction settings survive
the configuration transport; no language runtime or compiler is included.

Temporary upgrade acceptance from the previous named package passed, including
unchanged receipts on identical reuse, retained builds, Unicode relocation,
metadata with an empty toolchain PATH, installed Rust-to-C# calls using the new
helper locations, and self-uninstall preserving an unowned file. Evidence is in
`C:\tmp\dotask-installer-config-gate.log`,
`C:\tmp\dotask-installer-config-package.log`, and
`C:\tmp\dotask-installer-config-acceptance.log`. Evaluated .NET output paths and
Cargo target directory remain external. Bash syntax and 58 relative document
links/anchors passed. Acceptance uses temporary roots with PATH changes disabled;
no active installation or user PATH changed. Linux/macOS acceptance remains
deferred; nothing was published or pushed.

## App build metadata and matching directory names (2026-10-06)

`build.cmd` passed 419 .NET Release tests and 52 Rust tests on Windows x64:
11 installer units (including shared UTC calendar/date rollover checks), 27
installer workflows, and 14 CLI cases. Formatting/clippy/docs/catalog/shim/
whitespace gates passed. A shared-task whitespace issue was corrected and the
full gate rerun; Cargo no longer watches an absent packed-refs file, which had
caused unnecessary metadata recompiles. Evaluated .NET output paths and Cargo's
target directory remain external; the Bash launcher passed syntax checking.

Two local `pack --build-stamp 26279-1637` runs produced app versions preserving
major/minor (`0.1.2610.0616`). Their assigned build stamps were `26279-1637` and
`26279-1638`, with a one-minute warning on the second run. Each executable's
embedded version, stamp, full Git revision, and dirty flag matched installer YAML
and the package directory. The installed build matched that name without the
`dotask-` prefix. Relocated temporary install/reuse/update/uninstall acceptance
passed, including exact four-file payloads, Unicode, Rust-to-C# calls, metadata
with an empty toolchain PATH, retained builds, and unowned-file preservation.

`pack --app-version 2.7.3-rc.1+build.5 --git-hash false --build-stamp 26279-1640`
produced a matching SemVer executable/package/installed directory without a Git
suffix. Engine regressions also cover another application's arbitrary version,
optional commit fields, percent-encoding unsafe version characters, identical
named package reuse, and rejection of differing contents under an existing name.
The shared creator was exercised through the maintained C# consumer workflow
with structured package results and the application's own version.

Evidence is in `C:\tmp\dotask-build-names-gate.log`,
`C:\tmp\dotask-build-names-package-one.log`,
`C:\tmp\dotask-build-names-package-two.log`,
`C:\tmp\dotask-build-names-custom.log`, and
`C:\tmp\dotask-build-names-acceptance.log`. Pre-commit test artifacts carry an
explicit dirty marker. All acceptance uses temporary roots with PATH changes
disabled. Existing artifact/build names and ownership baselines were preserved;
no active installation or user PATH changed, and nothing was published or pushed.
Linux/macOS acceptance remains deferred.

## Installer console sections and banner metadata (2026-10-05)

`build.cmd` passed 419 .NET Release tests and 48 Rust tests on Windows x64:
10 installer unit cases, 24 installer workflows, and 14 CLI cases. All required
formatting/clippy/docs/catalog/shim/whitespace gates passed. New formatting cases
check separators at visible widths 80, 40, 30, 8, and 1, including a Unicode title,
and banner metadata/description wrapping. Evaluated .NET and Cargo output paths
remain external under `C:\tmp\_dotnet` and `C:\tmp\_rust`.

Real Windows console acceptance reported width 80 and displayed 79-column
application, Installation Settings, and Installation Summary separators. The
banner showed configured copyright and description, prompts/settings were
indented, and success details appeared below Summary. A fixture-owned unowned
command produced a distinct error label and indented details below that same
section; its file remained unchanged. Ctrl+C printed Summary and `Canceled`
without creating an installation. Console acceptance uses an independent engine
copy, temporary destinations, and `add-to-path=false`.

`build.cmd pack` created
`artifacts/installers/windows-x64/dotask-GoE9eS/package/installer.exe`, with
DoTask display metadata and the copyright from the repository's MIT notice.
Relocated four-file payload install/reuse/update/uninstall acceptance passed,
including Unicode, toolchain-free metadata, Rust-to-C# calls, and unowned-file
preservation. A temporary upgrade from the earlier package still moved and
disabled its owned second command correctly. Unattended output remained plain.
Evidence is in `C:\tmp\dotask-installer-console-gate.log`,
`C:\tmp\dotask-installer-console-package.log`,
`C:\tmp\dotask-installer-console-acceptance.log`, and
`C:\tmp\dotask-installer-console-update-acceptance.log`. No active installation
or user PATH changed; nothing was published or pushed. Linux/macOS acceptance
remains deferred.

## Owned launcher updates and configurable Start Menu shortcuts (2026-10-05)

`build.cmd` passed 419 .NET Release tests and 46 Rust tests on Windows x64:
8 installer unit cases, 24 installer workflow cases, and 14 CLI cases. All
formatting/clippy/docs/catalog/shim/whitespace checks passed. New regressions
exercise changing a recorded command directory, disabling/re-enabling it,
current-schema receipts without the newer optional-command preference, refusal
of unowned destinations/modified launchers, and recovery after a locked old shim
interrupts a move. Retry requires the original requested launcher destinations.

Real package acceptance first installed the earlier `dotask-vFSm46` package in
temporary `Programs/dotask` and `Bin` directories, producing the same pre-prompt
receipt shape seen in the reported failure. The new installer moved that owned
external command to the parent Programs directory, preserved an unrelated file
in Bin and both builds, then disabled the additional command and uninstalled.
No import, legacy-format adoption, or receipt edits were needed. Evidence is in
`C:\tmp\dotask-installer-command-update-acceptance.log`.

Start Menu tests exercise Unicode custom names, flat/nested placement, rename
updates, reserved/unsafe-name rejection, and removal of only installer-created
empty folders. Existing folders and folders with unrelated contents survive.
A real console fixture rejected `CON`, accepted `My Tools 日本語`, and created
`name/name.lnk`. Windows Shell resolved the link's installed-build target, the
target ran, and uninstall removed its owned empty folder while keeping the base
menu directory. WScript's shortcut inspection helper returned empty properties
for the Unicode filename; inspecting an ASCII copy and using native Windows Shell
both resolved the correct target, so no installer workaround was added.

`build.cmd pack` created
`artifacts/installers/windows-x64/dotask-ODBBRx/package/installer.exe`.
Relocated native install/reuse/update/uninstall acceptance passed with the exact
four-file payload, Unicode arguments/settings, toolchain-free metadata,
Rust-to-C# execution, retained builds, and unowned-file preservation. Evidence is
in `C:\tmp\dotask-installer-update-gate.log`,
`C:\tmp\dotask-installer-update-package.log`, and
`C:\tmp\dotask-installer-update-acceptance.log`. Tests use temporary application,
command, and menu roots and disable actual PATH changes. Dotask itself declares
no Start Menu shortcut. No active installation or user PATH changed; nothing was
published or pushed. Linux/macOS acceptance remains deferred.

## Console installer prompts and Windows user PATH (2026-10-05)

`build.cmd` passed 419 .NET Release tests and 39 Rust tests on Windows x64:
6 installer unit cases, 19 installer workflow cases, 4 CLI unit cases, and
10 CLI integration cases. Formatting/clippy/docs/catalog/shim/whitespace gates
passed. The initial gate encountered a Windows executable lock from a concurrent
console acceptance invocation; console checks were moved to an independent copy
and the complete gate then passed. Evaluated .NET output paths and Cargo's target
directory remain external under `C:\tmp\_dotnet` and `C:\tmp\_rust`.

Real console acceptance exercised the default install path, additional command
default No, root-only install/uninstall, opting into an additional parent-directory
shim, and declining PATH changes. Both command layouts launched and uninstalled
successfully. Ctrl+C printed `Canceled` while waiting for input. A directory on
the existing persistent system PATH printed the existing-entry message and
skipped its question; declining final confirmation printed `Canceled`, returned
130, and created no installation. Unit cases cover EOF, Y/N retry/defaults,
YAML/CLI interaction precedence, dynamic parent paths, and skipped PATH prompts.
Native registry append tests use a disposable `HKCU\Software` test key, never the
user's environment, and verify preservation of entries and REG_SZ/REG_EXPAND_SZ
types, expansion/case/quoted paths, and duplicate prevention.

`build.cmd pack` produced
`artifacts/installers/windows-x64/dotask-tjEuox/package/installer.exe`.
Relocated temporary install/reuse/update/uninstall acceptance passed with the
exact four-file native payload, Unicode arguments/settings, metadata with an
empty toolchain PATH, Rust-to-C# calls, retained builds, and unowned-file
preservation. Automation supplied `--non-interactive --set add-to-path=false`.
Evidence is in `C:\tmp\dotask-installer-prompt-gate.log`,
`C:\tmp\dotask-installer-prompt-package.log`, and
`C:\tmp\dotask-installer-prompt-acceptance.log`. No active installation or actual
user/system PATH changed; nothing was published or pushed. Linux/macOS acceptance
remains deferred.

## C# helper assembly filename (2026-10-05)

`build.cmd` passed 419 .NET Release tests and 31 Rust tests on Windows x64,
including native/reference C# compilation, bootstrap staging, and mixed-language
calls using `Dotask.dotnet.dll`. Formatting/clippy/docs/catalog/shim/whitespace
gates passed. A clean external Release rebuild refreshed dependency manifests
that had retained the previous assembly filename after the rename; all 48
focused initialization cases then passed before the full gate.

`build.cmd pack` produced the exact four-file application payload with
`Dotask.dotnet.dll` and no `Dotask.Library.dll`. Relocated temporary
install/reuse/update/uninstall acceptance passed, including Unicode settings,
Rust-to-C# execution, metadata without toolchains, and unowned-file preservation.
The helper remains 58,368 bytes. Its `DoTask` namespace and task APIs are
unchanged; the maintained package ID remains `Dotask.Library`.

Evaluated .NET output paths remain external under `C:\tmp\_dotnet`, and the
updated Bash launcher passed syntax checking. Historical measurements retain
their original filenames. No active installation changed; nothing was
published or pushed.

## Common task headers and minimal native distribution (2026-10-05)

On Windows x64 with Rust 1.95.0 and .NET SDK 10.0.400, `build.cmd` passed
419 .NET Release tests and 31 Rust tests: 17 installer cases, 10 CLI integration
cases, 2 header-parser cases, and 2 wizard cases. Rust workspace/task formatting,
clippy, C# formatting, documentation, shared catalog freshness, bundled shim
hashes, and whitespace checks passed. Native C# SDK tests now also exercise
package/include/project directives, consumer-hook isolation, and preservation
of explicitly referenced projects' output policy. UTF-8 source and fixtures were
checked after header conversion; Unicode arguments and settings passed.

The shared and example C# sources and local Rust tasks use the same versioned
ordinary-comment YAML header. Help/completion and private catalog operations
read C# metadata with all toolchain paths absent, without compiling or executing
invalid source. Missing executables leave tasks visible with toolchain guidance;
execution checks the selected C# SDK and reports incompatible or missing tools.
Header tests cover BOM/CRLF, shebangs, both comment prefixes, reserved/duplicate
options, scalar defaults, unsupported versions, and malformed declarations.
Additional language execution handlers remain future work.

`build.cmd pack` passed after removing the obsolete self-contained default from
the repository configuration. The complete package was relocated outside the
checkout and tested with explicit temporary install/bin roots. First install,
byte-identical receipt reuse, changed-build activation with both builds retained,
native command arguments, Rust-to-C# calls, Unicode settings, toolchain-free C#
help, ownership-safe retained uninstall, and preservation of an unowned file
passed. The active user installation was not changed.

The payload inventory is exactly `dotask.exe` (3,659,776 bytes),
`Dotask.Library.dll` (58,368 bytes), `sdk/Cargo.toml` (262 bytes), and
`sdk/src/lib.rs` (9,689 bytes): 3,728,095 bytes, or 3.56 MiB. No managed CLI,
support host, Roslyn/YamlDotNet assemblies, runtime, SDK, symbols, or runtime
configuration files are shipped. A separate fresh single-build installation
measured 6,387,330 bytes (6.09 MiB), including the retained installer and receipts,
then uninstalled successfully. Installer packaging/management files are separate
from the application payload.

Catalog hashes were regenerated after final formatting and canonical copies were
verified. Existing tracking retains its original ownership baselines; header
conversion does not silently adopt new originals or rewrite private user tasks.
LLVM rebuilt both Windows shim binaries byte-identically and updated the Rust
task hash. All three maintained .NET projects' evaluated output paths remain
under `C:\tmp\_dotnet`; Cargo evaluates to `C:/tmp/_rust/dotask/target`.
All 100 relative links/anchors in changed guidance resolved, and `bash -n build.sh`
passed as syntax checking only. Stable rustfmt's nightly-option warnings are
expected. Linux/macOS acceptance remains deferred. Nothing was installed into
active roots, published, or pushed.

## Rust tasks, native bootstrap, and installer packaging (2026-10-05)

On Windows x64 with Rust 1.95.0 and .NET SDK 10.0.400, the native `build.cmd`
gate passed 416 .NET Release tests, 17 Rust installer tests, 8 native CLI
integration tests, and 2 wizard tests. Rust workspace/task formatting, clippy,
C# formatting, required documentation, shared catalog freshness, bundled shim
hashes, and whitespace checks passed. The standalone SDK is included in Cargo
checks and documentation tests. No Linux/macOS or Windows ARM64 acceptance is
claimed.

Rust authoring tests cover compiler-free metadata, typed defaults, portable paths,
Unicode and exact arguments, source/support invalidation, external outputs,
Rust/C# nested calls in both directions, immutable settings, absent versus failing
targets, cycle detection, full exit codes, and invocation-local installer results.
Direct/nested Ctrl+C tests now cover both task languages and uncooperative
descendants. Bootstrap tests verify physical runner snapshots, argument forwarding,
failure cleanup, rejection of stale binaries, and exclusion of stale publish files.
Repository tests execute the actual Rust orchestration sources.

`build.cmd pack` created a native standalone installer. Its complete package was
copied outside the checkout to a temporary directory with spaces and Japanese
characters. Explicit temporary install/bin roots passed first installation,
byte-identical receipt reuse, changed-build activation with both builds retained,
native version/arguments, Rust-to-C# execution with Unicode settings, and C# help
with an empty `PATH`. Retained self-uninstall removed owned commands and preserved
an unowned file. This acceptance exposed a Windows junction-spelling bug in
self-uninstaller detection; its regression failed before canonicalization and
passed after the fix. The normal user installation was not modified.

All four .NET projects' evaluated `BaseOutputPath`,
`BaseIntermediateOutputPath`, and `PublishDir` remain under `C:\tmp\_dotnet`.
Cargo metadata evaluates to `C:/tmp/_rust/dotask/target`; task snapshots and
compilation stay in the per-user external temporary cache. Publish staging copies
the evaluated `ResolvedFileToPublish` inventory into fresh directories.
`build.cmd pack --self-contained=false` also passed after the self-contained
publish; its payload retained `Dotask.Library.dll` and excluded stale
`coreclr.dll` and `Dotask.CSharpHost.exe` files.

`build.cmd shim` rebuilt both bundled Windows shims using temporary LLVM 22.1.8
tools; both binaries remained byte-identical. The manifest now tracks the Rust
build task. `bash -n build.sh` passed as a syntax check only. Stable rustfmt's
warnings about the user's nightly-only options remain expected. The required
format verification passes; the optional apply-mode formatter still encounters
the existing shared `text/fixeol` task's missing literal `Makefile` input.

Shared Rust language variants and live remote-catalog acceptance remain pending.
The C# authoring library and reference CLI remain maintained. Nothing was
installed into active roots, published, or pushed.

## Native CLI command parity and Cargo output policy (2026-10-02)

On Windows x64 with Rust 1.95.0 and .NET SDK 10.0.400, `build.cmd` passed all
407 .NET Release tests, 16 Rust installer tests, 7 native CLI integration tests,
and 2 Rust wizard tests. Rust formatting/clippy, C# formatting, required docs,
shared catalog freshness, bundled shim hashes, and whitespace checks passed.
The final gate includes the Unicode choice/default comparison added after the
first complete run (406 .NET tests). All builds used normal external caches.

The .NET suite now reuses initialization and shared-task scenarios against the
native executable, and compares native help, completion, YAML scalar/alias
semantics, and defaults with the maintained C# reference. It checks C#-written
revision hashes (including Unicode and escaped descriptions), byte-preserving
no-op sync, and recovery of C# transaction journals without overwriting later
edits. Existing native execution, nested calls, standard streams, installer
results, and direct/nested Ctrl+C tests continue to pass. Rust integration tests
launch without a .NET host for initialization, YAML-only groups, help, scripts,
and completion. Wizard tests cover save, step-back, decline, cancellation, and EOF.

A real Windows terminal created a temporary YAML group through `--create-task`,
then the native CLI ran that saved group. A second wizard invocation cancelled
with Ctrl+C without creating another file. The temporary fixture was removed.
The README's native greeting printed `Hello from dotask, Rust!`. All 65 relative
links/anchors in the changed reference documents resolved.

Cargo metadata evaluates the unchanged `.cargo/config.toml` to
`C:/tmp/_rust/dotask/target`. Build tasks, C# support staging, installer packaging,
and native test artifact lookup now query that evaluated directory rather than
overriding it. All four .NET projects' evaluated `BaseOutputPath`,
`BaseIntermediateOutputPath`, and `PublishDir` remain under `C:\tmp\_dotnet`.
The unchanged `rustfmt.toml` formatted both workspace members; stable rustfmt
reports warnings for its nightly-only options and applies its supported options.

Native Linux/macOS acceptance, live remote shared-catalog download acceptance,
and packaging cutover remain pending. Shared-management automated tests use
isolated local catalog/private-source fixtures. The C# CLI remains the bootstrap
and packaged application. No active installation changed; nothing was published
or pushed.

## Rust CLI C# execution slice (2026-10-02)

On Windows x64 with Rust 1.95.0 and .NET SDK 10.0.400, `build.cmd` passed all
316 .NET Release tests, 16 Rust installer tests, 3 Rust CLI smoke tests, Rust
formatting/clippy, C# formatting, documentation, shared catalog freshness,
bundled shim hashes, and whitespace checks. Verification ran outside the agent
sandbox to allow the normal external caches and MSBuild named pipes.

`dotnet test dotask.slnx -c Release --filter FullyQualifiedName~RustCliTests --nologo`
passed all 10 native execution cases. They cover original C# source, upward and
explicit-directory discovery, exact names/ambiguous aliases, YAML settings and
defaults, Unicode/empty/quoted arguments, standard streams, metadata-only help,
validation/compilation/task failures, full Windows exit codes, YAML groups,
strict/optional/existence nested calls, immutable configuration snapshots,
cycle detection, and the structured installer-result protocol. The native
support directory contains no managed CLI assembly.

The two Ctrl+C cases own a hidden console so signals cannot reach the user's
terminal. Both direct and nested execution returned 130, stopped deliberately
uncooperative task descendants, and removed the context files. The new task
runtime UTF-8 handling and explicit native-output decoding in the test harness
were required to preserve Unicode through captured Windows output.

`build.cmd rust-cli --verify` passed, and the README's native greeting command
printed `Hello from dotask, Rust!`. The C# support host's evaluated
`BaseOutputPath`, `BaseIntermediateOutputPath`, and `PublishDir` remain under
`C:\tmp\_dotnet`; Rust artifacts remain under `C:\tmp\_dotnet\dotask-rust`.
The C# CLI remains the bootstrap and packaged application. Management/completion,
full help presentation parity, Rust task authoring, and native Linux/macOS
acceptance remain pending. Nothing was installed, published, or pushed.

## Rust CLI scaffold and Cargo workspace (2026-10-02)

On Windows x64 with Rust 1.95.0 and .NET SDK 10.0.400, `build.cmd` passed
306 .NET Release tests, 16 Rust installer tests, and 3 Rust CLI tests, plus Rust
formatting/clippy, C# formatting, documentation, shared catalog freshness,
bundled shim hashes, and Git whitespace checks. The complete gate ran outside
the agent sandbox after restricted runs denied cache and named-pipe access.

`build.cmd rust-cli --verify` passed independently. The focused
`RepositoryVerifyRequiresEveryStageForwardsOptionsAndStopsOnFailure` test also
passed, including the new stage's option forwarding, failure propagation, and
missing-task rejection. Rust CLI smoke tests launch with an empty `PATH` and
cover help, version identification, and nonzero rejection of task/management
requests. Native `dotask.exe --help` and `--version` succeeded.

The workspace lock preserves every installer dependency and adds only the CLI
package. Evaluated `BaseOutputPath`, `BaseIntermediateOutputPath`, and
`PublishDir` for all three .NET projects remain under `C:\tmp\_dotnet`; Cargo
metadata confirms `C:\tmp\_dotnet\dotask-rust` when using the build task's
environment. No source-local build directories were generated. All 84 relative
links/anchors in the changed reference documents resolved.

A follow-up user run exposed an installer workflow test that overrode the
online source but inherited the shared-task cache. An older catalog containing
`dotnet/install` instead of `dotask-installer/*` reproduced the exact failure,
both in isolation and through `build.cmd` (305 passed, 1 failed). The test now
overrides `DOTASK_CACHE_HOME` and `DOTASK_PRIVATE_TASKS` for its child process
and verifies that its own cached catalog matches the supplied source.
`dotnet test dotask.slnx -c Release --no-restore --filter FullyQualifiedName~RustInstallerWorkflowTests --nologo`
and the complete `build.cmd` gate passed afterward with `DOTASK_CACHE_HOME`
still pointing at the temporary stale catalog in the parent environment.
All 306 .NET and 19 Rust tests passed; the user's real catalog and the stale
reproduction copy kept their original SHA-256 hashes. No cache refresh or
production task-management behavior change was needed.

At this earlier scaffold checkpoint the Rust executable only supported
help/version; the execution slice above records the subsequent implementation.
The C# CLI remained the bootstrap and packaged application. No active
installation was changed, and nothing was published or pushed.

## Standalone Rust installer (2026-09-24)

On Windows x64, `build.cmd` passed 306 .NET Release tests and 16 Rust Release
integration tests, Rust formatting/clippy, C# formatting, documentation, catalog,
shim hashes, and Git whitespace checks. Rust 1.95.0 and .NET SDK 10.0.400 were used.
Evaluated `BaseOutputPath`, `BaseIntermediateOutputPath`, and `PublishDir` remain
under `C:\tmp\_dotnet`; Rust output uses `C:\tmp\_dotnet\dotask-rust`. Intentional
input directory aliases are resolved, including this machine's `C:\tmp` junction.

Rust tests cover installation/reuse, last-active retention, pruning (including a
locked Windows executable and modified old build), settings preservation/removal,
YAML input precedence, disallowed shortcuts, missing inputs, ZIP traversal,
payload links, independent local/desktop shortcuts, immutable package snapshots,
empty payload directories, rejection of older installation formats and migration
flags without mutating existing files, and retained-engine uninstall.
An additional case holds an unchanged stable shim open during update and verifies
that activation changes only its sidecar. The gate also exposed lossy redirected
CLI output on Windows; explicit UTF-8 output passed all 24 initialization tests.
The .NET integration adds the new shared task group through task management,
packages a real `OutputType=WinExe` application, installs and launches it through
the local shim, verifies local/desktop shortcut creation, removes the original
package, and uninstalls through the shared task and retained Rust executable.
The console acceptance test also uses Rust and retains argument, standard-stream,
exit-code, update/reuse, and native Windows Ctrl+C checks. The previous .NET
installer, installation API, and their implementation-specific tests were removed;
only the current YAML installer format is supported.
After removing compatibility, `build.cmd create-installer` produced a fresh
package; its `--validate` succeeded and `--migrate-legacy` was rejected before
installation. The user's existing installation was not changed.

`build.cmd create-installer --self-contained=false` produced a complete dotask
package. An isolated native install launched the installed `dotask --version`
successfully, then the retained installer removed the owned installation.
Windows self-uninstall moves its running executable to a printed temporary
directory when necessary; that temporary binary can be removed after exit.
No active dotask installation, PATH, shell profile, or PTS files were changed.

Native Linux/macOS and Windows ARM64 acceptance remain pending. The CI matrix
includes the new Rust gate but has not been run remotely by this task. Interactive
prompts, real desktop launch/trust behavior, macOS Finder aliases, and PTS-specific
acceptance also remain pending. Rust engine release distribution is not automated;
consumers currently supply a host engine binary. No publishing or pushing occurred.

## Windows test portability (2026-09-24)

All 348 Release tests pass on Windows with .NET SDK 10.0.400, including a new
direct-compilation regression for forward-slash source paths. Shared resource
names, fixture paths, and help-output assertions are portable across OS path and
newline conventions. Synthetic SDK projects import the optional user output
policy; their custom publish destinations stay under the external artifact root.
Git fixture cleanup handles read-only object files without following links.

`build.cmd` passed the full gate: tests, formatting, docs, catalog, shim hashes,
and whitespace checks. `build.cmd pack` produced the local CLI NuGet package. Evaluated repository
`BaseOutputPath`, `BaseIntermediateOutputPath`, and `PublishDir` remain under
`C:\tmp\_dotnet`. Linux/macOS verification of these changes remains pending.
The active installation was not changed, and nothing was published or pushed.

## Configurable installer output (2026-09-21)

`settings.installer-output` now controls the final complete installer directory,
with `artifacts/installers` configured for this checkout. Live Linux checks passed
for project-relative output and an absolute destination containing spaces and
Unicode. The copied payload's `dotask --version` succeeded; earlier package hashes
and Unix permissions were unchanged after a subsequent build. A destination
inside the evaluated publish directory through a symlink was rejected before
copying. Evaluated installer build/intermediate/publish paths remain under
`/tmp/_dotnet`; the new setting changes only the final package destination.

`./build.sh` passed all 347 Release tests, formatting, docs, catalog, shim hashes,
and whitespace checks. For that gate only, the unrelated pre-existing catalog
edit was temporarily replaced with the committed catalog, then restored
byte-for-byte. That existing edit still makes normal catalog verification report
a stale catalog; it was not included in this change. All 18 checked local links
and anchors passed. Native Windows/macOS acceptance remains pending; no active
installation or PTS files were changed.

## Installer-driven installation (2026-09-20)

The shared `_/dotnet/install` now requires the project's `create-installer` and
runs its structured result. It has no console/GUI distinction or direct-copy
fallback. Dotask's own creator builds a standalone installer directory; the
installer retains the previous ownership/receipt format.

`./build.sh` passed 347 Release tests, formatting, required documentation,
shared catalog freshness, bundled shim hashes, and Git whitespace checks on Linux.
New coverage includes missing/ambiguous/failed/resultless creators, cycle handling,
fresh invocation results, exact argument replacement, custom install delegation,
artifact/platform validation, native executable and POSIX script execution, and
standalone dotask installer upgrades of existing owned installations. Existing
real published-app and shim integration coverage remains exercised through the
low-level installation engine.

Real `./build.sh install --installer-args ...` runs used only
`/tmp/dotask-installer-acceptance-20260920/apps` and its sibling `bin` directory.
Fresh installation and a changed build both succeeded, and rerunning the generated
standalone installer reported `Activated existing`. The installed `--version`
and basic greeting example passed. Evaluated installer `BaseOutputPath`,
`BaseIntermediateOutputPath`, and `PublishDir` remain under `/tmp/_dotnet`.
All 81 checked relative documentation links/anchors resolved.

Windows executable shell activation/UAC, MSI restart/cancellation outcomes, macOS,
and PTS GUI installation require native acceptance. No active user installation,
PATH, PTS task, or user-maintained note was changed. This work was not published,
pushed, or deployed. Installer directory distribution is implemented; automatic
package generation for other projects and migration from unrelated installers
are not provided.


## Missing installed launcher repair (2026-09-18)

Reinstalling now recreates missing owned launchers while preserving the refusal
to overwrite modified or unowned commands. Activation journals retain original
ownership and record physical absence, allowing interrupted repairs to roll back
before retrying. Missing aliases can also be removed from ownership without
recreating their files.

On Linux with SDK 10.0.401, the full `./build.sh` gate passed **266 tests**, solution
and task formatting, documentation/Git whitespace, catalog freshness, and bundled
shim hashes. The 16 added regression cases cover identical/new builds, a deleted
command directory, either member of a file-launcher pair, modified companion
commands, changed dangling symlinks, no-overwrite creation, interrupted repairs,
malformed journals, and missing alias removal. All 43 local links/anchors in the
changed reference documents resolved.

After isolated tests passed, `./build.sh install` repaired the user's reported
missing launcher and activated the current source build. Command lookup resolved
the restored launcher; `dotask --version` and `dotask --init --help` succeeded.
All 223 installed files and Unix permissions matched the current host publish
output. The prior build remained intact, with no pending journal or lock files.
Native Windows/macOS execution remains pending the CI matrix; portable tests of
the two-file launcher state do not establish native Windows acceptance.

## Project initialization (2026-09-18)

`dotask --init` creates missing project configuration and a task directory in the
invocation directory without upward discovery, SDK calls, or downloads. Existing
configuration, task contents, and lock files are preserved. Custom task
directories stay within the new project root. Initialization preflights legacy
or invalid configuration, path-type conflicts, and symlink destinations, and
publishes configuration without replacing an existing destination.

On Linux with SDK 10.0.401, the full `./build.sh` gate passed **250 tests**, solution
and task formatting, documentation/Git whitespace, catalog freshness, and shim
hashes. The 24 initialization cases cover fresh/repeated setup, YAML-safe names,
parent-project isolation, existing user files, custom/invalid paths, conflicts,
symlinks, concurrent initializers, cancellation, read-only help/completion, and
an unusable SDK host with unavailable shared-task sources.

The published CLI also initialized and listed a temporary project with spaces
in its path, preserved the configuration on a rerun, and provided initialization
help and Bash completion. All 86 local documentation links/anchors resolved;
evaluated build outputs remain under the user's `/tmp/_dotnet` policy. No active
installation or shell profile was modified. Native Windows/macOS acceptance
remains pending the CI matrix; link-creation tests do not run on Windows where
they may require additional privileges.

## Single-checkout workflow and formatting (2026-09-18)

The complete `./build.sh` gate now passes on Linux with SDK 10.0.401: **226 tests**,
solution/task formatting, documentation/Git whitespace, catalog freshness, and
bundled shim hashes. This resolves the formatting failure recorded below by
applying the current `.editorconfig` throughout the solution and task sources.
Help-setting character escaping was moved into an equivalent local function to
avoid a switch-expression/lambda layout that alternated between formatter passes.
The final formatter check reported zero changed files.

All 13 shared sources are byte-identical to their project task copies, with a
regenerated catalog. Rebuilding the shims reproduced the original binary hashes;
only the formatted build-task hash changed in the shim record. Both binaries are
included as delivery assets. The 82 local documentation links/anchors resolve,
and evaluated build outputs remain under the user's `/tmp/_dotnet` policy.
Native Windows/macOS acceptance remains pending the CI matrix.

Agent instructions now use the primary checkout directly for single-agent work;
additional worktrees require an explicit user request.

## Catalog generation and Git task delegation (2026-09-18)

Catalog generation now lives entirely in `.tasks/catalog.cs`, with the CLI
metadata parser still included as its shared parsing implementation. The former
single-use `.tasks/_support/TaskCatalog.cs` was removed. Tests invoke the actual
catalog task and cover deterministic output, exact-byte hashes, dependency and
path validation, legacy sidecar diagnostics, and read-only freshness checks.
`verify-docs` declares and explicitly calls `git/check` with `Whitespace = true`;
plain `git/check` continues to check only tool availability.

On Linux with SDK 10.0.401, all **226 tests** passed through `./build.sh`, including
20 focused repository-task cases. Coverage includes missing Git-task dependencies,
child exit-code propagation, staged and unstaged whitespace errors, unchanged
files/index entries, and plain Git checks outside repositories. Documentation/Git
checks, catalog freshness, and shim hashes passed separately using the bootstrapped
CLI. All 82 local documentation links/anchors resolved.

The full gate stopped at formatting: the expanded `.editorconfig` from commit
`0b543dd` exposes formatting diagnostics throughout existing solution files.
Changed C# files were formatted and checked separately; this is not a fully
passing source gate. No repository-wide formatting was applied.

The fresh worktree also exposed two missing delivery assets: the initial commit
omitted the bundled Windows shim executables because a global Git ignore excludes
`*.exe`. Rebuilding them with `./build.sh shim` reproduced both recorded SHA-256
hashes exactly. Both assets are included with this change, with narrow repository
ignore exceptions; shim sources and recorded hashes are unchanged. Native
Windows/macOS acceptance remains pending the CI matrix. Build outputs remain
under the user-configured `/tmp/_dotnet` location.

## Task layout and shared standards (2026-09-18)

`dotnet/install.cs` now contains its .NET publishing/query methods; the two
`DotNetInstall.cs` helper files and their include/dependency declarations were
removed. The bootstrap MSBuild hook moved to `.tasks/misc/bootstrap.targets`,
with CLI imports and launcher fixtures updated. Discovery remains an explicit
code-extension allowlist; non-code files do not become targets.

The shared format/install/pack sources are canonical and byte-identical to their
project copies under `.tasks/dotnet/`. The older root formatter was removed.
Formatting covers the solution and the selected tasks root (including custom
directories and other groups); `BuildContext.TaskDirectory` exposes that root.
The new shared pack task builds the configured project into local NuGet packages,
with configurable output directory and CLI executable.

The full `./build.sh` gate passed **222 tests** on Linux with SDK 10.0.401, plus
solution/task formatting, documentation/Git whitespace, the 13-task catalog, and
bundled shim hashes. Focused integration checks exercised the relocated bootstrap
with custom publish paths and rebuild/failure cleanup, one-file installation,
real NuGet packaging, and formatting verification/write modes with optional-target
failure propagation. The prior `IDE0011` failures recorded below were resolved
by applying the repository's standard brace/whitespace formatting. Native shim
sources and binaries were unchanged. Build output still follows the user policy
under `/tmp/_dotnet`, and 82 local documentation links/anchors resolved.
Native Windows/macOS execution remains pending the CI matrix.

## Shared-task dependencies in XML (2026-09-18)

Task authors now declare companions with `<requires task="group/task" />` and
`<requires file="group/_support/Helper.cs" />` in entry-point XML documentation.
The official catalog generator, private-task indexing, and help use the same
metadata parser. The two official `.task.json` sidecars were removed and the
catalog regenerated. Old private sidecars produce migration instructions without
altering the originals. Distribution metadata never automatically executes tasks.

On Linux with SDK 10.0.401, the final `./build.sh` run passed **219 tests**. Coverage
includes XML class/Main selection, helper hashes/ownership, dependency copying,
help display, explicit execution, invalid metadata/paths, sidecar migration
diagnostics, and qualified task names. Verification fixtures were updated to use
the source-qualified paths and `dotnet/format` path used by the current tasks.

The full gate then stopped at existing `IDE0011` missing-brace diagnostics in six
installation source/test files: the repository verification task was changed
during this work to call the broader `dotnet/format` target. Those files and that
task change were preserved. This is not a fully passing source gate. Catalog,
shim hashes, documentation/Git whitespace, and the whitespace-only format check
were checked separately. Build/install help displayed the XML companions, and
all 32 local links/anchors in the changed reference guides resolved. Native
Windows/macOS execution remains pending the CI matrix.

## Temporary installation locks (2026-09-18)

Installation locks now use `FileOptions.DeleteOnClose`. Success, handled failure
and cancellation remove the app-root and command-directory lock files as their
exclusive handles close. An older retained file is reused and removed on the
next installation; a failed contender does not delete the active owner's file.

The full `./build.sh` gate passed **208 tests** on Linux with .NET SDK 10.0.401,
plus formatting, documentation/Git whitespace, catalog and shim-hash checks.
Focused tests exercise independent-process contention, repeated handoff, normal
cleanup, cancellation, and reacquisition after forcibly terminating the owner.
Native Windows/macOS execution of these cases remains pending the CI matrix.

## Versioned current-user installation (2026-09-18)

On Linux x64 with .NET SDK 10.0.401, `./build.sh` passed **205 tests**, solution
whitespace, required documentation/Git whitespace, the 12-task shared catalog,
and bundled shim source/build-recipe/binary hashes. All official shared tasks,
including `dotnet/install` and its support source, compile in the suite.

Installation coverage includes fresh/repeated installs, same-version changed
builds, resource and permission fingerprints, immutable old builds, command
ownership, unowned destination conflicts, interrupted activation/recovery,
modified recovery state, cancellation, competing installers, unsafe identities
and paths, missing entry points, command aliases, and directory overlap checks.
The real shared-task integration test publishes a console fixture with a custom
`PublishDir`, then checks arguments, Unicode/spaced paths, current directory,
environment, stdin/stdout/stderr and exit status through the installed command.
It verifies repeat installation, a resource-only update and preservation of the
active application after a compilation error.

The real dotask CLI was also installed and updated in explicit temporary app/bin
directories. Its installed `--version` and basic greeting example passed. The
source build output policy remains under `/tmp/_dotnet`; no bin/obj/publish
override was introduced. Testing did not change the real global-tool installation,
shell profiles, user PATH, or existing shortcuts.

Both Windows shim architectures were cross-compiled with LLVM 22.1.8 and their
PE headers/resources were checked. They import only Kernel32 and need no managed
runtime. This is **not native Windows acceptance**. Windows-specific integration
branches cover the shipped shim's sidecars, argument and stream forwarding,
full-width exit codes and isolated console Ctrl+C; those branches do not run on
Linux. Native Windows x64 and macOS execution remain pending the CI matrix;
Windows ARM64 still needs its own native acceptance run. Linux-musl selection is
implemented but was not exercised on this glibc host.

See [installation](INSTALLATION.md) for the supported API, defaults and deferred
rollback/pruning/uninstall commands. The older NuGet-tool checks below remain
historical evidence for the optional tool-package route.

## Build-to-install documentation (2026-09-18)

The README now puts current-user installation immediately after the build step,
with platform-specific PATH instructions, an installed example, and explicit
same-version uninstall/reinstall steps. An isolated `--tool-path` smoke test on
Linux with .NET SDK 10.0.401 verified `--source ./artifacts/packages`, version
`0.1.0`, and `--no-http-cache`. Both installation and reinstallation produced
package bytes identical to the freshly built package. The installed command's
version and the documented greeting example passed.

The documentation gate and all 78 local Markdown links/anchors passed. No real
user-wide installation, shell-profile edit, or `dt` shortcut change was made.
This was a documentation update; the full source test suite was not rerun.

## Bootstrap and repository tasks (2026-09-18)

The current source gate is `./build.sh` on Linux/macOS or `.\build.cmd` on
Windows. It compiles this checkout, stages a temporary runner from the evaluated
publish output, and runs the required repository `verify` task in Release.
The Makefile, Make modules, and Python catalog generator have been removed.

On Linux with .NET SDK 10.0.401, the launcher passed the complete **179-test**
suite, solution whitespace checks, required documentation/Git whitespace checks,
and shared catalog verification. The 11 official tasks still compile in the suite.
New coverage includes required verification stages, option forwarding and early
failure, catalog generation/drift checks and invalid manifests, and real launcher
execution with a custom publish directory and paths containing spaces.
Launcher tests check default arguments, empty/spaced arguments, exit-code
preservation, staging cleanup, and refusal to run stale outputs after a failed build.
They also clean and republish the original outputs while the staged runner is alive.

A fresh source copy in a path containing spaces passed the same complete gate,
invoked from its parent directory. Its PATH retained the SDK and Git while
failure shims blocked installed `dotask`, `dt`, Make, and Python commands.
This proves the bootstrap does not depend on any of those tools. Separate Linux
probes verified missing-SDK diagnostics, publish-failure exit codes, and cleanup.
Repository output paths still follow the optional user-level MSBuild policy.

`./build.sh pack` produced the CLI NuGet package; its MIT metadata and included
license text were checked. The C# catalog generator's output matches the former
generator byte-for-byte for the current catalog. Local Markdown links/anchors
were also checked separately from the documentation task.

GitHub Actions now invokes these same launchers for verification and packaging
on Linux, Windows, and macOS. Native Windows batch execution and macOS acceptance
remain pending; this Linux run is not evidence that those CI jobs have passed.
No commit, push, public package publication, or global installation was performed.

## Shared-task distribution preview (2026-09-17)

Before the bootstrap migration, the Linux source verification passed with
**164 tests**, zero build warnings/errors, whitespace formatting, required docs,
and a fresh generated-catalog check. Coverage includes root configuration and
legacy migration, recursive/source-qualified names, selective HTTP downloads,
SHA-256 rejection, private originals, file/support ownership, required companions,
local edits and deletions, missing/corrupt tracking, dry runs, concurrent adds,
manual merge revision checks, rollback, and interrupted-operation recovery.
All 11 official starter tasks were compiled from their catalog sources.

A fresh-copy execution test removed the local cache and private originals, then
compiled/executed a source-qualified nested task call from the copied project.
Normal help/completion remain local. The built CLI's 30-target project-help smoke
check took 152–173 ms across five invocations (166 ms median) on this Linux host;
these observations are not cross-platform latency guarantees.

The installed `dt` preview was refreshed from the verified package. Smoke checks
covered project/CLI help, the repository's prerequisite orchestrator, local-catalog
listing, brace selections, required dependency installation, sync dry run, safe
removal, refusal to remove edited tasks, and execution after shared caches and
private originals were removed. The basic example's greeting and nested write
tasks also passed after migrating its configuration to the project root.

The online catalog and source files are prepared locally under `shared-tasks/`.
They have not been published to GitHub by this work. HTTP behavior is verified
with a controlled handler; live online-cache acceptance awaits publication.
Third-party sources, private GitHub authentication, other languages, and CLI
self-update remain deferred. Windows/macOS acceptance for these new features is
still pending; no remote CI run or release publication is claimed.

The first preview is developed on Linux with .NET SDK 10.0.401. Local checks
exercise real SDK compilation and child processes, not just parser mocks.

An earlier source verification passed: **137 tests**, a build with zero warnings
and errors, whitespace formatting, and documentation checks. A local .NET tool
package has also been installed into an isolated temporary tool directory and
used to execute the example with nested calls.

The automated suite covers discovery and overrides; XML metadata; YAML types,
duplicates, project identity, and defaults; case-insensitive binding; alias and make-style arguments;
project summaries and CLI-only help; help and completion without compilation;
paths with spaces; real package/project/include
references; compiler errors; nested execution and cycles; process argument
round-trips; cancellation; and filesystem operations.

Grouped filenames (`dotnet run.cs`) are covered by full/short-name resolution,
exact-name precedence, ambiguous aliases, duplicate full names, reserved commands,
help and completion, and real SDK compilation/execution. Both invocation forms
share full-name YAML defaults and runtime identity. Nested calls and cycle checks
also resolve aliases through the same catalog. Both the target list and detailed
help use short names alone when available; detailed help identifies the actual
task file on a `Source:` line beneath the description.

The refreshed packaged preview was also checked on Linux: short-only target
listing, full/short detailed help and completion, and execution of the renamed
repository `dotnet build.cs` through `dotask build` passed. The complete
`dotnet run.cs` example from the authoring guide was copied byte-for-byte into
two temporary projects with different application paths in YAML. Both ran from
subdirectories, one through `run` and one through `dotnet-run`, using the same
full-name defaults. Seven fresh packaged summary invocations after this change
had a 164 ms median (156–206 ms range); no targets were compiled by those summaries.

The reusable `dotnet check.cs` checks that `settings.solution` points to an existing
file and queries SDK, MSBuild, and formatter versions. An integration test embeds
the actual task file and runs it beside an invalid project and marker-writing
test/format targets: it succeeds without evaluating the project or invoking those
targets. `dt check` also passed in this
checkout. Temporary Linux fixtures with a controlled executable verified version
query arguments, failure diagnostics, and empty-version handling. These checks
do not validate NuGet dependencies.

Optional target calls have nine additional integration tests covering current
catalog lookup, full names and aliases, ambiguity, missing targets, parameter and
configuration forwarding, original child exit codes, pre-execution errors,
cycles, cancellation, and temporary-file cleanup. `TargetExistsAsync` finds
targets without compiling or running them, including targets with invalid
metadata or C# bodies. `ExecTargetIfExistsAsync` distinguishes `NotFound` from
`Failed`, including a child that exits with code 1.

The tests embed the actual `dotnet verify.cs` source and verify check/test/format
ordering, configuration forwarding, formatting in verification mode, skipping
missing targets, stopping on failures, and failing when no checks are available.
The refreshed installed preview's `dt verify -c Release` ran the SDK/tool checks
and all 125 tests in this checkout, then preserved exit code 2 from the formatting
target. That target also checks `.tasks`, where existing user edits have
brace-layout whitespace errors. Those edits were left intact; this local
orchestration run is not a clean formatting acceptance.
The installed preview also passed a temporary-project smoke check of the exact
optional-target example from `docs/TARGETS.md`, both with and without a test
target. The reusable verification target succeeded with just that test target
present and reported the other two checks as skipped.

Run the complete gate with `./build.sh` (Windows: `.\build.cmd`), as described in
the repository README. The GitHub Actions matrix schedules the same
tests on Windows, Linux, and macOS once this repository is hosted and CI runs.

## Acceptance boundaries

- Linux checks are local evidence only. Windows and macOS execution still need
  their CI/manual acceptance; adding a workflow is not a completed remote run.
- Completion was exercised on Linux using Bash 5.3, Zsh 5.9.2, Fish 4.9.2, and
  PowerShell 7.6.6. Checks included target names, separated/equals option values,
  directory overrides, and paths containing spaces. Bash has an automated adapter
  regression test; other shell checks were manual/native completion probes.
  These shell checks do not establish Windows or macOS runtime acceptance.
- The package is a local preview; no public feed publication, global installation,
  repository commit, or push is implied by verification.
- Services remain deferred.

## Help without compilation

Normal listing, `help`, and selected-target help read metadata and YAML without
invoking the SDK or creating a compilation cache. CLI-only `--help`/`-h` returns
usage before discovery or project reads; tests cover invalid YAML, a missing
explicit task directory, and invocation outside a project. Summary tests cover
optional identity, fallback names, shared settings, target options, and directory
overrides, with no CLI usage mixed in. Regression
tests cover an unusable SDK host, a nonexistent package, compiler errors in target
bodies, skipped execution requirements/required arguments, effective YAML defaults,
and metadata/default diagnostics. Execution still reports real compiler errors.

The current help layout passed all 34 focused help/layout/shell tests and the full
137-test source gate. Regression checks cover merging compatible options despite
different descriptions/defaults, keeping incompatible contracts separate,
showing only shared inline defaults, settings order/quoting, and the detailed-help
hint. Summary target lists and default breakdowns are omitted; individual target
help retains its exact description and default. The summary and target-help usage
examples matched actual output exactly, and all 58 local Markdown links/anchors
passed.

Wrapping tests cover 60/96/120 columns, narrow/unknown widths, aligned continuation
lines, long labels/tokens, intact surrogate pairs, and unwrapped completion data.
Linux pseudo-terminal checks against the refreshed installed preview verified that
the project summary, target help, and CLI help fit 96 and 60 columns. At 59 columns,
the summary matched redirected output exactly without wrapping. The checks also
confirmed that `tasks` appears last and settings paths without spaces are unquoted.

The sectioned target-help layout's earlier smoke checks covered full/short help
forms, invocation from a subdirectory, custom task
directories, omitted empty sections, remarks, and capabilities. `Source:` retained
the real filename and project-relative path beneath the target description,
aligned with that description even for long target names. Its tighter spacing
and single-quoted paths containing spaces matched the updated documentation
example exactly; paths without spaces stayed unquoted, including earlier checks
with custom task directories.
Both `dt build --help` and equivalent full-name help were exercised.

The refreshed local tool package passed the greeting and nested-call examples.
Measured after the project-summary/CLI-help split on Linux with .NET SDK 10.0.401,
invoking the packaged tool directly in seven fresh processes per case, with
stdout/stderr captured:

| Invocation                                                         | First measured run | Median | Range      |
| ------------------------------------------------------------------ | ------------------ | ------ | ---------- |
| `dotask`: repository's five targets                                | 160 ms             | 168 ms | 158–174 ms |
| `dotask`: new temporary project with thirty representative targets | 171 ms             | 167 ms | 164–179 ms |
| `dotask --help`: CLI usage only                                    | 19 ms              | 18 ms  | 18–20 ms   |

The thirty files were copies of the repository's target sources with distinct
filenames and the same shared settings. There is no metadata cache and no target
compilation in any case. Fresh processes do not imply a cold OS filesystem
cache. These are local observations, not cross-platform latency guarantees or
timing assertions in the test suite. The previous five-target help took about
3.3 seconds on repeated runs because it compiled each target sequentially.

Measure project summaries with an installed `dotask`/`dotask help` or
`dotnet /path/to/dotask.dll`. CLI-only `dotask --help` skips project reads entirely.
`dotnet run --project ...` adds SDK/project-launch overhead unrelated to help.

## Documentation verification (2026-09-17)

The usage and AI-assistant documentation was checked against CLI, metadata,
configuration, and library implementation. On Linux with .NET SDK 10.0.401:

- `dotnet build dotask.slnx -c Release --nologo` passed with zero warnings/errors.
- The former documentation gate, Git whitespace checks, and an additional local
  Markdown link/heading-anchor check passed. Its replacement, `verify-docs`, checks
  required documents and Git whitespace; it does not validate links or execute examples.
- The README/basic-example commands passed: listing, detailed help, defaults,
  aliases, case-insensitive choices, values with spaces, literal option-like
  values, rejected choices (exit 1), nested calls, and expected output-file text.
- The complete C# target and YAML were extracted from `docs/TARGETS.md` and run
  with a temporary console application. Both root invocation and upward discovery
  from a subdirectory passed in a project path containing spaces.
- The documented local-only NuGet configuration and tool install, uninstall,
  and reinstall commands passed in an isolated temporary directory. No global
  installation or shell-profile changes were made.
- All four shell scripts were emitted successfully; the documented Bash loader
  was exercised and returned `Debug`/`Release` completion candidates. This pass
  did not repeat interactive Zsh/Fish/PowerShell or other-OS acceptance.

These were documentation smoke checks. No runtime source changed, and the full
68-test suite was not rerun for this documentation update. Evaluated repository
build/intermediate/publish paths remained outside the source checkout.

## YAML task groups (2026-09-18)

On Linux with .NET SDK 10.0.401, `./build.sh` passed all 303 Release tests,
formatting, documentation, shared-catalog freshness, and bundled shim hashes.
The 34 new group cases cover strict YAML parsing, discovery and completion,
metadata-only help, sequential/repeated execution, explicit parameters and child
defaults, optional absence versus failures, child exit codes, mixed C#/YAML
cycles, empty-group policy, and cancellation. Shared-source enumeration still
excludes project `.task` groups.

`./build.sh --use-dir examples/basic/.tasks help greet` displayed the declared
steps and parameters. `./build.sh --use-dir examples/basic/.tasks greet` ran the
configuration check and greeting in order, printing `Hello from dotask, YAML group!`
and `Host: Linux; configuration: Release`, and silently skipped the absent
optional step. All 94 local links/anchors in the other changed Markdown files
resolved, and `git diff --check` passed. Native Windows/macOS acceptance remains
pending; these Linux results do not establish cross-platform acceptance.

## Interactive group wizard (2026-09-18)

On Linux with .NET SDK 10.0.401, `./build.sh` passed 326 Release tests, formatting,
documentation, catalog freshness, and bundled shim checks. The 23 wizard cases
cover canonical selection, effective defaults, typed values, manual entry,
reordering, cancellation/EOF, declined saves, file and target conflicts, symlink
protection, portable paths, help/completion, and redirected-input guidance.

A real Linux PTY session in a temporary project verified task search and
selection, boolean parameter entry, YAML preview with no file yet present, and
explicit save producing a valid `.task` file. A second PTY session verified that
Ctrl+C interrupts a blocked console read immediately with exit code 130.
All 83 local links/anchors in the other changed Markdown files resolved, and
`git diff --check` passed. Native Windows/macOS wizard acceptance remains pending.

The step-back follow-up passed the full gate and a Linux PTY scenario that added
one step, accidentally started another, used `:back` at task selection, then
saved the original step and description intact. Regression cases cover `:back`
at search, selection, optional choice, and every manual parameter prompt, plus
backing out of the first step. All 28 local links/anchors in the updated authoring
and usage references resolved.

## Temporary recovery state (2026-09-19)

On Linux, all 40 focused shared-task tests passed. `./build.sh` passed all 331
Release tests, formatting, documentation, catalog freshness, and shim hashes.
Coverage verifies removal after add/remove, no-change sync, rollback, and
successful recovery; pending recovery and later user edits remain protected.
Dry runs preserve idle state, recognized orphan staging is cleaned, and unknown
files or custom ignore contents are preserved. The checkout's old idle directory
was removed only after verifying its two generated marker files. `git diff --check`
passed. Native Windows/macOS acceptance remains pending.

## Verbose output (2026-09-20)

On Linux with .NET SDK 10.0.401, 93 focused tests and `./build.sh` passed. The full
gate ran 340 Release tests, formatting, documentation, catalog freshness, and
bundled shim checks. Coverage verifies concise and verbose summaries,
metadata-only help, global parsing/completion, and diagnostics inherited through
C# calls and YAML groups without changing task stdout or exit codes.

The source-built CLI displayed the expected concise and verbose help for
`examples/basic/.tasks`, retaining the detailed-help hint in both modes. All 79
checked local Markdown links/anchors resolved, and `git diff --check` passed.
Native Windows/macOS acceptance remains pending. No installation was changed.

## Shared-task listing status (2026-09-20)

On Linux, `./build.sh` passed 342 Release tests, formatting, documentation,
catalog freshness, and bundled shim checks. New tests cover aligned descriptions,
tracked/untracked/missing/absent tasks, actual cache comparison after catalog
refresh, unavailable cached files, private support-file changes, and listing
outside a project without creating task files. A source-built CLI listing using
an isolated cache and the repository catalog confirmed the compact `I`/`M`
column layout and legend. Updated regression assertions cover ✓, X, ?, and —
indicators for each project/cache state.
`git diff --check` passed. Native Windows/macOS acceptance remains pending.
