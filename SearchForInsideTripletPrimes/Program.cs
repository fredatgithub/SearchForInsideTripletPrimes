using System.Diagnostics;

namespace SearchForInsideTripletPrimes
{
  internal class Program
  {
    private const string DefaultArchiveDirectory =
      @"..\..\..\..\..\repos\ConsoleAppSearchForPrimeToJson\ConsoleAppSearchForPrimeToJson\bin\Debug\net9.0\archives";

    private const string DefaultOutputFileName = "triplet_primes_results.txt";

    static int Main(string[] args)
    {
      if (args.Any(a => string.Equals(a, "--test", StringComparison.OrdinalIgnoreCase)))
      {
        return RunSelfTests();
      }

      bool noPause = args.Any(a => string.Equals(a, "--no-pause", StringComparison.OrdinalIgnoreCase));
      (string inputDirectory, string outputFilePath) = ParsePaths(args);

      Console.WriteLine("Recherche des nombres premiers dont chaque groupe disjoint de 3 chiffres est aussi premier");
      Console.WriteLine($"Répertoire source : {inputDirectory}");
      Console.WriteLine($"Fichier de sortie : {Path.GetFullPath(outputFilePath)}");
      Console.WriteLine();

      if (!Directory.Exists(inputDirectory))
      {
        Console.Error.WriteLine($"Erreur : le répertoire '{inputDirectory}' est introuvable.");
        PauseIfInteractive(noPause);
        return 1;
      }

      var lastProgressTime = Stopwatch.StartNew();
      var options = new ScanOptions(inputDirectory, outputFilePath);

      ScanResult result = PrimeArchiveScanner.ScanDirectory(
        options,
        onProgress: progress =>
        {
          if (progress.FilesProcessed == progress.TotalFiles || lastProgressTime.ElapsedMilliseconds >= 1000)
          {
            double pct = progress.TotalFiles > 0
              ? (double)progress.FilesProcessed / progress.TotalFiles * 100.0
              : 100.0;
            Console.WriteLine(
              $"Progression : {progress.FilesProcessed}/{progress.TotalFiles} fichiers ({pct:F1}%) | " +
              $"Analysés : {progress.TotalPrimesChecked:N0} | Trouvés : {progress.TotalMatchesFound:N0} | " +
              $"Temps : {progress.Elapsed:hh\\:mm\\:ss}");
            lastProgressTime.Restart();
          }
        },
        onWarning: warning => Console.Error.WriteLine($"[Avertissement] {warning}"));

      if (result.TotalMatchesFound > 0)
      {
        Console.WriteLine();
        Console.WriteLine($"=== Résultats ({result.TotalMatchesFound:N0}) ===");
        foreach (string line in File.ReadLines(result.OutputFilePath))
        {
          Console.WriteLine(line);
        }
      }

      Console.WriteLine();
      Console.WriteLine("=== Résumé ===");
      Console.WriteLine($"Fichiers JSON traités : {result.FilesProcessed:N0} / {result.TotalFiles:N0}");
      if (result.FilesFailed > 0)
      {
        Console.WriteLine($"Fichiers en erreur    : {result.FilesFailed:N0}");
      }

      Console.WriteLine($"Nombres analysés      : {result.TotalPrimesChecked:N0}");
      Console.WriteLine($"Nombres correspondants: {result.TotalMatchesFound:N0}");
      Console.WriteLine($"Durée totale          : {result.Elapsed:hh\\:mm\\:ss\\.fff}");
      Console.WriteLine($"Résultats enregistrés : {result.OutputFilePath}");

      PauseIfInteractive(noPause);
      return result.FilesFailed > 0 ? 2 : 0;
    }

