using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        GuessingAgent agent = new GuessingAgent();

        await agent.Run(args);
    }
}
