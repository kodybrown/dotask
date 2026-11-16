# dotask

"Portable project tasks, in the language of your choice, for any platform."

Portable project tasks written as individual task files, with YAML `.task`
groups for composing existing tasks.

Use `dotask --create-task` for interactive group creation. Put targets in
`.tasks/`, describe the tasks using a common YAML comment header, and keep
project-specific settings in `.dotasks.yaml`. Copy the same target file between
projects without a registration step.

```text
.dotasks.yaml
.dotasks-lock.yaml
.tasks/
  build.cs
  _/dotnet/build.cs
  _/dotnet/run.cs
  package-app.cs
```

This is a **0.1 preview**. Release automation targets Windows x64 and Linux x64
(Ubuntu 22.04 / glibc 2.35) only; macOS is outside the release/CI scope. See
[verification status](docs/VERIFICATION.md).

Use **.NET SDK 10.0.300 or later in the .NET 10 family** for C# execution, and
**Rust 1.95+/Cargo** for Rust execution. Go tasks use an installed stable
**Go 1.22+** compiler with automatic toolchain downloads disabled. The .NET SDK compiles C# targets; a
runtime-only installation is insufficient. Run `dotnet --version` from the
project directory to check the selected SDK. The project's `global.json` can
select an older SDK even if a suitable one is installed.

## Start here

