using System.IO;
using Anomaly.Shapes;
using Anomaly.Tools.Shapes;

// dotnet run --project tools/Anomaly.Tools.Shapes [-- the repository's root]
string root = args.Length > 0 ? args[0] : FindRoot();
string output = Path.Combine(root, "src", "Shapes", "Generated", "ModelShapes.txt");
string text = ShapeMaker.MakeTable(Path.Combine(root, "godot", "assets", "models"));
File.WriteAllText(output, text);
Console.WriteLine($"{output}: {text.Split('\n').Length - 2} parts");
byte[] pictures = PictureMaker.MakeTable(Path.Combine(root, "godot", "assets", "tg"));
output = Path.Combine(root, "src", "Shapes", "Generated", "PictureShapes.bin");
File.WriteAllBytes(output, pictures);
Console.WriteLine($"{output}: {new PictureTable(pictures).Icons.Count} icons, {pictures.Length / 1024} KB");
return 0;

static string FindRoot()
{
    for (DirectoryInfo at = new(Directory.GetCurrentDirectory()); at != null; at = at.Parent)
        if (File.Exists(Path.Combine(at.FullName, "AnomalyStation.sln")))
            return at.FullName;
    throw new DirectoryNotFoundException("run it inside the repository, or give the repository's root");
}
