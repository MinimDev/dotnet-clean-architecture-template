using System.Globalization;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Models;
using CleanArchitecture.Domain.Entities;
using Mediator;

namespace CleanArchitecture.Application.Features.AppSettings.Commands.UpdateAppSetting;

/// <summary>
/// Command untuk memperbarui nilai konfigurasi AppSetting
/// </summary>
public record UpdateAppSettingCommand(string Key, string Value) : IRequest<Result>;

/// <summary>
/// Handler untuk UpdateAppSettingCommand (menggunakan IUnitOfWork sesuai konvensi CQRS Write-Side).
/// </summary>
public class UpdateAppSettingCommandHandler : IRequestHandler<UpdateAppSettingCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;

    public UpdateAppSettingCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async ValueTask<Result> Handle(UpdateAppSettingCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var repository = _unitOfWork.Repository<AppSetting>();
            var matches = await repository.FindAsync(s => s.Key == request.Key, cancellationToken);
            var setting = matches.FirstOrDefault();

            if (setting == null)
            {
                return Result.Failure($"Setting with key '{request.Key}' was not found.");
            }

            if (setting.IsReadOnly)
            {
                return Result.Failure($"Setting '{request.Key}' is read-only and cannot be modified.");
            }

            // Validasi format sesuai DataType
            switch (setting.DataType.ToLowerInvariant())
            {
                case "boolean":
                    if (!bool.TryParse(request.Value, out _))
                    {
                        return Result.Failure($"Invalid boolean value '{request.Value}' for setting '{request.Key}'. Expected 'true' or 'false'.");
                    }
                    break;

                case "number":
                    if (!decimal.TryParse(request.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
                    {
                        return Result.Failure($"Invalid numeric value '{request.Value}' for setting '{request.Key}'.");
                    }
                    break;
            }

            setting.UpdateValue(request.Value);
            repository.Update(setting);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}