- **Build dotask:** [build and verify this checkout](#build-and-verify).
- **Already ran the build?** [Install dotask for your user account](#install-dotask).
- **Try it without installing:** [run the included example](#try-the-example-without-installing).
- **Use it in a project:** [commands, discovery, completion, and troubleshooting](docs/USAGE.md).
- **Write or reuse tasks:** [complete example and authoring reference](docs/TARGETS.md).
- **Use an AI assistant:** [task workflow, API rules, and reusable agent instructions](docs/AI-ASSISTANTS.md).
- **Work on dotask itself:** read [AGENTS.md](AGENTS.md), then [development](#development).

## Build and verify

From the repository checkout, run the fast checks during routine development:

```sh
# Linux or macOS
./build.sh test
```

```powershell
# Windows (PowerShell or cmd.exe)
.\build.cmd test
```

Fast `test` checks Rust core logic, native CLI metadata/smoke, the Rust SDK,
documentation and catalog freshness. It needs Rust/Cargo and Git, without .NET,
Go or doinstall tools. It skips compiler and installer integration and does not
produce an inspected release build. Existing language-specific targets such as
`test-sdks` and `test-go` remain available for affected integrations.

Use `./build.sh test-all` (Windows: `.\build.cmd test-all`) for complete
verification before release or after language/SDK, installer, bootstrap or
release-tooling changes. CI always runs this complete suite. The .NET SDK, Git,
Rust 1.95+ with rustfmt, clippy and the host linker, and
stable Go 1.22+ with gofmt are required for the complete gate; dotask does not need to be installed. The release publisher simulation
in the full gate also requires Bash and `jq` (Git Bash on Windows).
The launchers compile this checkout, stage a temporary runner, and use it to run
the requested tasks using an unoptimized, isolated bootstrap profile. `test-all`
is the complete repository gate: the shared Rust
build/tests followed by dotask's required extra `verify` checks for SDKs,
external installer adapters, task formatting, documentation and the catalog.
Supply prebuilt doinstall tools through `--doinstall-tools PATH` or
`DOINSTALL_TOOL_DIR`; source preparation is a separate explicit action.
The temporary runner is removed when the launcher finishes normally or reports a failure.

**After a successful build, install dotask using the next section.** Building
does not install the command, update an existing installation, or add anything
to PATH. If you only want to try the example, you can
[continue without installing](#try-the-example-without-installing).

## Install dotask

To use `dotask` from any project, install it for your current user account.
From this checkout, first create the installer with
`build.cmd create-dotask-installer` (Unix: `./build.sh create-dotask-installer`).
This builds and tests a portable archive and self-extracting launcher containing
the complete application/SDK payload. For CI, use the portable delivery; see
[native releases and pinned downloads](docs/RELEASING.md). Then install that existing output:

**Windows (PowerShell):**

```powershell
.\build.cmd install
```

**Linux/macOS (Bash or Zsh):**

```sh
./build.sh install
```

The task uses the last successful installer record created by packaging.
Consumers can instead select the highest version using `settings.installer.installer_file`
and run its standalone installer. Installation never rebuilds. Missing configuration
provides an example and interactive setup using recorded builds or discovered
files; see [installer selection and setup](docs/INSTALLATION.md#find-and-run-an-existing-installer).
Dotask's payload contains only the native Release command,
the adjacent dotask-doinstall-create-installer native helper,
`sdk/dotnet/Dotask.dotnet.dll`, the Rust helper source crate in `sdk/rust/`, the Go SDK in `sdk/go/`, license, notices and provenance,
and installs it without administrator access. Each version/build gets a separate
directory; older builds are retained. Windows gets a small `.exe` launcher and
`.shim` file; Linux/macOS get a symlink. No shim compiler is needed.

The console installer prompts by default; use `--non-interactive` for
automation.

A stable command always lives in the chosen application directory. It offers an
additional command (default No), suggesting that directory's parent. `--bin-dir`
selects and enables an additional location; `BIN` is not consulted. On Windows,
the installer offers to add the selected command directory to your user PATH,
skipping that question when it is already present. Reopen your terminal
afterward.

On Linux/macOS, add the selected directory to your shell's PATH yourself:

- **Bash:** add `export PATH="$HOME/.local/lib/dotask:$PATH"` to `~/.bashrc`.
- **Zsh:** add that line to `~/.zshrc`.
- **Fish:** run `fish_add_path "$HOME/.local/lib/dotask"`.

Pass installer options through `--installer-args` as a JSON array; see the
[installer examples](docs/INSTALLATION.md#build-and-install-dotask-itself).

For a custom command directory, substitute its path. The installer prints the
selected installation location; it never edits shell profiles. Then run `dotask
--version`; the application reports `dotask MAJOR.MINOR.PATCH+yyMM.ddhh (built
YYYY-MM-DDTHH:mm:ssZ)`. The committed Cargo version controls precedence; build
time is human metadata. Full Git commit and dirty status remain in `__build-info`.

The installation is independent of this source checkout. To check which command
your shell resolves, use `command -v dotask` on Bash/Zsh or `Get-Command dotask
-All` on PowerShell. An existing global tool or `dt` shortcut is not changed.

See [installation](docs/INSTALLATION.md) for directories, overrides, safe
updates, and moving from the earlier NuGet global-tool installation.

### Try the installed command

While still in this checkout, run the included example:

```text
dotask --use-dir examples/basic/.tasks hello -n Ada -c Release
```

It should print `Hello from dotask, Ada!` and `configuration: Release`. You can
then change to another project containing its own `.dotasks.yaml` and `.tasks/`,
run `dotask` to see its tasks, and run `dotask TARGET` to execute one. Installing
the CLI does not add task files to other projects. See
[project setup and task authoring](docs/TARGETS.md#a-complete-target) and
[shared tasks](docs/SHARED-TASKS.md) for that next step.

### Replace an existing installation after source changes

Run the installation task again after changing source:

```sh
./build.sh install
```

On Windows, use `.\build.cmd install`. Use the same directory overrides as your
first installation. A content fingerprint distinguishes builds with the same
version, so no uninstall is necessary. The command switches after copying and
validation succeed. An unchanged build is checked and reused.
If you deleted the installed launcher, the same command recreates it using the
existing installation records. Changed or replaced launchers remain protected;
do not delete ownership records to bypass a conflict.

## Try the example without installing

Pass any dotask command after the launcher. For the basic example on Linux/macOS
(replace `./build.sh` with `.\build.cmd` on Windows):

```sh
./build.sh --use-dir examples/basic/.tasks
./build.sh --use-dir examples/basic/.tasks hello -n Ada -c Release
./build.sh --use-dir examples/basic/.tasks write
```

The greeting should include `Hello from dotask, Ada!` and `configuration: Release`.
`write` calls `check` and `hello`, then creates or replaces
`examples/basic/artifacts/example.txt` with `Written by dotask.` and a newline.
The SDK also writes compilation/cache output. See the
[example walkthrough](examples/basic/README.md) for all commands and expected results.

The source checkout also contains
`build`, `run`, `test`, `test-all`, `format`, `clippy`, `update-version`, `build-sdks`,
`test-sdks`, `test-go`, `check`, `verify`, and `verify-docs` targets in its own
[.tasks](.tasks/) directory.

Here, `check` checks Git availability. `build` formats, lints, builds and scans
the native CLI, then stages all three SDKs. `run` executes that inspected binary after
staging. `build` and `run` use Cargo's incremental `dev` profile by default.
Pass `--profile release` for fully optimized binaries. `test` runs fast development
checks. `test-all` builds/tests the release profile,
then requires `verify` for the Rust SDK,
C#/Go SDK and native integration, task formatting, docs, catalog and whitespace.
`test-go` also requires the prebuilt doinstall tools and explicitly runs the
native Go installer fixture, which is excluded from generic Cargo-only tests.
Standalone `verify` performs only those extra checks and requires a prior inspected
build; it never calls `test`. No arguments list available tasks. The independent
doinstall tools are supplied separately for adapter verification using
`--doinstall-tools` or `DOINSTALL_TOOL_DIR`; verification never builds them
implicitly. Install the two products independently and opt into dotask's shared
adapters when needed.
For dotask's complete local installer workflow, run
`./build.sh create-dotask-installer` (Windows: `.\build.cmd create-dotask-installer`).
It consumes prebuilt doinstall tools, runs the complete dotask gate, and packages
the inspected snapshot without installing it. Explicit `--source ../doinstall`
selects source development and verifies that project too; it is not a shared task.
Destination machines need Rust only to execute Rust tasks and a .NET SDK only
to execute C# tasks. The standalone installer needs neither toolchain.
See [installer tasks and schema](docs/INSTALLATION.md).
The reusable `dotnet/verify` target still offers optional
checks for consuming projects. Use the launchers for work on dotask itself so
rebuilds run from a separate executable snapshot.

## Optional: install only inside this checkout

Use the standalone installer with explicit isolated locations. This uses the
same native payload as current-user installation, without changing the normal
installation. On Windows:

```powershell
.\build.cmd install --installer-args '["--non-interactive","--set","add-to-path=false","--install-dir","C:/tmp/_code/dotask-local-preview/app","--bin-dir","C:/tmp/_code/dotask-local-preview/bin"]'
& 'C:/tmp/_code/dotask-local-preview/bin/dotask.exe' --version
```

On Unix, use `./build.sh install` and absolute temporary install/bin paths in the
same JSON argument array. Uninstall through the retained installer inside the
chosen application's `installer/` directory. Do not use `dotnet tool install`
for the native payload. The maintained C# project is a task helper library.
## Select task implementations

C#, Rust and Go tasks can coexist as `tools/check.cs` and `tools/check.rs`. Choose an
implementation explicitly when the extensionless name is ambiguous:

```sh
dotask tools/check --lang rust
```

`--add GROUP` selects all available group implementations. `--lang csharp|rust|go`
filters shared list/save/add/sync/remove selections; declared dependencies can
use another language. Sync updates recorded variants and preserves ownership,
local edits, and no-op tracking bytes. For execution/help, `--lang` filters only
the requested target and does not flow into nested calls. Conflicting extensions
and ambiguous matches fail. It does not execute entire directories.
See [shared tasks](docs/SHARED-TASKS.md).

## Tasks without a language toolchain

Use declarative `.task` files to run apps directly with executable, argument-list,
and cwd fields, or compose other targets. Typed options, exact parameter/setting
references and simple boolean conditions support reusable commands without
compiling task code. See [process steps](docs/TARGETS.md#direct-process-steps).

The Git group now supplies only `git/check.task`:

```sh
dotask --add git
dotask git/check --whitespace
```

This needs dotask and Git, with no Rust/.NET SDK. Old tracked `.cs`/`.rs` consumer
copies require explicit removal/addition; sync does not migrate ownership.

## Initialize a project

With the current `dotask` installed, run this **from the project directory you
want to initialize**:

```sh
dotask --init
dotask
```

This creates an empty `.tasks/` directory and `.dotasks.yaml`, using the directory
name for the project name:

```yaml
version: 1
name: "MyProject"
description: ''
settings: {}
```

Edit the description and shared settings, then write your own tasks or select
shared tasks with `dotask --add "dotnet/{build,run,format}"`. Commit the
configuration and task files. The lock file is created when shared tasks are added.
Initialization is offline, needs no language SDK, and safely preserves existing
files when repeated. It initializes the current directory even inside another
DoTask project; it does not search parent directories.

Use `dotask --init --help` for details, including custom task directories and
existing-configuration handling. The [initialization reference](docs/USAGE.md#initialize-a-project)
describes those rules. The source bootstrap launchers always select their own
checkout, so use the installed command from the intended project directory when
initializing another project.

## Commands

With `dotask` on PATH, run these from the checkout root:

```text
dotask
dotask --help
dotask help build
dotask build --configuration Release
dotask build -c Release
dotask dotnet-build -c Release
dotask verify -c Release
dotask build configuration=Release
dotask --use-dir examples/basic/.tasks hello -n Ada
```

`build`, `run`, `publish`, and similar names are ordinary project-defined targets,
not built-in dotask commands. Available targets depend on the selected `.tasks`
directory. Use `dotask --init` to create the project structure, then write task
files or add shared tasks. Bare `init` remains an ordinary task name.

Shared tasks live at `.tasks/<source>/<group>/<task>.cs`. Their full names are
paths such as `_/dotnet/build`; `dotnet/build` and `build` work when
unique. A top-level `build.cs` can orchestrate multiple groups. Old space-grouped
filenames remain supported. Use source-qualified names in calls between tasks.

The target list shows each file once using its short name when available;
detailed target help shows the same label and the actual source file. Completion
supports both invocation forms. Use full names
for YAML target defaults and reusable nested calls;
see [target naming](docs/TARGETS.md#target-names).

`dotask` and `dotask help` show only the current project's name, description,
shared settings, targets, and target options when `--verbose` is supplied.
By default they show only Targets and the detailed-help hint. `dotask --help` (or `-h`) shows only
CLI usage and works without a project. `dotask help build` shows just that target.
Set the optional project identity in `.dotasks.yaml`:

```yaml
version: 1
name: MyApp
description: Build, test, and publish MyApp.
settings:
  solution: MyApp.slnx
```

If `name` is omitted, the project directory's name is used. These top-level
identity fields are separate from shared `settings` accessed through `project.Config`.

Project summaries and target help read YAML task headers and project settings without compiling,
restoring packages, or running target code. Metadata and default-value errors
appear beside affected targets; compiler errors are reported when you run a
target. Completion only reads metadata and paths. See the [usage guide](docs/USAGE.md)
for discovery, argument rules, exit codes, and troubleshooting.

## Downloadable shared tasks

```sh
dotask --list "dotnet/*"
dotask --add "dotnet/{build,run,format}"
dotask --sync --dry-run
dotask --sync
```

Shared tasks are copied into the project and committed with `.dotasks.yaml` and
`.dotasks-lock.yaml`. Existing handwritten files and locally modified shared tasks
are protected. Private tasks use the same workflow without publishing anything.
Normal execution/help/completion stay offline and use the committed project files.

Maintainer catalog generation is also a C# task: `./build.sh catalog`
(Windows: `.\build.cmd catalog`).

The official catalog is prepared under [shared-tasks](shared-tasks/) but must be
published before live online downloads work. Private tasks and the local preview
catalog work now. See [shared-task usage, conflict handling, and preview setup](docs/SHARED-TASKS.md).

## Shell completion

Load the integration for your current shell, with `dotask` on PATH. Choose one
block below.

**Bash:**

```sh
source <(dotask completion bash)
```

**Zsh:** initialize completion first if your shell has not already done so.

```zsh
autoload -Uz compinit
compinit
source <(dotask completion zsh)
```

**Fish:**

```fish
dotask completion fish | source
```

**PowerShell:**

```powershell
dotask completion powershell | Out-String | Invoke-Expression
```

Targets, full option names, aliases, declared choices, booleans, and declared
file/directory values are completed. The selected `--use-dir` is honored.
These commands print/load a script; dotask does not edit your shell profile.
Try `dotask --use-dir examples/basic/.tasks hello --configuration ` followed by
Tab: it should offer `Debug` and `Release`. See [completion details](docs/USAGE.md#shell-completion).

## Development

```sh
./build.sh                         # List available tasks
./build.sh test                    # Fast core/CLI/SDK checks
./build.sh verify                  # Extra checks after a successful inspected build
./build.sh test-all                # Complete language/installer/release gate
./build.sh test-sdks -c Release    # Run C# helper/native integration tests
./build.sh verify-docs             # Required docs and Git whitespace
./build.sh git/check --whitespace  # Git availability and staged/unstaged whitespace
./build.sh catalog --verify        # Check shared source hashes/metadata
./build.sh catalog                 # Regenerate the shared catalog
./build.sh build                   # Build the native CLI and prepare SDKs
./build.sh run --args '["--version"]' # Build/stage once and execute the scanned binary
./build.sh format --check          # Check project and canonical task Rust formatting
./build.sh clippy                  # Strict workspace lint
./build.sh update-version --dry-run # Preview explicit patch preparation
./build.sh create-dotask-installer # Test/package using prebuilt doinstall tools
./build.sh install                 # Run the latest existing installer for this user
./build.sh help                    # Project task help
```

On Windows use `.\build.cmd` with the same arguments. With no arguments the
launchers list available tasks. Every supplied argument is forwarded unchanged.
For JSON through `build.cmd` in PowerShell, escape the inner quotes:
`.\build.cmd run --args '[\"--version\"]'`.
Build/run/test/installer creation preserve the package version. After testing,
run `update-version` explicitly for a patch increment, or choose
`--increment-minor` or `--increment-major`; `--dry-run` previews without writes.
The task edits only `src/dotask-cli/Cargo.toml` and its local Cargo.lock entry,
without building or running Git operations. Review and commit version changes
with the intended source/changelog; the Rust SDK and .NET helper have independent
package versions.
`./build.sh help` displays project help, while `./build.sh --help` displays CLI help.
Both launchers select the checkout containing the script even when called from
another directory; relative task paths and `--use-dir` start at that checkout.

The bootstrap builds the native runner with Cargo's `bootstrap` profile
(inheriting release settings) and copies it into
a unique temporary directory, allowing tasks to rebuild the original outputs on
Windows. Rust tasks use the source SDK. Executing a C# task prepares the maintained
helper through `build-sdks`, using evaluated MSBuild `PublishDir`; `build` also
prepares SDKs for a distributable app. With `--use-dir`, SDK preparation still uses
the bootstrap checkout's tasks/configuration; the consumer retains its own root
and settings. A task's `-c Debug` selects its C#
configuration independently. First C# use can restore NuGet packages.
The explicit `install` task runs the recorded existing installer; creation is separate.

Windows staging lives in `.tasks/misc/prepare-bootstrap.ps1`; Bash stages the
same layout. These launchers only build/stage the runner. Discovery accepts
`.cs`, `.rs`, and `.go` targets and declarative `.task` YAML groups.

After adding, editing, renaming, or removing a shared task or one of its declared
support files, run `./build.sh catalog` **after your final edits/formatting and
before committing**. Commit the regenerated `shared-tasks/catalog.json` with the
sources. Run `./build.sh test` afterward; its catalog verification fails if the index
is stale and never rewrites it. `catalog.rs` uses the CLI's compiler-free metadata
transport. All metadata is read natively from ordinary-comment YAML headers.

`verify-docs` checks required files, then calls its declared `git/check` dependency
with `--whitespace` to check staged and unstaged Git diffs. Plain `git/check` only
checks Git availability and works outside repositories. The whitespace checks
do not require a clean working tree and do not inspect untracked files.
`verify-docs` does not validate Markdown links or execute examples. Check those separately
when changing documentation. Focused test runs may use `dotnet test dotask.slnx
-c Release --filter ...` directly. To check the maintained C# helper and test
source formatting, run `dotnet format dotask.slnx whitespace --verify-no-changes`.
Canonical reusable tasks live in `shared-tasks/`; installed copies under `.tasks/_/`
remain identical. Generic .NET build/format/package tasks belong to consuming
projects; they do not build a managed dotask executable.

Repository builds respect an existing user-level `Directory.Build.props` output
policy. Runtime task builds use an isolated external cache. Windows and Linux
verification is configured in [.github/workflows/release.yml](.github/workflows/release.yml).
Local results are documented in [docs/VERIFICATION.md](docs/VERIFICATION.md).

The [documentation index](docs/README.md) links to all guides and design contracts.

## Rust CLI development preview

The root Cargo workspace contains `src/dotask-cli` and `src/dotask-sdk`,
with a single root `Cargo.lock` and release profile. The new CLI builds a native
`dotask` executable. The installer is the independent [doinstall project](https://github.com/kodybrown/doinstall). The Rust CLI is the bootstrap
runner and installer payload, and the sole executable implementation.
The C# task authoring library and shared tasks remain maintained components.
See the [transition design](docs/DESIGN.md#rust-cli-transition) for the agreed
replacement stages and future task-language selection.

Build and try the Rust CLI on Windows:

```powershell
.\build.cmd build
& '.\artifacts\releases\windows-x64\dotask.exe' --help
& '.\artifacts\releases\windows-x64\dotask.exe' --version
& '.\artifacts\releases\windows-x64\dotask.exe' --use-dir .\examples\basic\.tasks hello --name Rust
```

On Linux x64:

```sh
./build.sh build
./artifacts/releases/linux-x64/dotask --help
./artifacts/releases/linux-x64/dotask --version
./artifacts/releases/linux-x64/dotask --use-dir ./examples/basic/.tasks hello --name Rust
```

The preview runs `.cs`, `.rs`, and `.go` tasks and `.task` groups, including parameters,
YAML defaults, nested calls, structured installer results, exit codes, and Ctrl+C.
Bare invocation and `help` list project tasks; `help TARGET` and `TARGET --help`
read metadata without compilation. CLI-only `--help`/`-h` and `--version` need
no language host. Keep `sdk/dotnet/Dotask.dotnet.dll`, `sdk/rust/`, and `sdk/go/` beneath the
executable's directory.
Go tasks use an installed stable Go 1.22+ compiler and the bundled standard-library
SDK under `sdk/go/`, with external isolated snapshots and no toolchain downloads.
See the [Go example](examples/go/README.md) and [Go authoring contract](docs/TARGETS.md#go-tasks).
Metadata for all code-task languages needs no toolchain; C# compilation delegates to
the selected installed .NET SDK. No SDK, runtime, Roslyn or managed host is bundled.

The native CLI also implements `--init`, shared-task listing/save/add/sync/remove,
shell completion, full project/target help, and `--create-task`. Configuration,
binding, requirements, and YAML groups run in Rust. Initialization and YAML-only
projects need no .NET host. Existing shared-task ownership, local-edit protection,
and recovery journals are preserved. Rust tasks use the bundled `sdk/rust/` sources;
see [Rust authoring](docs/TARGETS.md#rust-tasks). Shared Rust language variants and
language selection remain pending. These build commands do not install or replace an active CLI.

Use `test` through the launcher for its tests, rustfmt, and clippy.
The complete repository gate requires those checks too. `.cargo/config.toml`
sets the target directory to `/tmp/_code/dotask/target` (on Windows, under the
current drive's `tmp` directory). Build tasks, support staging, packaging, and
native tests query `cargo metadata` for the evaluated directory and honor an
explicit `CARGO_TARGET_DIR` override. Launchers mirror the checkout path under
`/tmp/_code` for isolated Cargo output, preserve explicit overrides, and deliver
the finished runnable app/SDKs to `artifacts/releases/<os>-<arch>/`. Direct Cargo
uses the portable fallback; on Windows set `RUSTFLAGS=-C target-feature=+crt-static`
to match the task's static CRT build.

## License

dotask is licensed under the [MIT License](LICENSE.md).
Copyright (c) 2026 Kody Brown.
