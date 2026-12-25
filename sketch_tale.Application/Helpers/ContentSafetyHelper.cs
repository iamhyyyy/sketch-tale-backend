using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Enums;
using System.Text;

namespace sketch_tale.Application.Helpers;

/// <summary>
/// Kiểm tra văn bản của Content Manager có chứa từ khóa bị hạn chế (RestrictedKeywords đang Active) hay không.
/// </summary>
public static class ContentSafetyHelper
{
    public static async Task EnsureNoRestrictedKeywordsAsync(
        IUnitOfWork unitOfWork,
        params (string FieldLabel, string? Value)[] fields)
    {
        var nonEmptyFields = fields
            .Where(f => !string.IsNullOrWhiteSpace(f.Value))
            .ToList();

        if (nonEmptyFields.Count == 0)
            return;

        var repo = unitOfWork.RestrictedKeywordRepository;
        if (repo == null)
            return;

        var keywords = await repo.GetAllAsync();
        if (keywords == null)
            return;

        var activeKeywords = keywords
            .Where(k => k.Status == CommonStatus.Active && !string.IsNullOrWhiteSpace(k.Keyword))
            .Select(k => new
            {
                Original = k.Keyword.Trim(),
                Normalized = k.Keyword.Normalize(NormalizationForm.FormC).Trim()
            })
            .ToList();

        if (activeKeywords.Count == 0)
            return;

        foreach (var (fieldLabel, value) in nonEmptyFields)
        {
            var normalizedValue = value!.Normalize(NormalizationForm.FormC).Trim();
            var matched = activeKeywords.FirstOrDefault(k =>
                normalizedValue.Contains(k.Normalized, StringComparison.OrdinalIgnoreCase));

            if (matched != null)
            {
                throw new ArgumentException(
                    $"Nội dung '{fieldLabel}' có chứa từ khóa hạn chế không phù hợp với trẻ em: '{matched.Original}'.");
            }
        }
    }
}
