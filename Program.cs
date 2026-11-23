using VoidRelay;

AppDomain.CurrentDomain.UnhandledException += (_, error) =>
{
    File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "crash.txt"), error.ExceptionObject.ToString());
};

try
{
    using var game = new RelayGame();
    game.Run();
}
catch (Exception error)
{
    File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "crash.txt"), error.ToString());
    throw;
}
