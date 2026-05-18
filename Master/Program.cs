using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        MasterController controller = new MasterController();

        await controller.Run(args);
    }
}
