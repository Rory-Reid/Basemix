using Basemix.Lib.Litters;
using Basemix.Lib.Litters.Persistence;
using Basemix.Lib.Rats;
using Basemix.Litters;
using Basemix.Shared;
using Basemix.Tests.sdk;
using Shouldly;

namespace Basemix.Tests.Litters;

public class LitterSearchGenerationTests
{
    [Fact]
    public async Task Stale_search_results_are_ignored_when_a_newer_search_completes_first()
    {
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstResults = new TaskCompletionSource<List<LitterOverview>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondResults = new List<LitterOverview>
        {
            new LitterOverview(new LitterIdentity(22)) { Name = "Newer" }
        };
        var calls = 0;
        var repository = new ControlledLittersRepository(search =>
        {
            calls++;
            if (calls == 1)
            {
                firstStarted.TrySetResult();
                return firstResults.Task;
            }

            return Task.FromResult(secondResults);
        });
        var viewModel = new LittersViewModel(repository, new FilterContext(), new TestNavigationManager());

        var firstSearch = viewModel.Search();
        await firstStarted.Task;
        await viewModel.Search();

        firstResults.SetResult(new List<LitterOverview>
        {
            new LitterOverview(new LitterIdentity(11)) { Name = "Stale" }
        });
        await firstSearch;

        viewModel.LitterList.ShouldBe(secondResults);
        viewModel.LitterItems.ShouldHaveSingleItem().Name.ShouldBe("Newer");
    }

    private sealed class ControlledLittersRepository(Func<bool?, Task<List<LitterOverview>>> search) : ILittersRepository
    {
        public Task<Litter?> GetLitter(long id) => throw new NotImplementedException();
        public Task<List<LitterOverview>> SearchLitters(bool? bredByMe = null) => search(bredByMe);
        public Task<long> CreateLitter(RatIdentity? damId = null, RatIdentity? sireId = null) => throw new NotImplementedException();
        public Task UpdateLitter(Litter litter) => throw new NotImplementedException();
        public Task<AddOffspringResult> AddOffspring(LitterIdentity id, RatIdentity ratId) => throw new NotImplementedException();
        public Task<BulkAddOffspringResult> BulkAddOffspring(LitterIdentity id, BulkAddOffspringRequest request) => throw new NotImplementedException();
        public Task<RemoveOffspringResult> RemoveOffspring(LitterIdentity id, RatIdentity ratId) => throw new NotImplementedException();
        public Task DeleteLitter(LitterIdentity id) => throw new NotImplementedException();
    }
}
