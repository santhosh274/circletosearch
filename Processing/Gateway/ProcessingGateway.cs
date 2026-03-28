using System.Collections.Generic;
using System.Threading.Tasks;
using Core.Interfaces;
using Core.Models;

namespace Processing.Gateway
{
    public class ProcessingGateway
    {
        private readonly List<IModule> _modules;

        public ProcessingGateway(List<IModule> modules)
        {
            _modules = modules;
        }

        public async Task<Context> ProcessAsync(InputData input)
        {
            Context result = new Context();

            foreach (var module in _modules)
            {
                var moduleResult = await module.ProcessAsync(input);

                if (moduleResult != null)
                {
                    result.ExtractedText = moduleResult.ExtractedText ?? result.ExtractedText;
                    result.Query = moduleResult.Query ?? result.Query;
                }
            }

            return result;
        }
    }
}
