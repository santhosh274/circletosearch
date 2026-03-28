using System.Threading.Tasks;
using Core.Models;

namespace Core.Interfaces
{
    public interface IModule
    {
        string Name { get; }
        Task<Context> ProcessAsync(InputData input);
    }
}
