namespace SearchForInsideTripletPrimes
{
  internal class Program
  {
    static void Main()
    {
      Action<string> Display = Console.WriteLine;
      Display("Recherche des nombres premiers à l'intérieur d'un nombre premier");


      Display("Press any key to exit...");
      Console.ReadKey();
    }
  }
}
