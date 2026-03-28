using Xunit;
using Core.Models;

namespace Tests
{
    public class ContextModelTests
    {
        [Fact]
        public void Context_DefaultValues_AreEmpty()
        {
            var context = new Context();

            Assert.Equal("", context.ExtractedText);
            Assert.Equal("", context.Query);
            Assert.Equal("", context.Intent);
        }

        [Fact]
        public void Context_CanSetProperties()
        {
            var context = new Context
            {
                ExtractedText = "test text",
                Query = "search query",
                Intent = "general_search"
            };

            Assert.Equal("test text", context.ExtractedText);
            Assert.Equal("search query", context.Query);
            Assert.Equal("general_search", context.Intent);
        }
    }

    public class InputDataModelTests
    {
        [Fact]
        public void InputData_DefaultValue_IsEmptyArray()
        {
            var input = new InputData();

            Assert.NotNull(input.ImageBytes);
            Assert.Empty(input.ImageBytes);
        }

        [Fact]
        public void InputData_CanSetImageBytes()
        {
            var bytes = new byte[] { 1, 2, 3, 4, 5 };
            var input = new InputData
            {
                ImageBytes = bytes
            };

            Assert.Equal(5, input.ImageBytes.Length);
            Assert.Equal(bytes, input.ImageBytes);
        }
    }
}