namespace OnlineCodingCompetition.Web.Infrastructure;

using Markdig;
using Microsoft.AspNetCore.Html;

/// <summary>
/// Показва условията на задачите (Markdown) като HTML.
/// HTML в текста е забранен, за да няма XSS: организаторът не може да вмъкне скрипт.
/// </summary>
public class MarkdownRenderer
{
    private readonly MarkdownPipeline pipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .UsePipeTables()
        .UseEmphasisExtras()
        .Build();

    public IHtmlContent Render(string markdown) => new HtmlString(Markdown.ToHtml(markdown ?? string.Empty, this.pipeline));
}
