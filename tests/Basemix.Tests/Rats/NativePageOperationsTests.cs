using System.Collections.Concurrent;
using Basemix.Lib.Rats;
using Basemix.Lib.Rats.Persistence;
using Basemix.Rats;
using Basemix.Shared;
using Basemix.Tests.sdk;
using Shouldly;

namespace Basemix.Tests.Rats;

public class NativePageOperationsTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Theory]
    [InlineData("latest", true)]
    [InlineData("", false)]
    public async Task Pending_refresh_uses_the_latest_term_and_both_filters(string finalTerm, bool initialLoad)
    {
        var repository = new ControlledRatsRepository();
        var filter = new FilterContext();
        var vm = new RatsViewModel(repository, filter, new TestNavigationManager()) { SearchTerm = "first" };
        var operations = new NativePageOperations(error => Task.FromException(error));

        var running = operations.RequestRefreshAsync(initialLoad ? vm.InitializeAsync : vm.Search);
        (await repository.FirstStarted.Task.WaitAsync(Timeout)).ShouldBe(("first", false, true));

        vm.SearchTerm = "intermediate";
        await operations.RequestRefreshAsync(vm.Search);
        vm.HideDeceased = false;
        await operations.RequestRefreshAsync(vm.Search);
        vm.HideUnowned = false;
        await operations.RequestRefreshAsync(vm.Search);
        vm.HideDeceased = true;
        vm.SearchTerm = finalTerm;
        await operations.RequestRefreshAsync(vm.Search);

        // A return from a child can request the same refresh before the active query finishes.
        await operations.RequestRefreshAsync(vm.RefreshPreservingDraftAsync);
        filter.RatsHideDeceased.ShouldBeTrue();
        filter.RatsHideUnowned.ShouldBeFalse();
        repository.Queries.Count.ShouldBe(1);

        repository.FirstResults.SetResult([new RatSearchResult(new RatIdentity(1), "First", null, null)]);
        await running.WaitAsync(Timeout);

        repository.Queries.ToArray().ShouldBe([("first", false, true), (finalTerm, false, null)]);
        vm.RatListItems.ShouldHaveSingleItem().Name.ShouldBe("Latest results");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Failed_or_cancelled_refresh_drains_pending_input_and_allows_later_input(bool cancel)
    {
        var repository = new ControlledRatsRepository();
        var vm = new RatsViewModel(repository, new FilterContext(), new TestNavigationManager());
        var errors = new List<Exception>();
        var operations = new NativePageOperations(error =>
        {
            errors.Add(error);
            return Task.CompletedTask;
        });
        var running = operations.RequestRefreshAsync(vm.Search);
        await repository.FirstStarted.Task.WaitAsync(Timeout);

        vm.SearchTerm = "after failure";
        await operations.RequestRefreshAsync(vm.Search);
        if (cancel)
        {
            repository.FirstResults.SetCanceled();
        }
        else
        {
            repository.FirstResults.SetException(new InvalidOperationException("Query failed"));
        }

        await running.WaitAsync(Timeout);
        errors.ShouldHaveSingleItem();
        vm.RatListItems.ShouldHaveSingleItem().Name.ShouldBe("Latest results");

        vm.SearchTerm = "later";
        await operations.RequestRefreshAsync(vm.Search).WaitAsync(Timeout);
        repository.Queries.Last().Term.ShouldBe("later");
    }

    [Fact]
    public async Task Exclusive_actions_drop_duplicates_and_preserve_pending_refreshes()
    {
        var mutation = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var mutationCalls = 0;
        var refreshCalls = 0;
        var operations = new NativePageOperations(error => Task.FromException(error));

        Task Mutate()
        {
            mutationCalls++;
            return mutation.Task;
        }

        Task Refresh()
        {
            refreshCalls++;
            return Task.CompletedTask;
        }

        var running = operations.RunExclusiveAsync(Mutate);
        await operations.RunExclusiveAsync(Mutate);
        await operations.RequestRefreshAsync(Refresh);
        await operations.RequestRefreshAsync(Refresh);
        mutationCalls.ShouldBe(1);
        refreshCalls.ShouldBe(0);

        mutation.SetResult();
        await running.WaitAsync(Timeout);
        mutationCalls.ShouldBe(1);
        refreshCalls.ShouldBe(1);
        await operations.RunExclusiveAsync(Mutate).WaitAsync(Timeout);
        mutationCalls.ShouldBe(2);
    }

    private sealed class ControlledRatsRepository : IRatsRepository
    {
        public ConcurrentQueue<(string? Term, bool? Deceased, bool? Owned)> Queries { get; } = new();
        public TaskCompletionSource<(string? Term, bool? Deceased, bool? Owned)> FirstStarted { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<List<RatSearchResult>> FirstResults { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<List<RatSearchResult>> SearchRat(string? nameSearchTerm = null, bool? deceased = null,
            bool? owned = null, Sex? sex = null, bool? isAssignedToLitter = null)
        {
            var query = (nameSearchTerm, deceased, owned);
            this.Queries.Enqueue(query);
            if (this.FirstStarted.TrySetResult(query))
            {
                return this.FirstResults.Task;
            }

            return Task.FromResult(new List<RatSearchResult>
            {
                new(new RatIdentity(2), "Latest results", null, null)
            });
        }

        public Task<long> CreateRat() => throw new NotSupportedException();
        public Task<long> AddRat(Rat rat) => throw new NotSupportedException();
        public Task UpdateRat(Rat rat) => throw new NotSupportedException();
        public Task<Rat?> GetRat(long id) => throw new NotSupportedException();
        public Task<List<Rat>> GetAll() => throw new NotSupportedException();
        public Task DeleteRat(long id) => throw new NotSupportedException();
    }
}