    private static (string InputDirectory, string OutputFilePath) ParsePaths(string[] args)
    {
      string? inputDir = null;
      string? outputPath = null;

      for (int i = 0; i < args.Length; i++)
      {
        string arg = args[i];
        if (string.Equals(arg, "--no-pause", StringComparison.OrdinalIgnoreCase))
        {
          continue;
        }

        if (string.Equals(arg, "--dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
        {
          inputDir = args[++i];
        }
        else if (string.Equals(arg, "--out", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
        {
          outputPath = args[++i];
        }
        else if (!arg.StartsWith("--", StringComparison.Ordinal))
        {
          if (inputDir is null)
          {
            inputDir = arg;
          }
          else if (outputPath is null)
          {
            outputPath = arg;
          }
        }
      }

      inputDir ??= DefaultArchiveDirectory;
      outputPath ??= Path.Combine(Environment.CurrentDirectory, DefaultOutputFileName);
      return (inputDir, outputPath);
    }

    private static void PauseIfInteractive(bool noPause)
    {
      if (!noPause && !Console.IsInputRedirected)
      {
        Console.WriteLine();
        Console.WriteLine("Press any key to exit...");
        Console.ReadKey(intercept: true);
      }
    }

    private static int RunSelfTests()
    {
      var cases = new (string Input, ulong? Numeric, bool Expected)[]
      {
        ("2", 2, false),           // < 3 digits
        ("13", 13, false),         // < 3 digits
        ("97", 97, false),         // < 3 digits
        ("100", 100, false),       // 100 is composite
        ("101", 101, false),       // 3 digits (< 6 digits, single group)
        ("997", 997, false),       // 3 digits (< 6 digits, single group)
        ("1373", 1373, false),     // 4 digits (not multiple of 3)
        ("13373", 13373, false),   // 5 digits (not multiple of 3)
        ("137373", 137373, true),  // 137, 373 both prime
        ("137013", 137013, true),  // 137, 013 (13) both prime
        ("137007", 137007, true),  // 137, 007 (7) both prime
        ("137001", 137001, false), // 001 (1) is not prime
        ("137000", 137000, false), // 000 (0) is not prime
        ("013373", null, false),   // leading zero on whole number
        ("101002013", 101002013, true), // 101, 002 (2), 013 (13)
        ("10000000000000000000", 10000000000000000000UL, false) // 20 digits
      };

      foreach ((string input, ulong? numeric, bool expected) in cases)
      {
        bool actualChar = TripletPrimeChecker.HasAllTripletGroupsPrime(input.AsSpan());
        bool actualBytes = TripletPrimeChecker.HasAllTripletGroupsPrime(System.Text.Encoding.ASCII.GetBytes(input));

        if (actualChar != expected || actualBytes != expected)
        {
          Console.Error.WriteLine($"ECHEC test '{input}' : attendu={expected}, char={actualChar}, bytes={actualBytes}");
          return 1;
        }

        if (numeric.HasValue)
        {
          bool actualNum = TripletPrimeChecker.HasAllTripletGroupsPrime(numeric.Value);
          if (actualNum != expected)
          {
            Console.Error.WriteLine($"ECHEC test numérique {numeric.Value} : attendu={expected}, actual={actualNum}");
            return 1;
          }
        }
      }

      // Test end-to-end JSON archive scanning with temp directory (including boundary duplicate).
      string tempDir = Path.Combine(Path.GetTempPath(), $"triplet_test_{Guid.NewGuid():N}");
      Directory.CreateDirectory(tempDir);
      try
      {
        File.WriteAllText(Path.Combine(tempDir, "primes_100003.json"), """
        {
          "FileVersion": "1.0",
          "Primes": [13, 101, 1373, 137013, 137001, 137373]
        }
        """);

        File.WriteAllText(Path.Combine(tempDir, "primes_137373.json"), """
        {
          "FileVersion": "1.0",
          "Primes": [137373, 101007013, 101000013]
        }
        """);

        File.WriteAllText(Path.Combine(tempDir, "primes_99991.json"), """
        {
          "FileVersion": "1.0",
          "Primes": [99991, 101]
        }
        """);

        string outFile = Path.Combine(tempDir, "results.txt");
        ScanResult scan = PrimeArchiveScanner.ScanDirectory(new ScanOptions(tempDir, outFile, BatchSize: 2));

        string[] lines = File.ReadAllLines(outFile);
        string[] expectedLines =
        [
          "137013 = 137, 13",
          "137373 = 137, 373",
          "101007013 = 101, 7, 13"
        ];

        if (scan.TotalFiles != 3 || scan.FilesProcessed != 3 || scan.FilesFailed != 0)
        {
          Console.Error.WriteLine($"ECHEC test scan counts : {scan}");
          return 1;
        }

        if (!lines.SequenceEqual(expectedLines))
        {
          Console.Error.WriteLine($"ECHEC test scan lines : [{string.Join(", ", lines)}]");
          return 1;
        }
      }
      finally
      {
        Directory.Delete(tempDir, recursive: true);
      }

      Console.WriteLine("Tous les auto-tests ont réussi !");
      return 0;
    }
  }
}
