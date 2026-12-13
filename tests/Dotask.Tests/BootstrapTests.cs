using System.Text.Json;

namespace DoTask.Tests;

public sealed class BootstrapTests
{
  [Fact]
  public async Task LauncherStagesRunnerForwardsArgumentsAndCleansUpOnSuccessAndTaskFailure()
  {
    using var fixture = new Fixture();
    foreach (var args in new[] { Array.Empty<string>(), new[] { "inspect", "-c", "Debug", "value with spaces", "literal! value" }, new[] { "", "inspect" }, new[] { "rebuild" }, new[] { "exit", "23" } }) {
      var result = await fixture.Run(args);
      var expected = args.FirstOrDefault() == "exit" ? 23 : 0;
      Assert.True(result.ExitCode == expected, result.StandardOutput + result.StandardError);
      var report = result.StandardOutput.Split('\n').Single(line => line.StartsWith("REPORT:", StringComparison.Ordinal))[7..];
      using var json = JsonDocument.Parse(report);
      Assert.Equal(args,
        json.RootElement.GetProperty("args").EnumerateArray().Select(item => item.GetString()!).ToArray());
      // macOS can canonicalize /var to /private/var; compare directory identity
      // through a unique marker instead of comparing path spellings.
      Assert.Equal(fixture.Identity, File.ReadAllText(Path.Combine(json.RootElement.GetProperty("cwd").GetString()!, "bootstrap-owner")));
      var assembly = json.RootElement.GetProperty("assembly").GetString()!;
      var stagedDirectory = Path.GetDirectoryName(assembly)!;
      Assert.StartsWith("dotask-bootstrap", Path.GetFileName(stagedDirectory));
      Assert.Equal(fixture.Identity, File.ReadAllText(Path.Combine(Path.GetDirectoryName(stagedDirectory)!, "bootstrap-owner")));
      Assert.False(File.Exists(assembly));
      Assert.DoesNotContain("stale-publish-file.txt", json.RootElement.GetProperty("supportFiles").EnumerateArray().Select(item => item.GetString()));
      Assert.False(json.RootElement.GetProperty("dotnetSdk").GetBoolean());
      Assert.False(json.RootElement.GetProperty("rustSdk").GetBoolean());
      Assert.True(json.RootElement.GetProperty("sourceRustSdk").GetBoolean());
      Assert.Equal(fixture.Identity, File.ReadAllText(Path.Combine(json.RootElement.GetProperty("temp").GetString()!, "bootstrap-owner")));
      Assert.DoesNotContain("Dotask.dotnet.dll", json.RootElement.GetProperty("supportFiles").EnumerateArray().Select(item => item.GetString()));
      Assert.Empty(Directory.EnumerateDirectories(fixture.Temporary, "dotask-bootstrap*"));
    }
  }

  [Fact]
  public async Task LauncherDefaultsToShortExcludedTempRoot()
  {
    using var fixture = new Fixture();
    var result = await fixture.RunWithDefaultTemp("inspect");
    Assert.True(result.ExitCode == 0, result.StandardOutput + result.StandardError);
    var report = result.StandardOutput.Split('\n').Single(line => line.StartsWith("REPORT:", StringComparison.Ordinal))[7..];
    using var json = JsonDocument.Parse(report);
    var temporary = json.RootElement.GetProperty("temp").GetString()!.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    Assert.Equal(Path.GetFullPath("/tmp/_code"), Path.GetFullPath(temporary));
    var stagedDirectory = Path.GetDirectoryName(json.RootElement.GetProperty("assembly").GetString()!)!;
    Assert.False(Directory.Exists(stagedDirectory));
  }

