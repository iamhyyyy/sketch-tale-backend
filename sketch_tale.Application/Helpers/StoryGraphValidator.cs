using sketch_tale.Domain.Entities;

namespace sketch_tale.Application.Helpers;

/// <summary>
/// Kiểm tra tính hợp lệ của đồ thị trang - lựa chọn (branching story) trước khi Publish hoặc xem sơ đồ.
/// </summary>
public static class StoryGraphValidator
{
    private sealed record GraphPageNode(
        Guid Id,
        int PageNumber,
        string? RawText,
        string? BackgroundUrl,
        bool IsStartPage,
        bool IsEndingPage);

    private sealed record GraphChoiceEdge(
        Guid SourcePageId,
        Guid TargetPageId,
        bool RequiredCanFly,
        bool RequiredCanSwim);

    public static List<string> Validate(
        IReadOnlyCollection<StoryPageTemplate> validPages,
        IReadOnlyCollection<StoryPageChoiceTemplate> choices)
    {
        var nodes = validPages.Select(p => new GraphPageNode(p.Id, p.PageNumber, p.RawText, p.BackgroundUrl, p.IsStartPage, p.IsEndingPage)).ToList();
        var edges = choices.Select(c => new GraphChoiceEdge(c.SourcePageId, c.TargetPageId, c.RequiredCanFly, c.RequiredCanSwim)).ToList();
        return ValidateCore(nodes, edges);
    }

    public static List<string> Validate(
        IReadOnlyCollection<StoryPageCustom> validPages,
        IReadOnlyCollection<StoryPageChoiceCustom> choices)
    {
        var nodes = validPages.Select(p => new GraphPageNode(p.Id, p.PageNumber, p.RawText, p.BackgroundUrl, p.IsStartPage, p.IsEndingPage)).ToList();
        var edges = choices.Select(c => new GraphChoiceEdge(c.SourcePageId, c.TargetPageId, c.RequiredCanFly, c.RequiredCanSwim)).ToList();
        return ValidateCore(nodes, edges);
    }

    private static List<string> ValidateCore(
        IReadOnlyCollection<GraphPageNode> validPages,
        IReadOnlyCollection<GraphChoiceEdge> choices)
    {
        var errors = new List<string>();
        if (validPages.Count == 0)
        {
            errors.Add("Câu chuyện phải có ít nhất 1 trang truyện.");
            return errors;
        }

        var pageIds = validPages.Select(p => p.Id).ToHashSet();
        var validChoices = choices
            .Where(c => pageIds.Contains(c.SourcePageId) && pageIds.Contains(c.TargetPageId))
            .ToList();

        var startPages = validPages.Where(p => p.IsStartPage).ToList();
        if (startPages.Count == 0)
        {
            errors.Add("Câu chuyện phải có đúng 1 trang bắt đầu (IsStartPage = true).");
        }
        else if (startPages.Count > 1)
        {
            errors.Add($"Câu chuyện đang có {startPages.Count} trang bắt đầu. Chỉ được phép có đúng 1 trang bắt đầu.");
        }

        var endingPages = validPages.Where(p => p.IsEndingPage).ToList();
        if (endingPages.Count == 0)
        {
            errors.Add("Câu chuyện phải có ít nhất 1 trang kết thúc (IsEndingPage = true).");
        }

        var outgoingByPage = validChoices
            .GroupBy(c => c.SourcePageId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var incomingByPage = validChoices
            .GroupBy(c => c.TargetPageId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var page in validPages.OrderBy(p => p.PageNumber))
        {
            if (string.IsNullOrWhiteSpace(page.RawText) && string.IsNullOrWhiteSpace(page.BackgroundUrl))
            {
                errors.Add($"Trang {page.PageNumber} chưa có nội dung văn bản hoặc hình nền.");
            }

            outgoingByPage.TryGetValue(page.Id, out var outgoing);
            outgoing ??= new List<GraphChoiceEdge>();

            if (page.IsEndingPage)
            {
                if (outgoing.Count > 0)
                {
                    errors.Add($"Trang kết thúc (Trang {page.PageNumber}) không được có lựa chọn đi ra.");
                }
            }
            else
            {
                if (outgoing.Count == 0)
                {
                    errors.Add($"Trang {page.PageNumber} chưa phải trang kết thúc nhưng chưa có lựa chọn đi tiếp.");
                }
                else if (outgoing.All(c => c.RequiredCanFly || c.RequiredCanSwim))
                {
                    errors.Add($"Trang {page.PageNumber} cần có ít nhất 1 lựa chọn không yêu cầu bay/bơi để nhân vật thường không bị kẹt.");
                }
            }
        }

        if (startPages.Count == 1)
        {
            var reachableFromStart = new HashSet<Guid>();
            var queue = new Queue<Guid>();
            queue.Enqueue(startPages[0].Id);
            reachableFromStart.Add(startPages[0].Id);

            while (queue.Count > 0)
            {
                var currentId = queue.Dequeue();
                if (!outgoingByPage.TryGetValue(currentId, out var outgoing)) continue;

                foreach (var choice in outgoing)
                {
                    if (reachableFromStart.Add(choice.TargetPageId))
                    {
                        queue.Enqueue(choice.TargetPageId);
                    }
                }
            }

            foreach (var page in validPages.OrderBy(p => p.PageNumber))
            {
                if (!reachableFromStart.Contains(page.Id))
                {
                    errors.Add($"Trang {page.PageNumber} không thể đi tới từ trang bắt đầu (trang mồ côi).");
                }
            }
        }

        if (endingPages.Count > 0)
        {
            var canReachEnding = new HashSet<Guid>();
            var queue = new Queue<Guid>();
            foreach (var ending in endingPages)
            {
                if (canReachEnding.Add(ending.Id))
                {
                    queue.Enqueue(ending.Id);
                }
            }

            while (queue.Count > 0)
            {
                var currentId = queue.Dequeue();
                if (!incomingByPage.TryGetValue(currentId, out var incoming)) continue;

                foreach (var choice in incoming)
                {
                    if (canReachEnding.Add(choice.SourcePageId))
                    {
                        queue.Enqueue(choice.SourcePageId);
                    }
                }
            }

            foreach (var page in validPages.OrderBy(p => p.PageNumber))
            {
                if (!canReachEnding.Contains(page.Id))
                {
                    errors.Add($"Trang {page.PageNumber} không có đường đi tới trang kết thúc (nhánh cụt hoặc vòng lặp kín).");
                }
            }
        }

        return errors;
    }
}
