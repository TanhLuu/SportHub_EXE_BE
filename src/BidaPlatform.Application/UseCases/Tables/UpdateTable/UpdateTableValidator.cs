using BidaPlatform.Application.Common.Validation;
using BidaPlatform.Domain.Enums;
using FluentValidation;

namespace BidaPlatform.Application.UseCases.Tables.UpdateTable;

public class UpdateTableValidator : AbstractValidator<UpdateTableCommand>
{
    public UpdateTableValidator()
    {
        RuleFor(x => x.Request.Name)
            .MaximumLength(100).WithMessage("Tên bàn tối đa 100 ký tự");

        RuleFor(x => x.Request.Type)
            .IsEnumName(typeof(BilliardTableType), caseSensitive: false)
            .When(x => !string.IsNullOrWhiteSpace(x.Request.Type))
            .WithMessage("Loại bàn phải là Standard, VIP hoặc Premium");

        RuleFor(x => x.Request.PricePerHour)
            .GreaterThan(0).WithMessage("Giá mỗi giờ phải lớn hơn 0");

        RuleFor(x => x.Request.DeviceIpAddress)
            .Must(LanAddress.IsValid).WithMessage(LanAddress.ErrorMessage)
            .When(x => !string.IsNullOrWhiteSpace(x.Request.DeviceIpAddress));
    }
}
