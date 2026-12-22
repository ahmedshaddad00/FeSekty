using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Content;

namespace FeSekty.Mobile.Controllers;

[Area("mobile")]
[RemoteService(Name = MobileConsts.RemoteServiceName)]
[Authorize(AuthenticationSchemes = MobileConsts.AuthenticationScheme)]
[ActiveAccount]
public abstract class MobileControllerBase : AbpControllerBase
{
}

[Route(MobileConsts.RoutePrefix + "/system")]
public class SystemController : MobileControllerBase
{
    private readonly ISystemAppService _service;
    public SystemController(ISystemAppService service) => _service = service;

    [AllowAnonymous]
    [HttpGet("ping")]
    public Task<PingDto> PingAsync() => _service.GetPingAsync();
}

[Route(MobileConsts.RoutePrefix + "/auth")]
public class AuthController : MobileControllerBase
{
    private readonly IMobileAuthAppService _service;
    public AuthController(IMobileAuthAppService service) => _service = service;

    /// <summary>Sign-up with a university e-mail. Then sign in with POST /connect/token (grant_type=password).</summary>
    [AllowAnonymous]
    [HttpPost("register")]
    public Task<MobileUserDto> RegisterAsync([FromBody] MobileRegisterInput input) => _service.RegisterAsync(input);

    /// <summary>Sends a 5-digit code by e-mail. Always answers ok.</summary>
    [AllowAnonymous]
    [HttpPost("password/forgot")]
    public async Task<OkResponse> ForgotPasswordAsync([FromBody] ForgotPasswordInput input)
    {
        await _service.SendResetCodeAsync(input);
        return new OkResponse();
    }

    [AllowAnonymous]
    [HttpPost("password/verify-code")]
    public async Task<OkResponse> VerifyCodeAsync([FromBody] VerifyResetCodeInput input)
    {
        await _service.VerifyResetCodeAsync(input);
        return new OkResponse();
    }

    [AllowAnonymous]
    [HttpPost("password/reset")]
    public async Task<OkResponse> ResetPasswordAsync([FromBody] ResetPasswordInput input)
    {
        await _service.ResetPasswordAsync(input);
        return new OkResponse();
    }
}

[Route(MobileConsts.RoutePrefix + "/profile")]
public class ProfileController : MobileControllerBase
{
    private readonly IProfileAppService _service;
    public ProfileController(IProfileAppService service) => _service = service;

    [HttpGet("me")]
    public Task<MobileUserDto> GetMeAsync() => _service.GetMeAsync();
}

[Route(MobileConsts.RoutePrefix + "/universities")]
public class UniversitiesController : MobileControllerBase
{
    private readonly IUniversityAppService _service;
    public UniversitiesController(IUniversityAppService service) => _service = service;

    [AllowAnonymous]
    [HttpGet]
    public Task<UniversityListResponse> GetListAsync() => _service.GetListAsync();
}

[Route(MobileConsts.RoutePrefix + "/rides")]
public class RidesController : MobileControllerBase
{
    private readonly IRideAppService _service;
    public RidesController(IRideAppService service) => _service = service;

    /// <summary>Rides to the caller's university (or <c>destination</c>) with free seats on an upcoming day.</summary>
    [HttpGet]
    public Task<RidesResponse> GetListAsync([FromQuery] GetRidesInput input) => _service.GetListAsync(input);

    /// <summary>Publish a ride (approved drivers only).</summary>
    [HttpPost]
    public Task<RideCreatedDto> CreateAsync([FromBody] CreateRideInput input) => _service.CreateAsync(input);

    [HttpGet("mine")]
    public Task<List<MyRideDto>> GetMineAsync() => _service.GetMineAsync();

    [HttpPost("{rideId:guid}/join")]
    public Task<JoinRequestDto> JoinAsync(Guid rideId) => _service.JoinAsync(rideId);

    [HttpGet("{rideId:guid}/join-requests")]
    public Task<List<JoinRequestDto>> GetJoinRequestsAsync(Guid rideId) => _service.GetJoinRequestsAsync(rideId);
}

[Route(MobileConsts.RoutePrefix + "/join-requests")]
public class JoinRequestsController : MobileControllerBase
{
    private readonly IRideAppService _service;
    public JoinRequestsController(IRideAppService service) => _service = service;

    [HttpPost("{requestId:guid}/accept")]
    public Task<JoinRequestDto> AcceptAsync(Guid requestId) => _service.AcceptJoinRequestAsync(requestId);

    [HttpPost("{requestId:guid}/reject")]
    public Task<JoinRequestDto> RejectAsync(Guid requestId) => _service.RejectJoinRequestAsync(requestId);
}

[Route(MobileConsts.RoutePrefix + "/driver")]
public class DriverController : MobileControllerBase
{
    private readonly IDriverCarAppService _service;
    public DriverController(IDriverCarAppService service) => _service = service;

    [HttpGet("car")]
    public Task<CarDetailsDto> GetCarAsync() => _service.GetAsync();

    [HttpPost("car")]
    public Task<CarDetailsDto> SaveCarAsync([FromBody] SaveCarDetailsInput input) => _service.SaveAsync(input);
}

[Route(MobileConsts.RoutePrefix + "/files")]
public class FilesController : MobileControllerBase
{
    private readonly IMobileFileAppService _service;
    public FilesController(IMobileFileAppService service) => _service = service;

    /// <summary>Multipart upload, form field "file". Images or PDF, up to 5 MB.</summary>
    [HttpPost]
    [RequestSizeLimit(MobileConsts.MaxUploadBytes + 64 * 1024)]
    public Task<UploadedFileDto> UploadAsync(IRemoteStreamContent file) => _service.UploadAsync(file);

    /// <summary>Owner or dashboard reviewers only. Returns the file itself (object result, so ABP maps errors to 403/404 JSON).</summary>
    [HttpGet("{id}")]
    public Task<IRemoteStreamContent> GetAsync(string id) => _service.GetAsync(id);
}
