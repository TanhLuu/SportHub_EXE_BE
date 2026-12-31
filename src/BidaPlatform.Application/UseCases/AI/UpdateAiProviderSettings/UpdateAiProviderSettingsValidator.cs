using FluentValidation;

namespace BidaPlatform.Application.UseCases.AI.UpdateAiProviderSettings;

public class UpdateAiProviderSettingsValidator : AbstractValidator<UpdateAiProviderSettingsCommand>
{
    public UpdateAiProviderSettingsValidator()
    {
        // The API key is sent to this address.
        RuleFor(x => x.Request.BaseUrl)
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps)
            .WithMessage("Base URL phải là địa chỉ https hợp lệ")
            .When(x => !string.IsNullOrWhiteSpace(x.Request.BaseUrl));
    }
}