  [Fact]
  public async Task LauncherDoesNotRunStaleOutputsAfterCompilationFails()
  {
    using var fixture = new Fixture();
    // Bootstrap must leave a previously inspected release artifact untouched,
    // including when compilation fails before a runner can be staged.
    var release = Path.Combine(Path.GetTempPath(), "dotask-rust", "dotask-bootstrap-tests", fixture.Identity,
      "release", OperatingSystem.IsWindows() ? "dotask.exe" : "dotask");
    Directory.CreateDirectory(Path.GetDirectoryName(release)!);
    File.WriteAllText(release, "previous inspected distribution");
    Assert.Equal(0, (await fixture.Run("inspect")).ExitCode);
    Assert.Equal("previous inspected distribution", File.ReadAllText(release));
    fixture.Project.Write("src/main.rs", "this is not valid Rust;");
    var failed = await fixture.Run("inspect");
    Assert.NotEqual(0, failed.ExitCode);
    Assert.DoesNotContain("REPORT:", failed.StandardOutput);
    Assert.Empty(Directory.EnumerateDirectories(fixture.Temporary, "dotask-bootstrap*"));
    Assert.Equal("previous inspected distribution", File.ReadAllText(release));
  }

  private sealed class Fixture : IDisposable
  {
    public TestProject Project { get; } = new();
    public string Temporary => Path.Combine(Project.Root, "temporary output with spaces");
    public string Identity { get; } = Guid.NewGuid().ToString("N");

    public Fixture()
    {
      foreach (var file in new[] { "build.sh", "build.cmd", "prepare-bootstrap.ps1" }) {
        using var stream = typeof(BootstrapTests).Assembly.GetManifestResourceStream("Bootstrap/" + file)!;
        using var reader = new StreamReader(stream);
        Project.Write(file == "prepare-bootstrap.ps1" ? ".tasks/misc/" + file : file, reader.ReadToEnd());
      }
      // Preserve the user output policy while exercising a custom publish path.
      Project.WriteBuildProperties();
      Project.Write("src/Dotask/Dotask.csproj", """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <OutputType>Library</OutputType>
            <AssemblyName>Dotask.dotnet</AssemblyName>
            <ImplicitUsings>enable</ImplicitUsings>
            <PublishDir>$(FixtureOutputRoot)/custom publish output/</PublishDir>
          </PropertyGroup>
        </Project>
        """);
      Project.Write("src/Dotask/Helpers.cs", "public static class Helpers { }");
      Project.Write("Cargo.toml", """
        [package]
        name = "dotask-cli"
        version = "0.0.0"
        edition = "2024"
        [workspace]
        [profile.bootstrap]
        inherits = "release"
        [[bin]]
        name = "dotask-doinstall-create-installer"
        path = "src/helper.rs"
        [dependencies]
        serde_json = "=1.0.157"
        [[bin]]
        name = "dotask"
        path = "src/main.rs"
        """);
      var cargoOutput = Path.Combine(Path.GetTempPath(), "dotask-rust", "dotask-bootstrap-tests", Identity).Replace('\\', '/');
      Project.Write(".cargo/config.toml", "[build]\ntarget-dir = \"" + cargoOutput + "\"\n");
      Project.Write("src/helper.rs", "fn main() { }");
      Project.Write("src/main.rs", """
        fn main() {
          let args: Vec<_> = std::env::args().skip(1).collect();
          if args.first().is_some_and(|arg| arg == "__stage-runner") {
            let destination = std::path::Path::new(&args[1]).join(if cfg!(windows) { "dotask.exe" } else { "dotask" });
            let exe = std::env::current_exe().unwrap();
            let helper = format!("dotask-doinstall-create-installer{}", std::env::consts::EXE_SUFFIX);
            std::fs::copy(exe.parent().unwrap().join(&helper), std::path::Path::new(&args[1]).join(helper)).unwrap();
            std::fs::copy(exe, destination).unwrap();
            return;
          }
          println!("REPORT:{}", serde_json::json!({
            "args":args, "cwd":std::env::current_dir().unwrap(), "assembly":std::env::current_exe().unwrap(),
            "temp":std::env::temp_dir(),
            "dotnetSdk":std::env::current_exe().unwrap().parent().unwrap().join("sdk/dotnet/Dotask.dotnet.dll").is_file(),
            "rustSdk":std::env::current_exe().unwrap().parent().unwrap().join("sdk/rust/Cargo.toml").is_file(),
            "sourceRustSdk":std::path::Path::new(&std::env::var("DOTASK_SOURCE_RUST_SDK").unwrap()).join("Cargo.toml").is_file(),
            "supportFiles":std::fs::read_dir(std::env::current_exe().unwrap().parent().unwrap()).unwrap()
              .map(|e| e.unwrap().file_name().to_string_lossy().into_owned()).collect::<Vec<_>>()
          }));
          if args.first().is_some_and(|s| s == "rebuild") {
            // The live runner must be a physical copy so Cargo can overwrite its
            // normal output on Windows while this process remains alive.
            let code = std::process::Command::new("cargo").args(["build", "--release", "--locked"]).status().unwrap();
            if !code.success() { std::process::exit(code.code().unwrap_or(1)); }
          }
          if args.len() == 2 && args[0] == "exit" { std::process::exit(args[1].parse().unwrap()); }
        }
        """);
      Project.Write("src/dotask-sdk/Cargo.toml", "[package]\nname = \"dotask-sdk\"\nversion = \"0.0.0\"\n");
      Project.Write("src/dotask-sdk/src/lib.rs", "// bootstrap fixture SDK\n");
      Directory.CreateDirectory(Temporary);
      File.WriteAllText(Path.Combine(Temporary, "bootstrap-owner"), Identity);
      Project.Write("bootstrap-owner", Identity);
      Directory.CreateDirectory(Path.Combine(Project.Root, "called from here"));
    }

