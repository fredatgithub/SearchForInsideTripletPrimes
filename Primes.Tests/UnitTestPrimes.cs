using System.Text;
using FluentAssertions;
using SearchForInsideTripletPrimes;

namespace Primes.Tests
{
  public class UnitTestPrimes
  {
    [Theory]
    [InlineData("137373")]
    [InlineData("137013")]
    [InlineData("137007")]
    [InlineData("101002")]
    [InlineData("101002013")]
    [InlineData("101003005007")]
    [InlineData("997991983")]
    public void HasAllTripletGroupsPrime_ValidTripletPrimes_ReturnsTrueForAllOverloads(string number)
    {
      byte[] asciiBytes = Encoding.ASCII.GetBytes(number);
      ulong numeric = ulong.Parse(number);

      TripletPrimeChecker.HasAllTripletGroupsPrime(asciiBytes).Should().BeTrue();
      TripletPrimeChecker.HasAllTripletGroupsPrime(number.AsSpan()).Should().BeTrue();
      TripletPrimeChecker.HasAllTripletGroupsPrime(numeric).Should().BeTrue();
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("2", true)]
    [InlineData("13", true)]
    [InlineData("97", true)]
    [InlineData("100", true)]
    [InlineData("101", true)]
    [InlineData("997", true)]
    [InlineData("1373", true)]
    [InlineData("13373", true)]
    [InlineData("99991", true)]
    [InlineData("100000", true)]
    [InlineData("137000", true)]
    [InlineData("137001", true)]
    [InlineData("100101", true)]
    [InlineData("101100", true)]
    [InlineData("101004013", true)]
    [InlineData("101009013", true)]
    [InlineData("101121013", true)]
    [InlineData("101999013", true)]
    [InlineData("1373737", true)]
    [InlineData("10000000000000000000", true)]
    [InlineData("013373", false)]
    [InlineData("000101", false)]
    public void HasAllTripletGroupsPrime_InvalidOrNonTripletInputs_ReturnsFalse(string number, bool checkNumeric)
    {
      byte[] asciiBytes = Encoding.ASCII.GetBytes(number);

      TripletPrimeChecker.HasAllTripletGroupsPrime(asciiBytes).Should().BeFalse();
      TripletPrimeChecker.HasAllTripletGroupsPrime(number.AsSpan()).Should().BeFalse();

      if (checkNumeric)
      {
        ulong numeric = ulong.Parse(number);
        TripletPrimeChecker.HasAllTripletGroupsPrime(numeric).Should().BeFalse();
      }
    }

    [Theory]
    [InlineData("137a13")]
    [InlineData("137 013")]
    [InlineData("-13713")]
    [InlineData("137/13")]
    [InlineData("137:13")]
    public void HasAllTripletGroupsPrime_NonDigitCharacters_ReturnsFalse(string invalidInput)
    {
      byte[] asciiBytes = Encoding.ASCII.GetBytes(invalidInput);

      TripletPrimeChecker.HasAllTripletGroupsPrime(asciiBytes).Should().BeFalse();
      TripletPrimeChecker.HasAllTripletGroupsPrime(invalidInput.AsSpan()).Should().BeFalse();
    }

    [Fact]
    public void HasAllTripletGroupsPrime_LongCharSpanOver128Chars_EvaluatesCorrectly()
    {
      // 44 groupes de "101" = 132 caractères (déclenche le chemin heap-allocated dans l'overload ReadOnlySpan<char>)
      string validLong = string.Concat(Enumerable.Repeat("101", 44));
      string invalidLong = validLong[..^3] + "001";

      TripletPrimeChecker.HasAllTripletGroupsPrime(validLong.AsSpan()).Should().BeTrue();
      TripletPrimeChecker.HasAllTripletGroupsPrime(invalidLong.AsSpan()).Should().BeFalse();
    }

    [Fact]
    public void HasAllTripletGroupsPrime_NumericBoundaryAround100000_RequiresAtLeastSixDigits()
    {
      TripletPrimeChecker.HasAllTripletGroupsPrime(0UL).Should().BeFalse();
      TripletPrimeChecker.HasAllTripletGroupsPrime(99_999UL).Should().BeFalse();
      TripletPrimeChecker.HasAllTripletGroupsPrime(100_000UL).Should().BeFalse();
      TripletPrimeChecker.HasAllTripletGroupsPrime(101_002UL).Should().BeTrue();
    }

    [Theory]
    [InlineData("137373", "137373 = 137, 373")]
    [InlineData("137013", "137013 = 137, 13")]
    [InlineData("101002007", "101002007 = 101, 2, 7")]
    [InlineData("101", "101 = 101")]
    [InlineData("13", "13")]
    [InlineData("1373", "1373")]
    [InlineData("", "")]
    public void FormatMatchLine_ReturnsExpectedFormattedText(string input, string expected)
    {
      TripletPrimeChecker.FormatMatchLine(input).Should().Be(expected);
    }
  }
}
