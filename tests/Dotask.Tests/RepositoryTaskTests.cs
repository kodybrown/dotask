using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DoTask.Tests;

public sealed class RepositoryTaskTests
{
  [Fact]
  public async Task InstalledSharedTasksMatchCanonicalSources()
  {
    // Compilation alone misses stale nested calls. Compare the actual runnable
    // repository copies so a source rename cannot leave the build gate behind.
    var assembly = typeof(RepositoryTaskTests).Assembly;
    const string prefix = "InstalledShared/";
    var copies = assembly.GetManifestResourceNames().Where(name => name.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
    Assert.NotEmpty(copies);
    foreach (var copy in copies) {
      using var installed = assembly.GetManifestResourceStream(copy)!;
      using var canonical = assembly.GetManifestResourceStream("Shared/" + copy[prefix.Length..]);
      Assert.NotNull(canonical);
      Assert.Equal(await SHA256.HashDataAsync(canonical), await SHA256.HashDataAsync(installed));
    }
  }

  [Fact]
  public async Task CatalogPreservesMetadataHashesSupportAndStableOrderingWithoutExecutingTasks()
  {
    using var project = CatalogProject();
    var source = """
      // dotask: 1
      // description: "Café & tools with XML."
      // requires:
      //   - {"kind": "task", "value": "a/help"}
      //   - {"kind": "file", "value": "z/_support/helper.cs"}
      // end-dotask
      public static class Target { public static void Main() { throw new Exception(); } }
      """.ReplaceLineEndings("\r\n");
    project.Write("shared/z/run.cs", source);
    project.Write("shared/a/help.cs", "// no metadata\n");
    project.Write("shared/z/_ignored.cs", "not a task");
    project.Write("shared/z/_support/helper.cs", "support");
    var bytes = await GenerateCatalogAsync(project);
    Assert.Equal(bytes, await GenerateCatalogAsync(project));
    Assert.DoesNotContain((byte)'\r', bytes);
    Assert.Equal((byte)'\n', bytes[^1]);
    using var json = JsonDocument.Parse(bytes);
    var tasks = json.RootElement.GetProperty("tasks");
    Assert.Equal(2, tasks.GetArrayLength());
    Assert.Equal("a/help", tasks[0].GetProperty("id").GetString());
    Assert.Equal("(no description)", tasks[0].GetProperty("description").GetString());
    var task = tasks[1];
    Assert.Equal("Café & tools with XML.", task.GetProperty("description").GetString());
    Assert.Equal("a/help", task.GetProperty("requires")[0].GetString());
    Assert.Equal(2, task.GetProperty("files").GetArrayLength());
    Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(source))),
      task.GetProperty("files")[1].GetProperty("sha256").GetString());
  }

  [Theory]
  [InlineData("../outside.cs")]
  [InlineData("/outside.cs")]
  [InlineData("group/../../outside.cs")]
  [InlineData("group\\outside.cs")]
  [InlineData("C:/outside.cs")]
  public async Task CatalogRejectsNonportableOrEscapingSupportPaths( string path )
  {
    using var project = CatalogProject();
    project.Write("shared/group/run.cs", $$"""
      // dotask: 1
      // requires:
      //   - {"kind": "file", "value": '{{path}}'}
      // end-dotask
      public static class Target { public static void Main() { } }
      """);
    var result = await RustArtifacts.Run(project.Root, ["catalog", "--root", "shared"]);
    Assert.Equal(1, result.ExitCode);
    Assert.Contains("portable relative path", result.StandardError);
    Assert.False(File.Exists(Path.Combine(project.Root, "shared/catalog.json")));
  }

  [Theory]
  [InlineData("requires: [{kind: unknown, value: x}]", "Metadata error")]
  [InlineData("requires: [{kind: file, value: ''}]", "Metadata error")]
  [InlineData("requires: [{kind: file, value: group/a.txt, extra: x}]", "Metadata error")]
  [InlineData("requires: [{kind: task, value: group/missing}]", "requires missing task:")]
  [InlineData("requires: [", "Metadata error")]
  public async Task CatalogRejectsInvalidMetadataAndMissingDependencies( string metadata, string error )
  {
    using var project = CatalogProject();
    project.Write("shared/group/run.cs", $"// dotask: 1\n// {metadata}\n// end-dotask\npublic static class Target {{ public static void Main() {{ }} }}");
    var result = await RustArtifacts.Run(project.Root, ["catalog", "--root", "shared"]);
    Assert.Equal(1, result.ExitCode);
    Assert.Contains(error, result.StandardError);
    Assert.False(File.Exists(Path.Combine(project.Root, "shared/catalog.json")));
  }

  [Fact]
  public async Task CatalogRejectsLegacySidecarsWithMigrationInstructions()
  {
    using var project = CatalogProject();
    project.Write("shared/group/run.cs", "// task");
    var manifest = project.Write("shared/group/run.task.json", "{\"requires\":[\"group/check\"]}");
    var result = await RustArtifacts.Run(project.Root, ["catalog", "--root", "shared"]);
    Assert.Equal(1, result.ExitCode);
    Assert.Contains("task/file requirements in the YAML header", result.StandardError);
    Assert.Contains(manifest, result.StandardError);
    Assert.True(File.Exists(manifest));
  }

  [Fact]
  public async Task CatalogUsesFileHeaderInsteadOfUnrelatedCodeDocumentation()
  {
    using var project = CatalogProject();
    project.Write("shared/group/run.cs", """
      // dotask: 1
      // description: "Selected file header"
      // requires:
      //   - {"kind": "task", "value": "group/check"}
      // end-dotask
      public class Helper { }
      public static class Target
      {
        /**
         * <summary>Selected entry point</summary>
         * <requires task="group/check" />
         */
        public static void Main() { InvalidCSharp(); }
      }
      """);
    project.Write("shared/group/check.cs", "// task");
    using var json = JsonDocument.Parse(await GenerateCatalogAsync(project));
    var task = json.RootElement.GetProperty("tasks")[1];
    Assert.Equal("Selected file header", task.GetProperty("description").GetString());
    Assert.Equal("group/check", task.GetProperty("requires")[0].GetString());
  }

  [Fact]
  public async Task CatalogIncludesGoVariantsAndTheirDeclaredSupportWithoutCompilingThem()
  {
    using var project = CatalogProject();
    project.Write("shared/tools/check.go", "// dotask: 1\n// description: Go variant.\n// requires: [{kind: file, value: tools/_support/check.go}]\n// end-dotask\ninvalid Go body\n");
    project.Write("shared/tools/_support/check.go", "package helper\n");
    project.Write("shared/tools/check.rs", "// Rust variant\n");
    using var json = JsonDocument.Parse(await GenerateCatalogAsync(project));
    var task = json.RootElement.GetProperty("tasks").EnumerateArray().Single(t => t.GetProperty("runtime").GetString() == "go");
    Assert.Equal("tools/check.go", task.GetProperty("id").GetString());
    Assert.Equal("tools/check.go", task.GetProperty("entryPoint").GetString());
    Assert.Equal(2, task.GetProperty("files").GetArrayLength());
  }
  [Fact]
  public async Task CatalogVerifyDetectsDriftWithoutOverwritingIt()
  {
    using var project = CatalogProject();
    project.Write("shared-tasks/group/run.cs", "// dotask: 1\n// description: \"Original\"\n// end-dotask\npublic static class Target { public static void Main() { } }");
    var generated = await RustArtifacts.Run(project.Root, ["catalog"]);
    Assert.True(generated.ExitCode == 0, generated.StandardError);
    var destination = Path.Combine(project.Root, "shared-tasks/catalog.json");
    var baseline = File.ReadAllBytes(destination);
    Assert.Equal(0, (await RustArtifacts.Run(project.Root, ["catalog", "--verify"])).ExitCode);
    project.Write("shared-tasks/group/run.cs", "// dotask: 1\n// description: \"Changed\"\n// end-dotask\npublic static class Target { public static void Main() { } }");
    var stale = await RustArtifacts.Run(project.Root, ["catalog", "--verify"]);
    Assert.Equal(1, stale.ExitCode);
    Assert.Contains("catalog.json is stale", stale.StandardError);
    Assert.Equal(baseline, File.ReadAllBytes(destination));
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public async Task FastTestSelectsOnlyCoreAndSmokePreservesFailuresAndLeavesReleaseUntouched( bool failCore )
  {
    using var project = new TestProject();
    Copy(project, "test.rs");
    project.Write(".tasks/verify-docs.task", "steps: []");
    project.Write(".tasks/catalog.task", "options: [{name: verify, type: bool}]\nsteps: []");
    project.Write("Cargo.toml", """
      [workspace]
      members = ["cli", "sdk"]
      resolver = "3"
      [profile.bootstrap]
      inherits = "dev"
      debug = 0
      """);
    // Real Cargo selection catches accidental execution of the slow integration
    // targets, rather than merely comparing a hard-coded command string.
    var output = Path.Combine(Path.GetTempPath(), "dotask-rust", "dotask-fast-tests", Guid.NewGuid().ToString("N"));
    project.Write(".cargo/config.toml", "[build]\ntarget-dir = " + JsonSerializer.Serialize(output.Replace('\\', '/')));
    Directory.CreateDirectory(Path.Combine(output, "release"));
    var release = Path.Combine(output, "release", "inspected-marker");
    File.WriteAllText(release, "previous inspected release");
    project.Write("cli/Cargo.toml", "[package]\nname = \"dotask-cli\"\nversion = \"0.0.0\"\nedition = \"2024\"\n[[bin]]\nname = \"dotask\"\npath = \"src/main.rs\"\n");
    project.Write("cli/src/main.rs", $$"""
      fn main() {}
      #[cfg(test)] mod core {
        #[test] fn fast() {
          std::fs::write("core-ran", "yes").unwrap();
          assert!({{(!failCore).ToString().ToLowerInvariant()}}, "intentional core failure");
        }
      }
      #[cfg(test)] mod integration_tests {
        #[test] fn compiler_probe() { panic!("slow compiler integration must not run"); }
      }
      """);
    project.Write("cli/tests/cli.rs", "#[test] fn smoke() { std::fs::write(\"smoke-ran\", \"yes\").unwrap(); }");
    project.Write("cli/tests/slow.rs", "#[test] fn slow() { panic!(\"unselected integration must not run\"); }");
    project.Write("sdk/Cargo.toml", "[package]\nname = \"dotask-sdk\"\nversion = \"0.0.0\"\nedition = \"2024\"\n");
    project.Write("sdk/src/lib.rs", "#[cfg(test)] mod tests { #[test] fn sdk() { std::fs::write(\"sdk-ran\", \"yes\").unwrap(); } }");
    await project.Context().RunAsync(new ProcessDefinition {
      Executable = "cargo", Arguments = ["generate-lockfile", "--offline"],
      WorkingDirectory = project.Root, CaptureOutput = true
    });
    var result = await RustArtifacts.Run(project.Root, ["test"]);
    Assert.True(result.ExitCode == (failCore ? 101 : 0), result.StandardOutput + result.StandardError);
    Assert.True(File.Exists(Path.Combine(project.Root, "cli/core-ran")));
    Assert.Equal(!failCore, File.Exists(Path.Combine(project.Root, "cli/smoke-ran")));
    Assert.Equal(!failCore, File.Exists(Path.Combine(project.Root, "sdk/sdk-ran")));
    Assert.Equal("previous inspected release", File.ReadAllText(release));
    Assert.DoesNotContain("Complete verification:", result.StandardOutput);
    if (!failCore) Assert.Contains("Fast checks passed", result.StandardOutput);
  }

  [Fact]
  public async Task CompleteTestRequiresExtraVerificationForwardsOptionsAndStopsOnFailure()
  {
    using var project = new TestProject();
    Copy(project, "verify.rs");
    Copy(project, "DoinstallTools.rs", ".tasks/_support/DoinstallTools.rs");
    Copy(project, "test-all.task");
    foreach (var directory in new[] { "tools with spaces", "tools" })
      foreach (var tool in new[] { "doinstall", "doinstall-builder", "doinstall-launcher" })
        project.Write($"{directory}/{tool}{(OperatingSystem.IsWindows() ? ".exe" : "")}", "fixture");
    void Stub( string name, string expression, string options = "[]" ) => project.Target(name,
      "File.AppendAllText(\"order\", " + expression + " + \";\");",
      "// dotask: 1\n// options: " + options + "\n// end-dotask\n");
    const string configOptions = "[{name: configuration, choices: [Debug, Release]}, {name: profile, choices: [release]}]";
    Stub("_/rust/test", "\"native:\" + BuildContext.Current.Parameters.Get<string>(\"package\") + \":\" + BuildContext.Current.Parameters.Get<bool>(\"verify\")",
      "[{name: package}, {name: profile, choices: [release]}, {name: verify, type: bool}]");
    Stub("check", "\"check\"");
    Stub("stage-build", "\"stage:\" + BuildContext.Current.Parameters.Get<string>(\"configuration\")", configOptions);
    project.Write(".tasks/_/rust/cargo.rs", """
      // dotask: 1
      // options: [{name: operation}, {name: profile, choices: [release]}, {name: package}]
      // end-dotask
      use std::io::Write;
      fn main() { dotask_sdk::run(|p| {
        let mut file = std::fs::OpenOptions::new().create(true).append(true).open(p.path("order"))?;
        write!(file, "{}:{};", p.string("operation")?, p.string("package")?)?;
        Ok(())
      }); }
      """);
    Stub("_/rust/clippy", "\"lint:\" + BuildContext.Current.Parameters.Get<string>(\"package\")", "[{name: package}]");
    Stub("test-go", "\"go\"", "[{name: doinstall-tools}]");
    Stub("test-sdks", "BuildContext.Current.Parameters.Get<string>(\"configuration\") + \":\" + Path.GetFileName(BuildContext.Current.Parameters.Get<string>(\"doinstall-tools\"))",
      "[{name: configuration, choices: [Debug, Release]}, {name: doinstall-tools}]");
    Stub("format-tasks", "\"format:\" + BuildContext.Current.Parameters.Get<bool>(\"check\")", "[{name: check, type: bool}]");
    Stub("verify-docs", "\"docs\"");
    Stub("catalog", "\"catalog:\" + BuildContext.Current.Parameters.Get<bool>(\"verify\")", "[{name: verify, type: bool}]");
    // Verification must not rebuild or recurse. Local suffixes must not intercept
    // the official source-qualified Rust helpers either.
    project.Target("build", "Environment.Exit(91);");
    project.Target("rust/cargo", "Environment.Exit(92);");
    project.Target("rust/clippy", "Environment.Exit(93);");
    var result = await RustArtifacts.Run(project.Root, ["test-all", "-c", "Debug", "--doinstall-tools", "tools with spaces"]);
    Assert.True(result.ExitCode == 0, result.StandardError);
    var order = Path.Combine(project.Root, "order");
    Assert.Equal("native:dotask-cli:False;check;stage:Debug;test:dotask-sdk;lint:dotask-sdk;test:dotask-release;lint:dotask-release;go;Debug:tools with spaces;format:True;docs;catalog:True;", File.ReadAllText(order));
    File.Delete(order);
    File.Delete(Path.Combine(project.Tasks, "verify-docs.cs"));
    result = await RustArtifacts.Run(project.Root, ["test-all", "--doinstall-tools", "tools"]);
    Assert.Equal(1, result.ExitCode);
    Assert.Equal("native:dotask-cli:False;check;stage:Release;test:dotask-sdk;lint:dotask-sdk;test:dotask-release;lint:dotask-release;go;Release:tools;format:True;", File.ReadAllText(order));
    File.Delete(order);
    project.Target("stage-build", "Environment.Exit(23);", "// dotask: 1\n// options: " + configOptions + "\n// end-dotask\n");
    Assert.Equal(23, (await RustArtifacts.Run(project.Root, ["test-all"])).ExitCode);
    Assert.Equal("native:dotask-cli:False;check;", File.ReadAllText(order));
    File.Delete(order);
    File.Delete(Path.Combine(project.Tasks, "stage-build.cs"));
    Assert.Equal(1, (await RustArtifacts.Run(project.Root, ["test-all"])).ExitCode);
    Assert.Equal("native:dotask-cli:False;check;", File.ReadAllText(order));
    File.Delete(order);
    File.Delete(Path.Combine(project.Tasks, "verify.rs"));
    Assert.Equal(1, (await RustArtifacts.Run(project.Root, ["test-all"])).ExitCode);
    Assert.Equal("native:dotask-cli:False;", File.ReadAllText(order));
  }

  [Fact]
  public async Task DocumentationCheckFailsForMissingRequiredFile()
  {
    using var project = new TestProject();
    Copy(project, "verify-docs.rs");
    var result = await RustArtifacts.Run(project.Root, ["verify-docs"]);
    Assert.Equal(1, result.ExitCode);
    Assert.Contains("Required document is missing: README.md", result.StandardError);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(29)]
  public async Task DocumentationCheckDelegatesGitWhitespaceAndPreservesFailures( int exitCode )
  {
    using var project = DocumentationProject();
    project.Target("_/git/check", $$"""
      var project = BuildContext.Current;
      project.Files.WriteText("git-check-called", project.Parameters.Get<bool>("whitespace").ToString());
      Environment.Exit({{exitCode}});
      """, "// dotask: 1\n// options:\n//   - {\"name\": \"whitespace\", \"type\": \"bool\", \"default\": \"false\"}\n// end-dotask\n");
    var metadata = await RustArtifacts.Run(project.Root, ["help", "verify-docs"]);
    project.Target("git/check", "Environment.Exit(93);");
    Assert.Contains("task: git/check", metadata.StandardOutput);
    var result = await RustArtifacts.Run(project.Root, ["verify-docs"]);
    Assert.Equal(exitCode, result.ExitCode);
    Assert.Equal("True", File.ReadAllText(Path.Combine(project.Root, "git-check-called")));
    Assert.Equal(exitCode == 0, result.StandardOutput.Contains("Required documentation exists", StringComparison.Ordinal));
  }

  [Fact]
  public async Task DocumentationCheckFailsWhenGitTaskIsMissing()
  {
    using var project = DocumentationProject();
    var result = await RustArtifacts.Run(project.Root, ["verify-docs"]);
    Assert.Equal(1, result.ExitCode);
    Assert.Contains("Unknown target '_/git/check'", result.StandardError);
    Assert.DoesNotContain("Required documentation exists", result.StandardOutput);
  }

  [Fact]
  public async Task GitCheckOptionChecksBothDiffsWithoutChangingFilesAndDefaultWorksOutsideRepository()
  {
    using var project = new TestProject();
    using (var stream = typeof(RepositoryTaskTests).Assembly.GetManifestResourceStream("Shared/git/check.task")!)
    using (var reader = new StreamReader(stream)) {
      project.Write(".tasks/git/check.task", reader.ReadToEnd());
    }
    var version = await RustArtifacts.Run(project.Root, ["git/check"]);
    Assert.True(version.ExitCode == 0, version.StandardError);
    Assert.Contains("git version", version.StandardOutput);
    Assert.NotEqual(0, (await RustArtifacts.Run(project.Root, ["git/check", "--whitespace"])).ExitCode);
    await GitAsync("init");
    await GitAsync("config", "core.autocrlf", "false");
    await GitAsync("config", "core.whitespace", "blank-at-eol");
    var file = project.Write("tracked.txt", "clean\n");
    await GitAsync("add", "tracked.txt");
    Assert.Equal(0, (await RustArtifacts.Run(project.Root, ["git/check", "--whitespace"])).ExitCode);

    File.WriteAllText(file, "unstaged error \n");
    var unstaged = await RustArtifacts.Run(project.Root, ["git/check", "--whitespace"]);
    Assert.NotEqual(0, unstaged.ExitCode);
    Assert.Contains("trailing whitespace", unstaged.StandardOutput + unstaged.StandardError);
    Assert.Equal("unstaged error \n", File.ReadAllText(file));
    // The default remains a tool check even with a dirty working tree.
    Assert.Equal(0, (await RustArtifacts.Run(project.Root, ["git/check"])).ExitCode);

    await GitAsync("add", "tracked.txt");
    File.WriteAllText(file, "working tree fixed\n");
    var staged = await RustArtifacts.Run(project.Root, ["git/check", "--whitespace"]);
    Assert.NotEqual(0, staged.ExitCode);
    Assert.Contains("trailing whitespace", staged.StandardOutput + staged.StandardError);
    Assert.Equal("working tree fixed\n", File.ReadAllText(file));
    var index = await GitAsync("show", ":tracked.txt");
    Assert.Equal("unstaged error \n", index.StandardOutput);

    async Task<ProcessResult> GitAsync( params string[] arguments ) => await ProcessRunner.RunAsync(new ProcessDefinition {
      Executable = "git",
      Arguments = arguments,
      WorkingDirectory = project.Root,
      CaptureOutput = true,
      Environment = new Dictionary<string, string?> { ["GIT_CONFIG_GLOBAL"] = Path.Combine(project.Root, "no-global-gitconfig"), ["GIT_CONFIG_NOSYSTEM"] = "1" }
    }, CancellationToken.None);
  }

  private static TestProject CatalogProject()
  {
    var project = new TestProject();
    Copy(project, "catalog.rs");
    return project;
  }

  private static async Task<byte[]> GenerateCatalogAsync( TestProject project )
  {
    var result = await RustArtifacts.Run(project.Root, ["catalog", "--root", "shared"]);
    Assert.True(result.ExitCode == 0, result.StandardOutput + result.StandardError);
    return File.ReadAllBytes(Path.Combine(project.Root, "shared/catalog.json"));
  }

  private static TestProject DocumentationProject()
  {
    var project = new TestProject();
    Copy(project, "verify-docs.rs");
    foreach (var path in new[] {
      "README.md", "LICENSE.md", "AGENTS.md", "docs/README.md", "docs/USAGE.md",
      "docs/SHARED-TASKS.md", "docs/INSTALLATION.md", "docs/RELEASING.md", "docs/TARGETS.md", "docs/AI-ASSISTANTS.md",
      "docs/DESIGN.md", "docs/VERIFICATION.md", "docs/CHANGELOG.md", "examples/basic/README.md"
    }) {
      project.Write(path, "fixture documentation\n");
    }
    return project;
  }

  private static void Copy( TestProject project, string resource, string? destination = null )
  {
    using var stream = typeof(RepositoryTaskTests).Assembly.GetManifestResourceStream("RepositoryTasks/" + resource)!;
    using var reader = new StreamReader(stream);
    project.Write(destination ?? (".tasks/" + resource), reader.ReadToEnd());
  }
}
