using System.Reflection;

namespace SepaKit.Cli;

/// <summary>Understands the arguments and runs the command.</summary>
internal sealed class CommandLine(TextWriter output, TextWriter error, TimeProvider timeProvider)
{
    private static readonly string Usage = $"""
        Validates ISO 20022 files against the official schema and the SEPA rules.

        Usage:
          iso20022 validate <file>
          iso20022 --help
          iso20022 --version

        Supported messages:
          {string.Join(", ", ValidateCommand.SupportedMessages)}

        Exit codes:
          0  The file is valid. It can have warnings.
          1  The file has errors.
          2  The file could not be checked, or the arguments are wrong.
        """;

    public ExitCode Run(string[] args)
    {
        switch (args)
        {
            case ["validate", var path] when path.Length > 0 && !path.StartsWith('-'):
                return new ValidateCommand(output, error, timeProvider).Run(path);
            case ["--help" or "-h"] or ["validate", "--help" or "-h"]:
                output.WriteLine(Usage);
                return ExitCode.Valid;
            case ["--version"]:
                output.WriteLine(GetVersion());
                return ExitCode.Valid;
            default:
                error.WriteLine(Usage);
                return ExitCode.Failure;
        }
    }

    private static string GetVersion() =>
        typeof(CommandLine).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
}
