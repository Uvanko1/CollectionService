using System.ComponentModel.DataAnnotations;
using CollectionService.Models.Enums;

namespace CollectionService.DTOs;

public class CreateCollectionDto : IValidatableObject
{
    [StringLength(100, MinimumLength = 1)]
    [Required]
    public string Name { get; set; } = string.Empty;
    [StringLength(1000)]
    public string? Description { get; set; }
    public VisibleType Visibility { get; set; } = VisibleType.Private;
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name) ||
            Name.Trim().Length > 100)
        {
            yield return new ValidationResult(
                "Название должно содержать от 1 до 100 символов",
                [nameof(Name)]
            );
        }
        if (Description is not null &&
            Description.Trim().Length > 1000)
        {
            yield return new ValidationResult(
                "Описание не должно превышать 1000 символов",
                [nameof(Description)]
            );
        }

        if (!Enum.IsDefined(typeof(VisibleType), Visibility))
        {
            yield return new ValidationResult(
                "Недопустимое значение видимости",
                [nameof(Visibility)]
            );
        }
    }
}
