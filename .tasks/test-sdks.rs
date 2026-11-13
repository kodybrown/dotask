// dotask: 1
// description: Test the maintained C# helper and native CLI integration fixtures.
// options:
//   - { name: configuration, alias: c, choices: [Debug, Release], default: Release }
//   - { name: doinstall-tools, type: path, description: 'Prebuilt runtime, builder, and launcher template; otherwise DOINSTALL_TOOL_DIR.' }
// requires: [{ kind: tool, value: go }, { kind: tool, value: dotnet }, { kind: setting, value: solution }]
// end-dotask
use dotask_sdk::{BuildContext, Result};
fn main() {
  dotask_sdk::run(task);
}
fn task(project: &BuildContext) -> Result<()> {
  println!("C# helper/native integration: builds and runs disposable consumer projects.");
  println!("Expected rejection diagnostics can appear; the final test summary determines success.");
  // Verification consumes prebuilt tools just like a consumer project. Source
  // preparation is an explicit development/CI step, not an execution side effect.
  let tools = project
    .string("doinstall-tools")
    .ok()
    .map(std::path::PathBuf::from)
    .or_else(|| std::env::var_os("DOINSTALL_TOOL_DIR").map(std::path::PathBuf::from))
    .ok_or_else(|| dotask_sdk::anyhow!("Supply --doinstall-tools PATH or set DOINSTALL_TOOL_DIR to prebuilt, host-matching doinstall, doinstall-builder, and doinstall-launcher tools. To build a development checkout explicitly, run build.cmd _/doinstall/build --stage-dir PATH (Unix: ./build.sh)."))?;
  let tools = project.path(tools);
  for name in ["doinstall", "doinstall-builder", "doinstall-launcher"] {
    let file = tools.join(format!("{name}{}", if cfg!(windows) { ".exe" } else { "" }));
    if !file.is_file() {
      dotask_sdk::bail!("Required prebuilt doinstall tool is missing: {}", file.display());
    }
  }
  // Keep timings and diagnostics outside source. The TRX report distinguishes
  // compilation/restore overhead from individual consumer and timeout fixtures.
  // DoInstall deliberately rejects junctions in installation/extraction paths.
  // Resolve the protected alias once for these native consumer fixtures and
  // their children; these are the same protected files, not another temp root.
  let temporary = std::fs::canonicalize(std::env::temp_dir())?;
  let temporary = temporary.to_string_lossy();
  let temporary = temporary.strip_prefix(r"\\?\").unwrap_or(&temporary);
  let reports = std::path::Path::new(temporary).join("dotask/dotnet/test-results").join(format!(
    "sdks-{}-{}",
    std::process::id(),
    std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH)?.as_nanos()
  ));
  println!("Per-test timing report: {}", reports.join("dotask-sdks.trx").display());
  // Direct SDK invocation keeps repository verification authored in Rust while
  // preserving consumer C# task and helper-library regression coverage.
  project.execute(
    project
      .command("dotnet")
      .env("DOINSTALL_TOOL_DIR", tools)
      .env("TEMP", temporary)
      .env("TMP", temporary)
      .env("TMPDIR", temporary)
      .env("DOTASK_DEV_TEMP_ROOT", temporary)
      .arg("test")
      .arg(project.setting_path("solution")?)
      .args([
        "--logger",
        "trx;LogFileName=dotask-sdks.trx",
        "--results-directory",
      ])
      .arg(reports)
      .args([
        "--nologo",
        "-m:1",
        "-nr:false",
        "-c",
        project.string("configuration")?,
      ]),
  )
}
