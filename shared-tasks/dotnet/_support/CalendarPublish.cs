using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DoTask.Shared.DotNet;

/// <summary>One publish instant shared by MSBuild and the installer creator.</summary>
internal sealed record CalendarPublish( string Version, string Stamp )
{
  internal static CalendarPublish Resolve( string current, string? stamp )
  {
    var utc = DateTimeOffset.UtcNow;
    if (stamp is not null) {
      // The native installer stamp uses an ordinal day in UTC, even when the
      // application version uses a different day or year in Mountain time.
      if (!Regex.IsMatch(stamp, @"\A[0-9]{5}-[0-9]{4}\z"))
        throw new TaskException("Expected UTC build stamp YYDDD-HHMM.");
      int Field( int start, int length ) => int.Parse(stamp.AsSpan(start, length), CultureInfo.InvariantCulture);
      var year = 2000 + Field(0, 2);
      var day = Field(2, 3);
      var hour = Field(6, 2);
      var minute = Field(8, 2);
      if (day < 1 || day > (DateTime.IsLeapYear(year) ? 366 : 365) || hour > 23 || minute > 59)
        throw new TaskException("Invalid UTC build stamp.");
      utc = new DateTimeOffset(year, 1, 1, hour, minute, 0, TimeSpan.Zero).AddDays(day - 1);
    }
    return new(CalendarVersion.Prepare(current, false, false, false, utc),
      string.Create(CultureInfo.InvariantCulture, $"{utc:yy}{utc.DayOfYear:000}-{utc:HHmm}"));
  }

  // Use the creator's snapshot for every payload project. Never read the clock
  // or Git again while assembling an installer.
  internal static string[] InstallerProperties( string buildInfo )
  {
    using var document = JsonDocument.Parse(buildInfo);
    var info = document.RootElement;
    return Properties(info.GetProperty("version").GetString()!, info.GetProperty("commit").GetString(),
      info.GetProperty("dirty").GetBoolean(), info.GetProperty("git-hash").GetString()!,
      info.GetProperty("dirty-suffix").GetBoolean());
  }

  internal static async Task<string[]> PublishPropertiesAsync( BuildContext context, string configuration, string runtime )
  {
    var policy = context.Config.Get("app.versioning", "project");
    var stamp = context.Parameters.Contains("build-stamp") ? context.Parameters.Get<string>("build-stamp") : null;
    if (policy == "project" && stamp is null)
      return [];
    if (policy != "calendar")
      throw new TaskException("Set app.versioning to calendar for timestamped publishing, or project without --build-stamp.");

    var result = await context.RunAsync(new ProcessDefinition {
      Executable = "dotnet",
      Arguments = ["msbuild", context.Config.GetPath("project"), "-nologo", "-getProperty:Version",
        $"-p:Configuration={configuration}", $"-p:RuntimeIdentifier={runtime}"],
      CaptureOutput = true
    });
    var build = Resolve(result.StandardOutput.Trim(), stamp);
    var mode = context.Config.Get("app.git-hash", "short");
    var suffix = context.Config.Get("app.dirty-suffix", true);
    string? commit = null;
    var dirty = false;
    if (mode != "none" || suffix) {
      var head = await GitAsync("rev-parse", "HEAD");
      if (head.ExitCode == 0) {
        commit = head.StandardOutput.Trim();
        if (suffix) {
          var status = await GitAsync("status", "--porcelain", "--untracked-files=normal");
          dirty = status.ExitCode != 0 || status.StandardOutput.Length != 0;
        }
      }
    }
    return Properties(build.Version, commit, dirty, mode, suffix);

    Task<ProcessResult> GitAsync( params string[] args ) => context.RunAsync(new ProcessDefinition {
      Executable = "git",
      Arguments = args,
      CaptureOutput = true,
      ThrowOnError = false
    });
  }

  private static string[] Properties( string version, string? commit, bool dirty, string mode, bool suffix )
  {
    // Staging can also be invoked directly. Reject MSBuild property separators
    // and arbitrary text in externally supplied build metadata.
    if (!Regex.IsMatch(version, @"\A[0-9]+\.[0-9]+\.[0-9]{4}\.[0-9]{4}(-preview\.[0-9]+)?\z")
      || (commit is not null && !Regex.IsMatch(commit, @"\A[0-9a-f]{7,64}\z")))
      throw new TaskException("Invalid calendar version or Git revision.");
    var revision = mode switch {
      "none" => null,
      "short" => commit?[..7],
      "full" => commit,
      _ => throw new TaskException("app.git-hash must be none, short or full.")
    };
    var display = version + (revision is null ? "" : "-" + revision) + (dirty && suffix ? "-dirty" : "");
    Console.WriteLine($"Publish version: {display}");
    return [$"-p:Version={version}", $"-p:FileVersion={version.Split('-')[0]}",
      $"-p:InformationalVersion={display}", "-p:IncludeSourceRevisionInInformationalVersion=false"];
  }
}
