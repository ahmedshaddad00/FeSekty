using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;

namespace FeSekty.Mobile;

public interface ISystemAppService : IApplicationService
{
    Task<PingDto> GetPingAsync();
}

/// <summary>Sign-up and password reset. Sign-in itself is POST /connect/token.</summary>
public interface IMobileAuthAppService : IApplicationService
{
    Task<MobileUserDto> RegisterAsync(MobileRegisterInput input);
    Task SendResetCodeAsync(ForgotPasswordInput input);
    Task VerifyResetCodeAsync(VerifyResetCodeInput input);
    Task ResetPasswordAsync(ResetPasswordInput input);
}

public interface IProfileAppService : IApplicationService
{
    Task<MobileUserDto> GetMeAsync();
}

public interface IUniversityAppService : IApplicationService
{
    Task<UniversityListResponse> GetListAsync();
}

public interface IRideAppService : IApplicationService
{
    Task<RidesResponse> GetListAsync(GetRidesInput input);
    Task<RideCreatedDto> CreateAsync(CreateRideInput input);
    Task<List<MyRideDto>> GetMineAsync();
    Task<JoinRequestDto> JoinAsync(Guid rideId);
    Task<List<JoinRequestDto>> GetJoinRequestsAsync(Guid rideId);
    Task<JoinRequestDto> AcceptJoinRequestAsync(Guid requestId);
    Task<JoinRequestDto> RejectJoinRequestAsync(Guid requestId);
}

public interface IDriverCarAppService : IApplicationService
{
    Task<CarDetailsDto> GetAsync();
    Task<CarDetailsDto> SaveAsync(SaveCarDetailsInput input);
}

public interface IMobileFileAppService : IApplicationService
{
    Task<UploadedFileDto> UploadAsync(IRemoteStreamContent file);
    Task<IRemoteStreamContent> GetAsync(string id);
}
