using Xunit;
using Core.Models;
using Processing.ContextEngine;

namespace Tests
{
    public class ContextEngineTests
    {
        [Fact]
        public void Enrich_WithErrorQuery_SetsDeveloperSearchIntent()
        {
            var context = new Context { Query = "error in code" };
            var engine = new ContextEngine();

            var result = engine.Enrich(context);

            Assert.Equal("developer_search", result.Intent);
        }

        [Fact]
        public void Enrich_WithoutErrorQuery_SetsGeneralSearchIntent()
        {
            var context = new Context { Query = "weather today" };
            var engine = new ContextEngine();

            var result = engine.Enrich(context);

            Assert.Equal("general_search", result.Intent);
        }

        [Fact]
        public void Enrich_WithNullQuery_SetsGeneralSearchIntent()
        {
            var context = new Context { Query = null };
            var engine = new ContextEngine();

            var result = engine.Enrich(context);

            Assert.Equal("general_search", result.Intent);
        }

        [Fact]
        public void Enrich_HandlesCaseInsensitiveError()
        {
            var context = new Context { Query = "ERROR in system" };
            var engine = new ContextEngine();

            var result = engine.Enrich(context);

            Assert.Equal("developer_search", result.Intent);
        }
    }
}