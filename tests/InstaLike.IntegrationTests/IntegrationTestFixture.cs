using System;
using System.Threading.Tasks;
using Mocha.Mediator;
using Xunit;

namespace InstaLike.IntegrationTests
{
    [Collection(TestInfrastructureFactory.CollectionName)]
    public abstract class IntegrationTestFixture : IAsyncLifetime
    {
        protected IntegrationTestFixture(TestInfrastructureFactory infrastructure)
        {
            Infrastructure = infrastructure;
        }

        protected TestInfrastructureFactory Infrastructure { get; }

        public async ValueTask InitializeAsync()
        {
            await Infrastructure.ResetAsync();
        }

        public ValueTask DisposeAsync()
        {
            GC.SuppressFinalize(this);
            return ValueTask.CompletedTask;
        }

        /// <summary>
        /// Sends the command in a session of its own, like a single request.
        /// </summary>
        protected async Task<TResponse> SendAsync<TResponse>(ICommand<TResponse> command)
        {
            using var session = Infrastructure.OpenSession();
            return await new TestMediatorBuilder(session, Infrastructure.PictureStore).Build().SendAsync(command, TestContext.Current.CancellationToken);
        }
    }
}
