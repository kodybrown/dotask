mod bindings;
mod catalog;
mod cli;
mod completion;
mod configuration;
mod csharp_tasks;
mod declarative;
mod execution;
mod file_steps;
mod frontmatter;
mod go_tasks;
mod help;
mod host;
mod http_steps;
mod initialization;
mod process;
mod process_output;
mod process_steps;
mod project;
mod rust_tasks;
mod shared;
mod shared_files;
mod task_metadata;
mod temporary;
mod transaction;
mod wizard;
mod workflow_values;
mod yaml;

#[cfg(test)]
mod regression_tests;

fn main() {
  // Preserve the full Windows exit code; ExitCode::from(u8) would truncate it.
  std::process::exit(cli::run(std::env::args_os().skip(1).collect()));
}
