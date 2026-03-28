using Core.Models;

namespace Processing.ContextEngine
{
    public class ContextEngine
    {
        public Context Enrich(Context ctx)
        {
            if (!string.IsNullOrEmpty(ctx.Query) && ctx.Query.Contains("error", StringComparison.OrdinalIgnoreCase))
                ctx.Intent = "developer_search";
            else
                ctx.Intent = "general_search";
            return ctx;
        }
    }
}
