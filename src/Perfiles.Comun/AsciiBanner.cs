namespace Perfiles.Comun;

/// <summary>
/// Firma PAANDRADE. Misma forma que el resto del portafolio. Se llama
/// desde Program.cs de cada host (Api + Web).
/// </summary>
public static class AsciiBanner
{
    private const string Banner = """

         ____   _    _   _ ____  ____      _    ____  _____
        |  _ \ / \  | \ | |  _ \|  _ \    / \  |  _ \| ____|
        | |_) / _ \ |  \| | | | | |_) |  / _ \ | | | |  _|
        |  __/ ___ \| |\  | |_| |  _ <  / ___ \| |_| | |___
        |_| /_/   \_\_| \_|____/|_| \_\/_/   \_\____/|_____|

        """;

    public static void Print(string subtitulo)
    {
        var prev = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(Banner);
        Console.ResetColor();
        Console.WriteLine($"    {subtitulo}");
        Console.WriteLine();
    }
}
