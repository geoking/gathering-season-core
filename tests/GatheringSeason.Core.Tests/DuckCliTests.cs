using System.Diagnostics;
using Xunit;

namespace GatheringSeason.Core.Tests;

public sealed partial class DuckCliTests
{
    [Fact]
    public void Default_route_and_ducks_alias_open_Gathering_Season_while_classic_is_unsupported()
    {
        var ducks = Run("", "--seed", "42", "--inspect");
        Assert.Equal(0, ducks.ExitCode);
        Assert.Contains("Gathering Season · 10 Days · seed 42", ducks.Output);
        Assert.Contains("The rules", ducks.Output);
        Assert.Contains("43 rewards · 8 shelters · 16 encounter variants · 11 shop offers · 15 weather reports", ducks.Output);
        Assert.Contains("Opening recipe (13 chips)", ducks.Output);
        Assert.Contains("reeds_3: 4 Stars · movement 1 · Twig yield 3 Twigs", ducks.Output);
        Assert.DoesNotContain("rubies", ducks.Output);
        Assert.DoesNotContain("coins", ducks.Output);
        Assert.DoesNotContain("Private preview", ducks.Output);

        var alias = Run("", "--profile=ducks", "--seed=42", "--inspect");
        Assert.Equal(ducks.Output, alias.Output);

        var classic = Run("", "--profile", "classic", "--seed", "42");
        Assert.Equal(2, classic.ExitCode);
        Assert.Contains("classic profile is no longer supported", classic.Error);
        Assert.DoesNotContain("nine-round", classic.Output);
    }

    [Fact]
    public void Launch_help_exits_without_creating_or_loading_a_save()
    {
        using var files = new SaveFiles();
        var result = Run("", "--save", files.Path, "--continue", "--help");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("ten-Day duck game is the default", result.Output);
        Assert.Contains("--profile ducks remains a compatibility alias", result.Output);
        Assert.DoesNotContain("Classic options", result.Output);
        Assert.False(File.Exists(files.Path));
        Assert.False(File.Exists(files.Path + ".bak"));
    }

    [Fact]
    public void Invalid_profile_fails_before_starting_a_game()
    {
        var result = Run("", "--profile", "unknown");
        Assert.Equal(2, result.ExitCode);
        Assert.Contains("--profile must be ducks", result.Error);
        Assert.DoesNotContain("Gathering Season", result.Output);
        Assert.DoesNotContain("classic reference", result.Output);
    }

    [Fact]
    public void Interactive_references_are_observation_driven_and_keep_the_AI_view_private()
    {
        var input = "status\nboard 4\nboard 16\nboard 17\nboard 21\npouch\nbag\nwishes\nshop\nevent\nnight\nhistory\nview:ai\nq\n";
        var result = Run(input, "--seed", "42", "--no-save");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Human versus Normal AI.", result.Output);
        Assert.Contains("AI: Explore", result.Output);
        Assert.DoesNotContain("Developer two-duck controls.", result.Output);
        Assert.Contains("4. Wetlands", result.Output);
        Assert.Contains("2 Stars · 1 Twig · 1 Trail Feather · SHELTER: Reed hammock", result.Output);
        Assert.Contains("16. Meadow", result.Output);
        Assert.Contains("2 Stars · 4 Twigs", result.Output);
        Assert.Contains("17. Meadow", result.Output);
        Assert.Contains("3 Stars · 4 Twigs · 1 Trail Feather · SHELTER: Clover hollow", result.Output);
        Assert.Contains("21. Meadow", result.Output);
        Assert.Contains("3 Stars · 5 Twigs · 1 Trail Feather · SHELTER: Orchard shelter", result.Output);
        Assert.Contains("One free Seed still uses one purchase slot", result.Output);
        Assert.Contains("extra Flowers do not stack", result.Output);
        Assert.Equal(2, Count(result.Output, "Opening recipe (13 chips)"));
        Assert.Contains("No Nest Twigs · space 0 · No Exhaustion", result.Output);
        Assert.Contains("No Trail Feathers", result.Output);
        Assert.Contains("No Companions", result.Output);
        Assert.Contains("seeds: Free", result.Output);
        Assert.Contains("All 16 encounter variants", result.Output);
        Assert.Contains("reeds_3: Nesting reeds 3", result.Output);
        Assert.Contains("Dream shop", result.Output);
        Assert.Contains("Weather report · Day 1: Thundery Skies", result.Output);
        Assert.Contains("No Night has resolved yet", result.Output);
        Assert.Contains("Public match history", result.Output);
        Assert.Contains("private view is unavailable", result.Output);
        Assert.DoesNotContain("Private Signpost preview for ai", result.Output);
    }

