using System.Buffers;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace SearchForInsideTripletPrimes
{
  /// <summary>
  /// Configuration options for scanning a directory of prime JSON archive files.
  /// </summary>
  public sealed record ScanOptions(
    string InputDirectory,
    string OutputFilePath,
    int BatchSize = 64,
    int MaxSamples = 20,
    int? MaxDegreeOfParallelism = null);

  /// <summary>
  /// Summary statistics produced by <see cref="PrimeArchiveScanner"/>.
  /// </summary>
  public sealed record ScanResult(
    int TotalFiles,
    int FilesProcessed,
    int FilesFailed,
    long TotalPrimesChecked,
    long TotalMatchesFound,
    TimeSpan Elapsed,
    string OutputFilePath,
    IReadOnlyList<string> SampleMatches);

  /// <summary>
  /// Progress snapshot emitted after each batch of JSON files is processed.
  /// </summary>
  public sealed record ScanProgress(
    int FilesProcessed,
    int TotalFiles,
    long TotalPrimesChecked,
    long TotalMatchesFound,
    TimeSpan Elapsed);

  /// <summary>
  /// Scans JSON archive files in parallel and writes matching triplet primes to a text file.
  /// </summary>
  public static class PrimeArchiveScanner
  {
    private readonly record struct FileProcessResult(
      long PrimesChecked,
      List<string> Matches,
      string? ErrorMessage);

    /// <summary>
    /// Scans all top-level <c>*.json</c> files in <paramref name="options"/>.InputDirectory,
    /// writes unique matching primes (one per line) to <paramref name="options"/>.OutputFilePath,
    /// and returns execution statistics.
    /// </summary>
    public static ScanResult ScanDirectory(
      ScanOptions options,
      Action<ScanProgress>? onProgress = null,
      Action<string>? onWarning = null)
    {
      if (!Directory.Exists(options.InputDirectory))
      {
        throw new DirectoryNotFoundException($"Répertoire introuvable : {options.InputDirectory}");
      }

      string[] files = GetSortedJsonFiles(options.InputDirectory);
      string? outputDirectory = Path.GetDirectoryName(Path.GetFullPath(options.OutputFilePath));
      if (!string.IsNullOrEmpty(outputDirectory))
      {
        Directory.CreateDirectory(outputDirectory);
      }

      int degreeOfParallelism = options.MaxDegreeOfParallelism ?? Environment.ProcessorCount;
      var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = degreeOfParallelism };

      // Archive files are ~7-8 MB each, which exceeds ArrayPool<byte>.Shared's 1 MB bucket limit.
      var bufferPool = ArrayPool<byte>.Create(
        maxArrayLength: 32 * 1024 * 1024,
        maxArraysPerBucket: Math.Max(4, degreeOfParallelism * 2));

      var seenMatches = new HashSet<string>(StringComparer.Ordinal);
      var sampleMatches = new List<string>(options.MaxSamples);

      int filesProcessed = 0;
      int filesFailed = 0;
      long totalPrimesChecked = 0;
      long totalMatchesFound = 0;

      var stopwatch = Stopwatch.StartNew();

      using (var writer = new StreamWriter(
        options.OutputFilePath,
        append: false,
        encoding: new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        bufferSize: 65536))
      {
        int batchSize = Math.Max(1, options.BatchSize);
        for (int offset = 0; offset < files.Length; offset += batchSize)
        {
          int count = Math.Min(batchSize, files.Length - offset);
          var batchResults = new FileProcessResult[count];

          Parallel.For(0, count, parallelOptions, i =>
          {
            string filePath = files[offset + i];
            batchResults[i] = ProcessSingleFile(filePath, bufferPool);
          });

          for (int i = 0; i < count; i++)
          {
            FileProcessResult result = batchResults[i];
            if (result.ErrorMessage is not null)
            {
              filesFailed++;
              onWarning?.Invoke($"{Path.GetFileName(files[offset + i])} : {result.ErrorMessage}");
            }
            else
            {
              filesProcessed++;
            }

            totalPrimesChecked += result.PrimesChecked;

            foreach (string match in result.Matches)
            {
              if (!seenMatches.Add(match))
              {
                continue;
              }

              writer.WriteLine(match);
              totalMatchesFound++;

              if (sampleMatches.Count < options.MaxSamples)
              {
                sampleMatches.Add(match);
              }
            }
          }

          onProgress?.Invoke(new ScanProgress(
            FilesProcessed: filesProcessed + filesFailed,
            TotalFiles: files.Length,
            TotalPrimesChecked: totalPrimesChecked,
            TotalMatchesFound: totalMatchesFound,
            Elapsed: stopwatch.Elapsed));
        }
      }

      stopwatch.Stop();

      return new ScanResult(
        TotalFiles: files.Length,
        FilesProcessed: filesProcessed,
        FilesFailed: filesFailed,
        TotalPrimesChecked: totalPrimesChecked,
        TotalMatchesFound: totalMatchesFound,
        Elapsed: stopwatch.Elapsed,
        OutputFilePath: Path.GetFullPath(options.OutputFilePath),
        SampleMatches: sampleMatches);
    }

    /// <summary>
    /// Returns all top-level <c>*.json</c> files ordered numerically when named like <c>primes_&lt;N&gt;.json</c>.
    /// </summary>
    public static string[] GetSortedJsonFiles(string directoryPath)
    {
      string[] files = Directory.GetFiles(directoryPath, "*.json", SearchOption.TopDirectoryOnly);
      Array.Sort(files, CompareArchiveFileNames);
      return files;
    }

    private static int CompareArchiveFileNames(string leftPath, string rightPath)
    {
      string leftName = Path.GetFileNameWithoutExtension(leftPath);
      string rightName = Path.GetFileNameWithoutExtension(rightPath);

      bool leftHasKey = TryExtractTrailingDigits(leftName, out ReadOnlySpan<char> leftDigits);
      bool rightHasKey = TryExtractTrailingDigits(rightName, out ReadOnlySpan<char> rightDigits);

      if (leftHasKey && rightHasKey)
      {
        ReadOnlySpan<char> leftTrimmed = leftDigits.TrimStart('0');
        ReadOnlySpan<char> rightTrimmed = rightDigits.TrimStart('0');

        int lengthCmp = leftTrimmed.Length.CompareTo(rightTrimmed.Length);
        if (lengthCmp != 0)
        {
          return lengthCmp;
        }

        int valueCmp = leftTrimmed.CompareTo(rightTrimmed, StringComparison.Ordinal);
        if (valueCmp != 0)
        {
          return valueCmp;
        }
      }
      else if (leftHasKey != rightHasKey)
      {
        return leftHasKey ? -1 : 1;
      }

      return StringComparer.OrdinalIgnoreCase.Compare(leftName, rightName);
    }

    private static bool TryExtractTrailingDigits(ReadOnlySpan<char> fileNameWithoutExt, out ReadOnlySpan<char> digits)
    {
      int underscoreIndex = fileNameWithoutExt.LastIndexOf('_');
      ReadOnlySpan<char> candidate = underscoreIndex >= 0
        ? fileNameWithoutExt[(underscoreIndex + 1)..]
        : fileNameWithoutExt;

      if (candidate.IsEmpty)
      {
        digits = default;
        return false;
      }

      foreach (char c in candidate)
      {
        if (c < '0' || c > '9')
        {
          digits = default;
          return false;
        }
      }

      digits = candidate;
      return true;
    }

    private static FileProcessResult ProcessSingleFile(string filePath, ArrayPool<byte> bufferPool)
    {
      var matches = new List<string>();
      try
      {
        using var stream = new FileStream(
          filePath,
          FileMode.Open,
          FileAccess.Read,
          FileShare.Read,
          bufferSize: 65536,
          FileOptions.SequentialScan);

        if (stream.Length > Array.MaxLength)
        {
          return new FileProcessResult(0, matches, "Fichier trop volumineux (> 2 Go).");
        }

        int fileLength = (int)stream.Length;
        byte[] buffer = bufferPool.Rent(fileLength);
        try
        {
          stream.ReadExactly(buffer.AsSpan(0, fileLength));
          long primesChecked = ExtractMatchingPrimes(buffer.AsSpan(0, fileLength), matches);
          return new FileProcessResult(primesChecked, matches, null);
        }
        finally
        {
          bufferPool.Return(buffer);
        }
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
      {
        return new FileProcessResult(0, matches, ex.Message);
      }
    }

    private static long ExtractMatchingPrimes(ReadOnlySpan<byte> utf8Json, List<string> matches)
    {
      var readerOptions = new JsonReaderOptions
      {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
      };

      var reader = new Utf8JsonReader(utf8Json, readerOptions);
      if (!reader.Read())
      {
        return 0;
      }

      if (reader.TokenType == JsonTokenType.StartArray)
      {
        return ReadPrimesArray(ref reader, matches);
      }

      if (reader.TokenType != JsonTokenType.StartObject)
      {
        return 0;
      }

      long primesChecked = 0;
      while (reader.Read())
      {
        if (reader.TokenType == JsonTokenType.EndObject)
        {
          break;
        }

        if (reader.TokenType != JsonTokenType.PropertyName)
        {
          continue;
        }

        bool isPrimesProperty =
          reader.ValueTextEquals("Primes"u8) ||
          reader.ValueTextEquals("primes"u8);

        if (!reader.Read())
        {
          break;
        }

        if (isPrimesProperty && reader.TokenType == JsonTokenType.StartArray)
        {
          primesChecked += ReadPrimesArray(ref reader, matches);
        }
        else if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
        {
          reader.Skip();
        }
      }

      return primesChecked;
    }

    private static long ReadPrimesArray(ref Utf8JsonReader reader, List<string> matches)
    {
      long count = 0;
      while (reader.Read())
      {
        if (reader.TokenType == JsonTokenType.EndArray)
        {
          break;
        }

        if (reader.TokenType == JsonTokenType.Number)
        {
          count++;
          ReadOnlySpan<byte> digits = reader.ValueSpan;
          if (TripletPrimeChecker.HasAllTripletGroupsPrime(digits))
          {
            matches.Add(Encoding.ASCII.GetString(digits));
          }
        }
        else if (reader.TokenType == JsonTokenType.String)
        {
          ReadOnlySpan<byte> digits = reader.ValueSpan;
          if (digits.Length > 0 && IsAllAsciiDigits(digits))
          {
            count++;
            if (TripletPrimeChecker.HasAllTripletGroupsPrime(digits))
            {
              matches.Add(Encoding.ASCII.GetString(digits));
            }
          }
        }
        else if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
        {
          reader.Skip();
        }
      }

      return count;
    }

    private static bool IsAllAsciiDigits(ReadOnlySpan<byte> bytes)
    {
      foreach (byte b in bytes)
      {
        if (b < (byte)'0' || b > (byte)'9')
        {
          return false;
        }
      }

      return true;
    }
  }
}
