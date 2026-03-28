using Xunit;
using Moq;
using Core.Interfaces;
using Core.Models;
using Processing.Gateway;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Tests
{
    public class ProcessingGatewayTests
    {
        [Fact]
        public async Task ProcessAsync_ReturnsContext_WithQueryFromModule()
        {
            var mockModule = new Mock<IModule>();
            mockModule.Setup(m => m.Name).Returns("TestModule");
            mockModule.Setup(m => m.ProcessAsync(It.IsAny<InputData>()))
                .ReturnsAsync(new Context { Query = "test query", ExtractedText = "test text" });

            var modules = new List<IModule> { mockModule.Object };
            var gateway = new ProcessingGateway(modules);

            var input = new InputData { ImageBytes = new byte[] { 1, 2, 3 } };
            var result = await gateway.ProcessAsync(input);

            Assert.Equal("test query", result.Query);
            Assert.Equal("test text", result.ExtractedText);
            mockModule.Verify(m => m.ProcessAsync(It.IsAny<InputData>()), Times.Once);
        }

        [Fact]
        public async Task ProcessAsync_HandlesMultipleModules()
        {
            var mockModule1 = new Mock<IModule>();
            mockModule1.Setup(m => m.ProcessAsync(It.IsAny<InputData>()))
                .ReturnsAsync(new Context { Query = "query1", ExtractedText = "text1" });

            var mockModule2 = new Mock<IModule>();
            mockModule2.Setup(m => m.ProcessAsync(It.IsAny<InputData>()))
                .ReturnsAsync(new Context { Query = "query2", ExtractedText = "text2" });

            var modules = new List<IModule> { mockModule1.Object, mockModule2.Object };
            var gateway = new ProcessingGateway(modules);

            var input = new InputData { ImageBytes = new byte[] { 1, 2, 3 } };
            var result = await gateway.ProcessAsync(input);

            Assert.Equal("query2", result.Query);
            Assert.Equal("text2", result.ExtractedText);
        }

        [Fact]
        public async Task ProcessAsync_HandlesNullModuleResult()
        {
            var mockModule = new Mock<IModule>();
            mockModule.Setup(m => m.ProcessAsync(It.IsAny<InputData>()))
                .ReturnsAsync((Context?)null);

            var modules = new List<IModule> { mockModule.Object };
            var gateway = new ProcessingGateway(modules);

            var input = new InputData { ImageBytes = new byte[] { 1, 2, 3 } };
            var result = await gateway.ProcessAsync(input);

            Assert.Equal("", result.Query);
            Assert.Equal("", result.ExtractedText);
        }
    }
}