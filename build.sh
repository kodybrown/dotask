#!/usr/bin/env bash
set -euo pipefail

# Always use this checkout's tasks, even when called from another directory.
cd -- "$(CDPATH= cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd -P)"
# Child tools and nested launchers share a protected scratch base. This changes
# only this process tree, leaving the user's persistent temp settings untouched.
export DOTASK_DEV_TEMP_ROOT="${DOTASK_DEV_TEMP_ROOT:-/tmp/_code}"
# Refuse foreign caches before running Cargo or staging executable code.
mkdir -p -m 700 -- "$DOTASK_DEV_TEMP_ROOT"
if [[ -L "$DOTASK_DEV_TEMP_ROOT" || ! -O "$DOTASK_DEV_TEMP_ROOT" ]] ||
   ! private_root=$(find "$DOTASK_DEV_TEMP_ROOT" -prune ! -perm -020 ! -perm -002 -print) ||
   [[ -z "$private_root" ]]; then
  echo "Unsafe temporary root: $DOTASK_DEV_TEMP_ROOT (requires user ownership and no group or other write access)" >&2
  exit 1
fi
export TMPDIR="$DOTASK_DEV_TEMP_ROOT"
export GOCACHE="${GOCACHE:-$DOTASK_DEV_TEMP_ROOT/dotask/go/objects}"
export GOTMPDIR="${GOTMPDIR:-$DOTASK_DEV_TEMP_ROOT}"
export CARGO_TARGET_DIR="${CARGO_TARGET_DIR:-$DOTASK_DEV_TEMP_ROOT/${PWD#/}/target}"

dotask_bootstrap_dir="$(mktemp -d "${TMPDIR:-/tmp}/dotask-bootstrap.XXXXXXXX")"
trap 'rm -rf -- "$dotask_bootstrap_dir"' EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

# Build both native executables before staging; consumers never compile helpers.
cargo build --manifest-path Cargo.toml --package dotask-cli --locked --profile bootstrap

# Cargo locates its output. The runner stages itself and exits before tasks can
# rebuild it, so neither a JSON parser nor a .NET toolchain is needed here.
cargo run --manifest-path Cargo.toml --package dotask-cli --bin dotask --locked --profile bootstrap -- __stage-runner "$dotask_bootstrap_dir"
export DOTASK_SOURCE_RUST_SDK="$PWD/src/dotask-sdk"
export DOTASK_SOURCE_ROOT="$PWD"
export DOTASK_SOURCE_SDK_STAGE="$dotask_bootstrap_dir/sdk"
"$dotask_bootstrap_dir/dotask" "$@"
