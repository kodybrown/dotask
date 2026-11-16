// dotask: 1
// description: Stage the inspected dotask executable and complete SDK layout without rebuilding the CLI.
// options:
//   - {name: profile, choices: [dev, release], default: release}
//   - {name: stage-dir, default: '', completion: directory}
//   - {name: configuration, alias: c, choices: [Debug, Release], default: Release}
//   - {name: deliver, type: bool, default: false, description: Copy the finished application to artifacts/releases/OS-ARCH.}
// requires: [{kind: file, value: _support/RustBuild.rs}, {kind: file, value: _support/ReleaseDelivery.rs}, {kind: task, value: build-sdks}]
// end-dotask
#[allow(dead_code)]
#[path = "_support/ReleaseDelivery.rs"]
mod release_delivery;
#[path = "_support/RustBuild.rs"]
mod rust_build;
use dotask_sdk::{json, BuildContext, Context, Result};
fn main() {
  dotask_sdk::run(task);
}
fn task(project: &BuildContext) -> Result<()> {
  let profile = project.string("profile")?;
  let binary = rust_build::inspected_executable(project, "dotask", profile)?;
  let directory = match project.string("stage-dir")? {
    "" => binary.parent().context("Executable has no directory")?.to_path_buf(),
    value => project.path(value),
  };
  rust_build::external_directory(project, &directory)?;
  std::fs::create_dir_all(&directory)?;
  rust_build::external_directory(project, &directory)?;
  let destination = directory.join(binary.file_name().unwrap());
  if destination != binary {
    std::fs::copy(&binary, &destination)?;
  }
  let helper = rust_build::inspected_executable(project, "dotask-doinstall-create-installer", profile)?;
  let destination = directory.join(helper.file_name().unwrap());
  if destination != helper {
    std::fs::copy(helper, &destination)?;
  }
  project.exec_target(
    "build-sdks",
    json!({
      "stage-dir": directory.join("sdk"), "configuration": project.string("configuration")?
    }),
  )?;
  std::fs::copy(project.path("LICENSE.md"), directory.join("LICENSE.md"))?;
  if project.boolean("deliver")? {
    // Reuse the guarded inventory delivery used by release packaging. SDK files
    // are staged from their declared source inventory, not a wholesale bin copy.
    let files = [
      binary.file_name().unwrap(),
      destination.file_name().unwrap(),
      std::ffi::OsStr::new("LICENSE.md"),
    ]
    .into_iter()
    .map(|name| std::fs::canonicalize(directory.join(name)))
    .collect::<std::io::Result<Vec<_>>>()?;
    let delivered = release_delivery::deliver(project, &directory, &files[0], &files)?;
    release_delivery::check_path(&delivered.parent().unwrap().join("sdk"), true)?;
    project.exec_target(
      "build-sdks",
      json!({"stage-dir":delivered.parent().unwrap().join("sdk"), "configuration":project.string("configuration")?}),
    )?;
    println!("Delivered application: {}", delivered.parent().unwrap().display());
  }
  println!("Application: {}", directory.display());
  Ok(())
}
