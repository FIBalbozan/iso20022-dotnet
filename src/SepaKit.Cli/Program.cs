using SepaKit.Cli;

return (int)new CommandLine(Console.Out, Console.Error, TimeProvider.System).Run(args);
