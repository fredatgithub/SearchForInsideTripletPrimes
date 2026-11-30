namespace SearchForInsideTripletPrimes
{
  /// <summary>
  /// Checks whether a prime number's decimal representation consists of at least two
  /// disjoint 3-digit groups that are each prime when leading zeros are ignored.
  /// </summary>
  public static class TripletPrimeChecker
  {
    private static readonly bool[] IsPrimeUnder1000 = BuildPrimeLookupUnder1000();

    private static bool[] BuildPrimeLookupUnder1000()
    {
      var table = new bool[1000];
      for (int n = 2; n < table.Length; n++)
      {
        table[n] = true;
      }

      for (int p = 2; p * p < table.Length; p++)
      {
        if (!table[p])
        {
          continue;
        }

        for (int multiple = p * p; multiple < table.Length; multiple += p)
        {
          table[multiple] = false;
        }
      }

      return table;
    }

    /// <summary>
    /// Returns <c>true</c> if <paramref name="asciiDigits"/> has at least 6 digits (at least 2 groups),
    /// has a length divisible by 3, has no leading zero on the whole number, and every
    /// disjoint 3-digit block evaluates to a prime number (ignoring leading zeros within each block).
    /// </summary>
    public static bool HasAllTripletGroupsPrime(ReadOnlySpan<byte> asciiDigits)
    {
      if (asciiDigits.Length < 6 || asciiDigits.Length % 3 != 0)
      {
        return false;
      }

      if (asciiDigits[0] == (byte)'0')
      {
        return false;
      }

      for (int i = 0; i < asciiDigits.Length; i += 3)
      {
        int d0 = asciiDigits[i] - (byte)'0';
        int d1 = asciiDigits[i + 1] - (byte)'0';
        int d2 = asciiDigits[i + 2] - (byte)'0';

        if ((uint)d0 > 9 || (uint)d1 > 9 || (uint)d2 > 9)
        {
          return false;
        }

        int groupValue = (d0 * 100) + (d1 * 10) + d2;
        if (!IsPrimeUnder1000[groupValue])
        {
          return false;
        }
      }

      return true;
    }

    /// <summary>
    /// String/char overload of <see cref="HasAllTripletGroupsPrime(ReadOnlySpan{byte})"/>.
    /// </summary>
    public static bool HasAllTripletGroupsPrime(ReadOnlySpan<char> digits)
    {
      if (digits.Length < 6 || digits.Length % 3 != 0)
      {
        return false;
      }

      byte[]? rented = digits.Length > 128 ? new byte[digits.Length] : null;
      Span<byte> asciiDigits = rented is not null ? rented : stackalloc byte[digits.Length];

      for (int i = 0; i < digits.Length; i++)
      {
        char c = digits[i];
        if (c < '0' || c > '9')
        {
          return false;
        }

        asciiDigits[i] = (byte)c;
      }

      return HasAllTripletGroupsPrime(asciiDigits);
    }

    /// <summary>
    /// Numeric overload checking an unsigned 64-bit integer without string allocation.
    /// </summary>
    public static bool HasAllTripletGroupsPrime(ulong number)
    {
      if (number < 100_000)
      {
        return false;
      }

      while (number >= 1000)
      {
        int group = (int)(number % 1000);
        if (!IsPrimeUnder1000[group])
        {
          return false;
        }

        number /= 1000;
      }

      // The leading block must be 100..999 so total digit count is a multiple of 3.
      return number >= 100 && IsPrimeUnder1000[(int)number];
    }

    /// <summary>
    /// Formats a matching number and its disjoint 3-digit prime groups as
    /// <c>{prime} = {g1}, {g2}, ...</c> with leading zeros stripped from each group.
    /// </summary>
    public static string FormatMatchLine(string numberText)
    {
      if (numberText.Length < 3 || numberText.Length % 3 != 0)
      {
        return numberText;
      }

      var sb = new System.Text.StringBuilder(numberText.Length + 3 + (numberText.Length / 3) * 5);
      sb.Append(numberText);
      sb.Append(" = ");

      ReadOnlySpan<char> span = numberText.AsSpan();
      for (int i = 0; i < span.Length; i += 3)
      {
        if (i > 0)
        {
          sb.Append(", ");
        }

        int value = ((span[i] - '0') * 100) + ((span[i + 1] - '0') * 10) + (span[i + 2] - '0');
        sb.Append(value);
      }

      return sb.ToString();
    }
  }
}
