using Basemix.Components;
using Basemix.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Basemix.Tests.UI.Components;

public class ConfirmDialogTests
{
    [Fact]
    public async Task Renders_nothing_without_a_prompt()
    {
        var html = await RenderAsync(null);

        html.ShouldNotContain("modal");
    }

    [Fact]
    public async Task Renders_prompt_title_message_and_actions()
    {
        var prompt = new ConfirmationPrompt(
            "Delete rat?",
            "This cannot be undone.",
            "Delete rat",
            "Keep rat");

        var html = await RenderAsync(prompt);

        html.ShouldContain("Delete rat?");
        html.ShouldContain("This cannot be undone.");
        html.ShouldContain("Delete rat");
        html.ShouldContain("Keep rat");
        html.ShouldContain("role=\"dialog\"");
        html.ShouldContain("modal-backdrop");
        html.ShouldContain("autofocus");
    }

    private static async Task<string> RenderAsync(ConfirmationPrompt? prompt)
    {
        await using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<ConfirmDialog>(
                ParameterView.FromDictionary(new Dictionary<string, object?>
                {
                    [nameof(ConfirmDialog.Prompt)] = prompt
                }));
            return output.ToHtmlString();
        });
    }
}