    public Task<ProcessResult> Run( params string[] arguments ) => RunCore(false, arguments);
    public Task<ProcessResult> RunWithDefaultTemp( params string[] arguments ) => RunCore(true, arguments);

    private async Task<ProcessResult> RunCore( bool useDefaultTemp, string[] arguments )
    {
      using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
      if (!File.Exists(Path.Combine(Project.Root, "Cargo.lock"))) {
        var lockfile = await ProcessRunner.RunAsync(new ProcessDefinition {
          Executable = "cargo",
          Arguments = ["generate-lockfile", "--offline"],
          WorkingDirectory = Project.Root,
          CaptureOutput = true,
          ThrowOnError = false
        }, timeout.Token);
        Assert.True(lockfile.ExitCode == 0, lockfile.StandardOutput + lockfile.StandardError);
        var properties = await ProcessRunner.RunAsync(new ProcessDefinition {
          Executable = "dotnet",
          Arguments = ["msbuild", "src/Dotask/Dotask.csproj", "-p:Configuration=Release", "-getProperty:PublishDir"],
          WorkingDirectory = Project.Root,
          CaptureOutput = true
        }, timeout.Token);
        var publish = Path.GetFullPath(properties.StandardOutput.Trim(), Path.Combine(Project.Root, "src/Dotask"));
        Directory.CreateDirectory(publish);
        File.WriteAllText(Path.Combine(publish, "stale-publish-file.txt"), "Must not enter the runner or a payload.");
      }
      // CALL is deliberately avoided so CMD does not expand arguments twice.
      var command = OperatingSystem.IsWindows()
        ? new[] { "/d", "/c", "..\\build.cmd" }.Concat(arguments).ToArray()
        : new[] { Path.Combine(Project.Root, "build.sh") }.Concat(arguments).ToArray();
      return await ProcessRunner.RunAsync(new ProcessDefinition {
        Executable = OperatingSystem.IsWindows() ? Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe" : "/bin/bash",
        Arguments = command,
        WorkingDirectory = Path.Combine(Project.Root, "called from here"),
        Environment = new Dictionary<string, string?> {
          ["TMPDIR"] = Temporary, ["TEMP"] = Temporary, ["TMP"] = Temporary,
          ["DOTASK_DEV_TEMP_ROOT"] = useDefaultTemp ? null : Temporary,
          // The fixture uses the same package and binary names as real dotask.
          // Never let an inherited checkout override overwrite the live outputs.
          ["CARGO_TARGET_DIR"] = Path.Combine(Path.GetTempPath(), "dotask-rust", "dotask-bootstrap-tests", Identity)
        },
        CaptureOutput = true,
        ThrowOnError = false
      }, timeout.Token);
    }

    public void Dispose() => Project.Dispose();
  }
}
