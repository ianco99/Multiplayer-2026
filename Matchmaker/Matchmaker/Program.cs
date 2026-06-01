using ianco99.ToolBox.Services;
using NetBanana.BaseDLL;

namespace Matchmaker
{
    public class Program
    {
        static void Main()
        {
            Console.WriteLine("Welcome to C# Multijugador");

            
            Matchmaker mm = new Matchmaker();
            bool isMatchMakerOn = true;

            while (isMatchMakerOn)
            {
                Thread.Sleep(200);

                mm.Tick();
            }
        }
    }
}
