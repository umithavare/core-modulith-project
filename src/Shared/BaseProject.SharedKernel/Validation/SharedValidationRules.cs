using System.Text.RegularExpressions;
using FluentValidation;

namespace BaseProject.SharedKernel.Validation;

public static partial class SharedValidationRules
{
    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Invalid email format.")
            .MaximumLength(320).WithMessage("Email must not exceed 320 characters.");
    }

    public static IRuleBuilderOptions<T, string?> OptionalEmail<T>(this IRuleBuilder<T, string?> ruleBuilder)
    {
        return ruleBuilder
            .EmailAddress().WithMessage("Invalid email format.")
            .MaximumLength(320).WithMessage("Email must not exceed 320 characters.");
    }

    public static IRuleBuilderOptions<T, string> ValidGuid<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage("Value is required.")
            .Must(value => Guid.TryParse(value, out _)).WithMessage("Invalid GUID format.");
    }

    public static IRuleBuilderOptions<T, string> SafeString<T>(
        this IRuleBuilder<T, string> ruleBuilder, int maxLength = 500)
    {
        return ruleBuilder
            .MaximumLength(maxLength).WithMessage($"Must not exceed {maxLength} characters.")
            .Must(value => !ContainsDangerousContent(value))
            .WithMessage("Input contains potentially dangerous content.");
    }

    public static IRuleBuilderOptions<T, string> ValidPhoneNumber<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage("Phone number is required.")
            .Matches(PhoneRegex()).WithMessage("Invalid phone number format. Use international format: +905551234567");
    }

    public static IRuleBuilderOptions<T, string> ValidUrl<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage("URL is required.")
            .Must(value => Uri.TryCreate(value, UriKind.Absolute, out var uri)
                           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .WithMessage("Invalid URL format. Must start with http:// or https://");
    }

    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
            .MaximumLength(128).WithMessage("Password must not exceed 128 characters.")
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one special character.");
    }

    public static IRuleBuilderOptions<T, int> ValidPage<T>(this IRuleBuilder<T, int> ruleBuilder)
    {
        return ruleBuilder
            .GreaterThanOrEqualTo(1).WithMessage("Page must be at least 1.");
    }

    public static IRuleBuilderOptions<T, int> ValidPageSize<T>(
        this IRuleBuilder<T, int> ruleBuilder, int maxPageSize = 100)
    {
        return ruleBuilder
            .InclusiveBetween(1, maxPageSize)
            .WithMessage($"Page size must be between 1 and {maxPageSize}.");
    }

    private static bool ContainsDangerousContent(string? value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        return DangerousContentRegex().IsMatch(value);
    }

    [GeneratedRegex(@"<script|javascript:|on\w+\s*=|<iframe|<object|<embed", RegexOptions.IgnoreCase)]
    private static partial Regex DangerousContentRegex();

    [GeneratedRegex(@"^\+?[1-9]\d{6,14}$")]
    private static partial Regex PhoneRegex();
}
