namespace SepaKit.Cli;

internal enum ExitCode
{
    /// <summary>The file is valid. It can have warnings.</summary>
    Valid = 0,

    /// <summary>The file has errors.</summary>
    Invalid = 1,

    /// <summary>The file could not be checked, or the arguments are wrong.</summary>
    Failure = 2,
}