    [Fact]
    public void Human_and_Normal_make_visible_Glorious_Sunshine_choices_before_Adventure()
    {
        var result = Run("2\nq\n", "--seed", "17", "--no-save");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Weather report: Glorious Sunshine", result.Output);
        Assert.Contains("AI: Fresh Air (+2 safe Exhaustion today)", result.Output);
        Assert.Contains("1. Fresh Air (+2 safe Exhaustion today)", result.Output);
        Assert.Contains("2. Starry Night (+2 Stars tonight)", result.Output);
        Assert.Contains("Glorious Sunshine: Starry Night (+2 Stars tonight)", result.Output);
        Assert.Contains("Glorious Sunshine: Fresh Air (+2 safe Exhaustion today)", result.Output);
    }

    [Theory]
    [InlineData(2, 42)]
    [InlineData(4, 17)]
    public void Weather_command_describes_every_duck_and_keeps_the_event_command(int players, int seed)
    {
        var result = Run("event\nq\n", "--seed", seed.ToString(), "--players", players.ToString(), "--no-save");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Weather report · Day 1:", result.Output);
        Assert.Contains(seed == 17
            ? "Every duck publicly chooses one benefit before any Adventure begins"
            : "It applies to every duck for this Day; collective conditions resolve after all finish", result.Output);
        Assert.DoesNotContain("World Event", result.Output);
        Assert.DoesNotContain("Both ducks", result.Output);
        Assert.DoesNotContain("both ducks", result.Output);
    }

    [Fact]
    public void Daily_demo_runs_real_issued_actions_through_Night_purchases_and_next_Dawn()
    {
        var result = Run("", "--profile", "ducks", "--seed", "42", "--demo-day");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Day 1/10 · Adventure", result.Output);
        Assert.Contains("Day 1/10 · Night", result.Output);
        Assert.Contains("Night 1:", result.Output);
        Assert.Contains("Star frozen", result.Output);
        Assert.Contains("Wildflowers: No Stars", result.Output);
        Assert.Contains("Reeds: No Twigs", result.Output);
        Assert.DoesNotContain("Wildflowers: +0", result.Output);
        Assert.DoesNotContain("Reeds: +0", result.Output);
        Assert.Contains("Twigs: ", result.Output);
        Assert.Contains("human: Buy Wish Seeds for no Stars", result.Output);
        Assert.Contains("ai: Buy Wish Seeds for no Stars", result.Output);
        Assert.Contains("Day 2/10 · Adventure", result.Output);
        Assert.DoesNotContain("pouch 14 chips", result.Output);
        Assert.Contains("Dawn deficit", result.Output);
        Assert.Contains("Day 1 → Night 1 → Day 2", result.Output);
        Assert.DoesNotContain("Day 3/10", result.Output);
        Assert.DoesNotContain("Private preview for ai", result.Output);
    }

    [Theory]
    [InlineData("--starting-feathers", "4")]
    [InlineData("--seed", "not-an-integer")]
    [InlineData("--unexpected", "option")]
    public void Invalid_duck_options_fail_clearly(string option, string value)
    {
        var result = Run("", "--profile", "ducks", option, value);
        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Usage: GatheringSeason.Cli", result.Error);
        Assert.DoesNotContain("Gathering Season ·", result.Output);
    }

    // Keep testing the actual Release executable in a fresh process for each input.
    // Build once even if dotnet test was run only against the test project.
    private static readonly Lazy<string> CliAssembly = new(BuildCli);

    private static string BuildCli()
    {
        var project = Path.Combine(RepositoryRoot(), "src", "GatheringSeason.Cli");
        var output = Path.Combine(project, "bin", "integration-tests");
        var result = RunDotnet("", "CLI build", TimeSpan.FromMinutes(2),
            new[] { "build", Path.Combine(project, "GatheringSeason.Cli.csproj"), "--configuration", "Release",
                "--output", output, "--verbosity", "quiet" });
        var assembly = Path.Combine(output, "GatheringSeason.Cli.dll");
        if (result.ExitCode != 0 || !File.Exists(assembly))
            throw new InvalidOperationException($"Could not build Release CLI (exit {result.ExitCode}).\n{result.Output}\n{result.Error}");
        return assembly;
    }

    private static (int ExitCode, string Output, string Error) Run(string input, params string[] arguments) =>
        RunDotnet(input, "Duck CLI", TimeSpan.FromSeconds(30), new[] { CliAssembly.Value }.Concat(arguments));

    private static (int ExitCode, string Output, string Error) RunDotnet(
        string input, string operation, TimeSpan timeout, IEnumerable<string> arguments)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = RepositoryRoot(),
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        process.StandardInput.Write(input);
        process.StandardInput.Close();
        if (!process.WaitForExit((int)timeout.TotalMilliseconds))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException(operation + " did not exit.");
        }
        return (process.ExitCode, output.GetAwaiter().GetResult(), error.GetAwaiter().GetResult());
    }

    private static string RepositoryRoot()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "GatheringSeason.sln"))) root = root.Parent;
        Assert.NotNull(root);
        return root.FullName;
    }
}
