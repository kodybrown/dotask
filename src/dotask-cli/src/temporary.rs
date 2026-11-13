//! One protected scratch root for native sessions, task compilers and children.
//! Keep the short alias: canonicalizing C:/tmp expands its user-temp junction.
use anyhow::Result;
use std::{ffi::OsString, fs, path::PathBuf, process::Command};

fn location(override_root: Option<OsString>) -> Result<PathBuf> {
  Ok(std::path::absolute(
    override_root.map(PathBuf::from).unwrap_or_else(|| "/tmp/_code".into()),
  )?)
}

pub(crate) fn root() -> Result<PathBuf> {
  let root = location(std::env::var_os("DOTASK_DEV_TEMP_ROOT"))?;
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
