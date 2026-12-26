using System.IO.Pipes;
using SepaKit.Pain001;

namespace SepaKit.Cli.Tests;

public sealed class CommandLineTests : IDisposable
{
    private static readonly TimeProvider Clock = new FixedTimeProvider(new DateTimeOffset(2030, 1, 15, 12, 0, 0, TimeSpan.Zero));

    private readonly string _temporaryFile = Path.GetTempFileName();

    [Theory]
    [InlineData("pain.001/valid/pain.001.001.03.xml", "pain.001.001.03")]
    [InlineData("pain.001/valid/pain.001.001.09.xml", "pain.001.001.09")]
    [InlineData("camt.053/valid/camt.053.001.02.xml", "camt.053.001.02")]
    [InlineData("camt.053/valid/camt.053.001.08.xml", "camt.053.001.08")]
    public void Validate_ValidFile_Returns0(string fixture, string message)
    {
        var path = FixturePath(fixture);

        var (exitCode, output, error) = Run("validate", path);

        exitCode.ShouldBe(ExitCode.Valid);
        output.ShouldBe($"{path}: {message} is valid (errors: 0, warnings: 0){Environment.NewLine}");
        error.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("pain.001/invalid/wrong-content.xml", 4)]
    [InlineData("pain.001/invalid/schema-violation.xml", 2)]
    [InlineData("camt.053/invalid/schema-violation.xml", 1)]
    public void Validate_InvalidFile_Returns1AndPrintsIssues(string fixture, int errors)
    {
        var (exitCode, output, error) = Run("validate", FixturePath(fixture));

        exitCode.ShouldBe(ExitCode.Invalid);
        var lines = output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        lines.Length.ShouldBe(errors + 1);
        lines[..^1].ShouldAllBe(line => line.StartsWith("Error ") && line.Contains("(line "));
        lines[^1].ShouldEndWith($"is not valid (errors: {errors}, warnings: 0)");
        error.ShouldBeEmpty();
    }

    [Fact]
    public void Validate_OnlyWarnings_Returns0()
    {
        File.WriteAllText(
            _temporaryFile,
            File.ReadAllText(FixturePath("pain.001/valid/pain.001.001.03.xml")).Replace("<TwnNm>Amsterdam</TwnNm>", ""));

        var (exitCode, output, _) = Run("validate", _temporaryFile);

        exitCode.ShouldBe(ExitCode.Valid);
        output.ShouldStartWith("Warning " + Pain001RuleCodes.UnstructuredAddress);
        output.ShouldContain("is valid (errors: 0, warnings: 1)");
    }

    [Fact]
    public void Validate_DateInThePast_DependsOnTheClock()
    {
        var output = new StringWriter();
        var later = new FixedTimeProvider(new DateTimeOffset(2031, 1, 1, 0, 0, 0, TimeSpan.Zero));

        var exitCode = new CommandLine(output, TextWriter.Null, later)
            .Run(["validate", FixturePath("pain.001/valid/pain.001.001.03.xml")]);

        exitCode.ShouldBe(ExitCode.Invalid);
        output.ToString().ShouldContain(Pain001RuleCodes.ExecutionDate);
    }

    [Theory]
    [InlineData("", "This is not an ISO 20022 message.")]
    [InlineData("<order/>", "This is not an ISO 20022 message.")]
    [InlineData("<Document xmlns='urn:iso:std:iso:20022:tech:xsd:pain.008.001.02'/>", "The message pain.008.001.02 is not supported.")]
    public void Validate_OtherContent_Returns2(string content, string reason)
    {
        File.WriteAllText(_temporaryFile, content);

        var (exitCode, output, error) = Run("validate", _temporaryFile);

        exitCode.ShouldBe(ExitCode.Failure);
        output.ShouldBeEmpty();
        error.ShouldStartWith($"{_temporaryFile}: {reason}");
    }

    [Fact]
    public void Validate_FileThatCannotBeOpened_Returns2()
    {
        Run("validate", "missing.xml").ShouldSatisfyAllConditions(
            result => result.ExitCode.ShouldBe(ExitCode.Failure),
            result => result.Error.ShouldStartWith("missing.xml: "));
        Run("validate", AppContext.BaseDirectory).ExitCode.ShouldBe(ExitCode.Failure);
    }

    [Fact]
    public async Task Validate_Pipe_IsSupported()
    {
        var name = $"sepakit-{Guid.NewGuid():N}";
        var path = OperatingSystem.IsWindows() ? $@"\\.\pipe\{name}" : null;
        Assert.SkipWhen(path is null, "Only Windows has named pipes that can be opened like files.");
        using var pipe = new NamedPipeServerStream(name, PipeDirection.Out, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        var content = await File.ReadAllBytesAsync(FixturePath("camt.053/valid/camt.053.001.08.xml"), TestContext.Current.CancellationToken);

        var command = Task.Run(() => Run("validate", path!), TestContext.Current.CancellationToken);
        await pipe.WaitForConnectionAsync(TestContext.Current.CancellationToken);
        await pipe.WriteAsync(content, TestContext.Current.CancellationToken);
        pipe.Close();

        (await command).ExitCode.ShouldBe(ExitCode.Valid);
    }

    [Theory]
    [InlineData]
    [InlineData("validate")]
    [InlineData("validate", "")]
    [InlineData("validate", "--unknown")]
    [InlineData("validate", "a.xml", "b.xml")]
    [InlineData("check", "a.xml")]
    public void Run_WrongArguments_PrintsUsageAsError(params string[] args)
    {
        var (exitCode, output, error) = Run(args);

        exitCode.ShouldBe(ExitCode.Failure);
        output.ShouldBeEmpty();
        error.ShouldContain("iso20022 validate <file>");
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    [InlineData("validate", "--help")]
    public void Run_Help_PrintsUsage(params string[] args)
    {
        var (exitCode, output, error) = Run(args);

        exitCode.ShouldBe(ExitCode.Valid);
        output.ShouldContain("camt.053.001.02, camt.053.001.08, pain.001.001.03, pain.001.001.09");
        error.ShouldBeEmpty();
    }

    [Fact]
    public void Run_Version_PrintsVersion() => Run("--version").Output.ShouldStartWith("0.");

    public void Dispose() => File.Delete(_temporaryFile);

    private static string FixturePath(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    private static (ExitCode ExitCode, string Output, string Error) Run(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var exitCode = new CommandLine(output, error, Clock).Run(args);
        return (exitCode, output.ToString(), error.ToString());
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => now;
    }
}
