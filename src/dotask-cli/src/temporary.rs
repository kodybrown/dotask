//! One protected scratch root for native sessions, task compilers and children.
//! Keep the short alias: canonicalizing C:/tmp expands its user-temp junction.
use anyhow::Result;
use std::{ffi::OsString, fs, path::PathBuf, process::Command};

fn location(override_root: Option<OsString>) -> Result<PathBuf> {
  Ok(std::path::absolute(
    override_root.map(PathBuf::from).unwrap_or_else(|| "/tmp/_code".into()),
  )?)
}

// A predictable path in a shared /tmp must not let another account supply
// compiled tasks. Never follow, repair or take ownership of an unsafe root.
#[cfg(unix)]
fn prepare_root(path: &std::path::Path) -> Result<()> {
  use std::os::unix::fs::{DirBuilderExt, MetadataExt};
  fs::DirBuilder::new().recursive(true).mode(0o700).create(path)?;
  let info = fs::symlink_metadata(path)?;
  // SAFETY: geteuid takes no arguments and cannot fail.
  let owner = unsafe { libc::geteuid() };
  anyhow::ensure!(
    info.is_dir() && info.uid() == owner && info.mode() & 0o022 == 0,
    "Unsafe temporary root {}: expected a directory owned by the current user without group or other write access",
    path.display()
  );
  Ok(())
}

pub(crate) fn root() -> Result<PathBuf> {
  let root = location(std::env::var_os("DOTASK_DEV_TEMP_ROOT"))?;
  #[cfg(unix)]
  prepare_root(&root)?;
  #[cfg(not(unix))]
  fs::create_dir_all(&root)?;
  Ok(root)
}

pub(crate) fn directory(prefix: &str) -> Result<tempfile::TempDir> {
  Ok(tempfile::Builder::new().prefix(prefix).tempdir_in(root()?)?)
}

pub(crate) fn environment(command: &mut Command) -> Result<()> {
  let root = root()?;
  // Preserve explicit exec-step overrides. Only defaults are supplied here;
  // the parent process and persistent user/machine settings are never changed.
  for name in ["TEMP", "TMP", "TMPDIR", "DOTASK_DEV_TEMP_ROOT"] {
    if !command.get_envs().any(|(key, _)| key == name) {
      command.env(name, &root);
    }
  }
  Ok(())
}

#[cfg(test)]
mod tests {
  use super::*;

  #[test]
  fn default_is_protected_and_explicit_roots_are_not_nested() {
    assert_eq!(location(None).unwrap(), std::path::absolute("/tmp/_code").unwrap());
    let explicit = std::path::absolute("/tmp/_code/task with spaces").unwrap();
    assert_eq!(location(Some(explicit.clone().into_os_string())).unwrap(), explicit);
  }

  #[cfg(unix)]
  #[test]
  fn refuses_linked_or_shared_writable_roots_without_modifying_them() {
    use std::os::unix::fs::{symlink, PermissionsExt};
    let fixture = directory("dotask-root-").unwrap();
    let owned = fixture.path().join("owned");
    prepare_root(&owned).unwrap();
    let mode = || fs::metadata(&owned).unwrap().permissions().mode() & 0o777;
    assert_eq!(mode(), 0o700);
    let link = fixture.path().join("link");
    symlink(&owned, &link).unwrap();
    assert!(prepare_root(&link).is_err());
    for permissions in [0o720, 0o702] {
      fs::set_permissions(&owned, fs::Permissions::from_mode(permissions)).unwrap();
      assert!(prepare_root(&owned).is_err());
      assert_eq!(mode(), permissions);
    }
  }

  #[test]
  fn children_receive_defaults_without_replacing_explicit_settings() {
    let mut command = Command::new("unused");
    command.env("TEMP", "explicit temp").env_remove("TMPDIR");
    environment(&mut command).unwrap();
    let values: std::collections::BTreeMap<_, _> = command.get_envs().collect();
    assert_eq!(
      values[std::ffi::OsStr::new("TEMP")],
      Some(std::ffi::OsStr::new("explicit temp"))
    );
    assert_eq!(values[std::ffi::OsStr::new("TMPDIR")], None);
    assert_eq!(values[std::ffi::OsStr::new("TMP")], Some(root().unwrap().as_os_str()));
  }
}
