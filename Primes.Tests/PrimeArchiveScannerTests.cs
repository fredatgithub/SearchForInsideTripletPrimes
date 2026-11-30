using FluentAssertions;
using SearchForInsideTripletPrimes;

namespace Primes.Tests
{
  public class PrimeArchiveScannerTests : IDisposable
  {
    private readonly string _tempDir;

    public PrimeArchiveScannerTests()
    {
      _tempDir = Path.Combine(Path.GetTempPath(), $"primes_tests_{Guid.NewGuid():N}");
      Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
      if (Directory.Exists(_tempDir))
      {
        Directory.Delete(_tempDir, recursive: true);
      }
    }

    [Fact]
    public void GetSortedJsonFiles_SortsNumericSuffixesBeforeNonNumericAndIgnoresNonJson()
    {
      File.WriteAllText(Path.Combine(_tempDir, "primes_100003.json"), "[]");
      File.WriteAllText(Path.Combine(_tempDir, "primes_10.json"), "[]");
      File.WriteAllText(Path.Combine(_tempDir, "primes_007.json"), "[]");
      File.WriteAllText(Path.Combine(_tempDir, "primes_2.json"), "[]");
      File.WriteAllText(Path.Combine(_tempDir, "primes_abc.json"), "[]");
      File.WriteAllText(Path.Combine(_tempDir, "other.json"), "[]");
      File.WriteAllText(Path.Combine(_tempDir, "notes.txt"), "ignored");

      string nestedDir = Path.Combine(_tempDir, "nested");
      Directory.CreateDirectory(nestedDir);
      File.WriteAllText(Path.Combine(nestedDir, "primes_1.json"), "[]");

      string[] sortedNames = PrimeArchiveScanner.GetSortedJsonFiles(_tempDir)
        .Select(Path.GetFileName)
        .ToArray()!;

      sortedNames.Should().Equal(
        "primes_2.json",
        "primes_007.json",
        "primes_10.json",
        "primes_100003.json",
        "other.json",
        "primes_abc.json");
    }

    [Fact]
    public void ScanDirectory_WhenDirectoryDoesNotExist_ThrowsDirectoryNotFoundException()
    {
      string missingDir = Path.Combine(_tempDir, "missing");
      string outFile = Path.Combine(_tempDir, "results.txt");

      Action act = () => PrimeArchiveScanner.ScanDirectory(new ScanOptions(missingDir, outFile));

      act.Should().Throw<DirectoryNotFoundException>()
        .WithMessage($"*{missingDir}*");
    }

    [Fact]
    public void ScanDirectory_DeduplicatesBoundaryMatchesAndCreatesOutputDirectory()
    {
      File.WriteAllText(Path.Combine(_tempDir, "primes_99991.json"), """
      {
        "FileVersion": "1.0",
        "Primes": [99991, 101]
      }
      """);

      File.WriteAllText(Path.Combine(_tempDir, "primes_100003.json"), """
      {
        "FileVersion": "1.0",
        "Primes": [13, 101, 1373, 137013, 137001, 137373]
      }
      """);

      File.WriteAllText(Path.Combine(_tempDir, "primes_137373.json"), """
      {
        "FileVersion": "1.0",
        "Primes": [137373, 101007013, 101000013]
      }
      """);

      string outFile = Path.Combine(_tempDir, "nested_out", "results.txt");
      var progressSnapshots = new List<ScanProgress>();

      ScanResult result = PrimeArchiveScanner.ScanDirectory(
        new ScanOptions(_tempDir, outFile, BatchSize: 2, MaxDegreeOfParallelism: 2),
        onProgress: progressSnapshots.Add);

      result.TotalFiles.Should().Be(3);
      result.FilesProcessed.Should().Be(3);
      result.FilesFailed.Should().Be(0);
      result.TotalPrimesChecked.Should().Be(11);
      result.TotalMatchesFound.Should().Be(3);
      result.OutputFilePath.Should().Be(Path.GetFullPath(outFile));

      File.Exists(outFile).Should().BeTrue();
      File.ReadAllLines(outFile).Should().Equal(
        "137013 = 137, 13",
        "137373 = 137, 373",
        "101007013 = 101, 7, 13");

      progressSnapshots.Should().HaveCount(2);
      progressSnapshots[^1].FilesProcessed.Should().Be(3);
      progressSnapshots[^1].TotalMatchesFound.Should().Be(3);
    }

    [Fact]
    public void ScanDirectory_SupportsTopLevelArraysLowercasePropertyStringsCommentsAndTrailingCommas()
    {
      File.WriteAllText(Path.Combine(_tempDir, "primes_1.json"), """
      // Commentaire autorisé
      [
        137007,
        "101002013",
        "not_a_number",
        101,
      ]
      """);

      File.WriteAllText(Path.Combine(_tempDir, "primes_2.json"), """
      {
        "metadata": { "nested": [137373] },
        "primes": ["137373", "013373", 137001]
      }
      """);

      string outFile = Path.Combine(_tempDir, "results.txt");

      ScanResult result = PrimeArchiveScanner.ScanDirectory(new ScanOptions(_tempDir, outFile));

      result.FilesProcessed.Should().Be(2);
      result.FilesFailed.Should().Be(0);
      result.TotalPrimesChecked.Should().Be(6);
      result.TotalMatchesFound.Should().Be(3);

      File.ReadAllLines(outFile).Should().Equal(
        "137007 = 137, 7",
        "101002013 = 101, 2, 13",
        "137373 = 137, 373");
    }

    [Fact]
    public void ScanDirectory_WhenOneFileHasInvalidJson_ReportsWarningAndContinues()
    {
      File.WriteAllText(Path.Combine(_tempDir, "primes_1.json"), """
      { "Primes": [137373] }
      """);
      File.WriteAllText(Path.Combine(_tempDir, "primes_2.json"), "{ invalid json ");

      string outFile = Path.Combine(_tempDir, "results.txt");
      var warnings = new List<string>();

      ScanResult result = PrimeArchiveScanner.ScanDirectory(
        new ScanOptions(_tempDir, outFile),
        onWarning: warnings.Add);

      result.TotalFiles.Should().Be(2);
      result.FilesProcessed.Should().Be(1);
      result.FilesFailed.Should().Be(1);
      result.TotalMatchesFound.Should().Be(1);

      warnings.Should().ContainSingle()
        .Which.Should().StartWith("primes_2.json :");

      File.ReadAllLines(outFile).Should().Equal("137373 = 137, 373");
    }

    [Fact]
    public void ScanDirectory_WhenDirectoryIsEmpty_WritesEmptyOutputFile()
    {
      string outFile = Path.Combine(_tempDir, "empty.txt");

      ScanResult result = PrimeArchiveScanner.ScanDirectory(new ScanOptions(_tempDir, outFile));

      result.TotalFiles.Should().Be(0);
      result.FilesProcessed.Should().Be(0);
      result.FilesFailed.Should().Be(0);
      result.TotalPrimesChecked.Should().Be(0);
      result.TotalMatchesFound.Should().Be(0);

      File.Exists(outFile).Should().BeTrue();
      File.ReadAllLines(outFile).Should().BeEmpty();
    }
  }
}
