using System.Globalization;
using SepaKit.Camt053;
using SepaKit.Pain001;
using SepaKit.Validation;

namespace SepaKit.Cli;

/// <summary>Validates one file. Issues go to the output, and reasons why a file cannot be checked go to the error output.</summary>
internal sealed class ValidateCommand(TextWriter output, TextWriter error, TimeProvider timeProvider)
{
    private static readonly SortedDictionary<string, Func<Stream, TimeProvider, ValidationResult>> Validators =
        new(StringComparer.Ordinal)
        {
            ["camt.053.001.02"] = ValidateCamt053,
            ["camt.053.001.08"] = ValidateCamt053,
            ["pain.001.001.03"] = ValidatePain001,
            ["pain.001.001.09"] = ValidatePain001,
        };

    public static IEnumerable<string> SupportedMessages => Validators.Keys;

    public ExitCode Run(string path)
    {
        try
        {
            using var file = OpenSeekable(path);
            return Validate(path, file);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Fail(path, exception.Message);
        }
    }

    private ExitCode Validate(string path, Stream file)
    {
        if (MessageVersionDetector.Detect(file) is not { } message)
        {
            return Fail(path, "This is not an ISO 20022 message.");
        }

        if (!Validators.TryGetValue(message, out var validate))
        {
            return Fail(path, $"The message {message} is not supported. Supported are {string.Join(", ", SupportedMessages)}.");
        }

        var result = validate(file, timeProvider);
        foreach (var issue in result.Issues)
        {
            output.WriteLine(issue);
        }

        var errors = result.Issues.Count(issue => issue.Severity == ValidationSeverity.Error);
        var warnings = result.Issues.Count - errors;
        output.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"{path}: {message} is {(result.IsValid ? "valid" : "not valid")} (errors: {errors}, warnings: {warnings})"));
        return result.IsValid ? ExitCode.Valid : ExitCode.Invalid;
    }

    private ExitCode Fail(string path, string reason)
    {
        error.WriteLine($"{path}: {reason}");
        return ExitCode.Failure;
    }

    /// <summary>Pipes, for example from the shell syntax <c>&lt;(command)</c>, can be read only once, so they are copied.</summary>
    private static Stream OpenSeekable(string path)
    {
        var file = File.OpenRead(path);
        if (file.CanSeek)
        {
            return file;
        }

        using (file)
        {
            var copy = new MemoryStream();
            file.CopyTo(copy);
            copy.Position = 0;
            return copy;
        }
    }

    private static ValidationResult ValidatePain001(Stream file, TimeProvider timeProvider) =>
        Pain001Validator.Create(timeProvider: timeProvider).Validate(file);

    private static ValidationResult ValidateCamt053(Stream file, TimeProvider timeProvider) =>
        Camt053Validator.Create(timeProvider: timeProvider).Validate(file);
}
