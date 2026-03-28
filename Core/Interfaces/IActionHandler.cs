using System.Threading.Tasks;
using Core.Models;

namespace Core.Interfaces
{
    public interface IActionHandler
    {
        string Name { get; }
        Task ExecuteAsync(Context context);
    }
}
