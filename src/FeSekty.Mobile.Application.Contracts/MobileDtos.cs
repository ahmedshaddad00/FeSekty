using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace FeSekty.Mobile;

// JSON names follow the Flutter app models as they are today:
// list/response models use camelCase (ABP default), driver models (RideModel, CarDetailsModel) use snake_case.

public class PingDto
{
    public string Status { get; set; } = "ok";
    public DateTime ServerTimeUtc { get; set; }
}

public class OkResponse
{
    public string Status { get; set; } = "ok";
}

// ---------- Auth ----------

public class MobileRegisterInput
{
    [Required, StringLength(64)]
    public string FirstName { get; set; } = default!;

    [Required, StringLength(64)]
    public string LastName { get; set; } = default!;

    /// <summary>Egyptian mobile number, 10 digits without +20 (as the app sends it).</summary>
    [Required, RegularExpression(@"^\d{10}$", ErrorMessage = "Phone must be 10 digits.")]
    public string Phone { get; set; } = default!;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = default!;

    [Required, StringLength(MobileConsts.MaxPasswordLength, MinimumLength = MobileConsts.MinPasswordLength)]
    public string Password { get; set; } = default!;
}

public class ForgotPasswordInput
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = default!;
}

public class VerifyResetCodeInput
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = default!;

    [Required, StringLength(MobileConsts.ResetCodeLength, MinimumLength = MobileConsts.ResetCodeLength)]
    public string Code { get; set; } = default!;
}

public class ResetPasswordInput : VerifyResetCodeInput
{
    [Required, StringLength(MobileConsts.MaxPasswordLength, MinimumLength = MobileConsts.MinPasswordLength)]
    public string NewPassword { get; set; } = default!;
}

public class MobileUserDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = default!;
    public string? Name { get; set; }
    public string? Surname { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public Guid? UniversityId { get; set; }
    public string? UniversityName { get; set; }
    public bool IsDriver { get; set; }

    /// <summary>none, pending, approved or rejected.</summary>
    public string DriverStatus { get; set; } = "none";

    public string[] Roles { get; set; } = Array.Empty<string>();
}

// ---------- Universities ----------

public class UniversityDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!;
    public string Code { get; set; } = default!;
}

public class UniversityListResponse
{
    public string Status { get; set; } = "ok";
    public List<UniversityDto> Universities { get; set; } = new();
}

// ---------- Rides (student side, camelCase like api/model/ride.dart) ----------

public class GetRidesInput
{
    public string? Origin { get; set; }
    public string? Destination { get; set; }
}

public class RideDto
{
    public Guid Id { get; set; }
    public string DriverName { get; set; } = default!;
    public string DriverInitials { get; set; } = default!;
    public double? Rating { get; set; }
    public int RidesCount { get; set; }
    public string? CarModel { get; set; }
    public string? CarColor { get; set; }
    public string? PlateNumber { get; set; }
    public string PickupPoint { get; set; } = default!;
    public string PickupTime { get; set; } = default!;
    public string TimeRange { get; set; } = default!;
    public string DropoffPoint { get; set; } = default!;
    public List<string> Days { get; set; } = new();
    public int SeatsLeft { get; set; }
    public string Currency { get; set; } = "EGP";
    public decimal YourShare { get; set; }
    public decimal TotalTripCost { get; set; }
    public int ParticipantsCount { get; set; }
    public string SharedByText { get; set; } = default!;
    public string CostNote { get; set; } = default!;

    /// <summary>Status of the caller's own join request (pending/accepted/rejected), or null.</summary>
    public string? MyRequestStatus { get; set; }
}

public class RidesResponse
{
    public string Status { get; set; } = "ok";
    public string? OriginArea { get; set; }
    public string? DestinationUniversity { get; set; }
    public List<RideDto> Rides { get; set; } = new();
}

// ---------- Rides (driver side, snake_case like data/models/ride_model.dart) ----------

public class LocationInput
{
    [JsonPropertyName("address"), StringLength(200)]
    public string? Address { get; set; }

    [JsonPropertyName("latitude"), Range(-90, 90)]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude"), Range(-180, 180)]
    public double Longitude { get; set; }
}

public class RideDayInput
{
    /// <summary>yyyy-MM-dd</summary>
    [JsonPropertyName("date"), Required]
    public string Date { get; set; } = default!;

    /// <summary>HH:mm (24 h)</summary>
    [JsonPropertyName("pickup_time"), Required]
    public string PickupTime { get; set; } = default!;
}

public class CreateRideInput
{
    [JsonPropertyName("pickup_point"), Required, StringLength(200, MinimumLength = 3)]
    public string PickupPoint { get; set; } = default!;

    [JsonPropertyName("destination"), Required, StringLength(200, MinimumLength = 3)]
    public string Destination { get; set; } = default!;

    [JsonPropertyName("seats"), Range(1, 8)]
    public int Seats { get; set; }

    [JsonPropertyName("days"), Required, MinLength(1), MaxLength(31)]
    public List<RideDayInput> Days { get; set; } = new();

    [JsonPropertyName("pickup_location")]
    public LocationInput? PickupLocation { get; set; }

    [JsonPropertyName("destination_location")]
    public LocationInput? DestinationLocation { get; set; }
}

public class RideCreatedDto
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = "ok";

    [JsonPropertyName("id")]
    public Guid Id { get; set; }
}

public class MyRideDto
{
    public Guid Id { get; set; }
    public string PickupPoint { get; set; } = default!;
    public string Destination { get; set; } = default!;
    public int Seats { get; set; }
    public int SeatsLeft { get; set; }
    public string Status { get; set; } = default!;
    public List<string> Days { get; set; } = new();
    public int PendingRequests { get; set; }
}

public class JoinRequestDto
{
    public Guid Id { get; set; }
    public Guid RideId { get; set; }
    public Guid RiderUserId { get; set; }
    public string? RiderName { get; set; }
    public string? RiderEmail { get; set; }
    public string Status { get; set; } = default!;
    public DateTime CreationTime { get; set; }
}

// ---------- Driver car setup (snake_case like data/models/car_details_model.dart) ----------

public class SaveCarDetailsInput
{
    [JsonPropertyName("car_model"), Required, StringLength(40, MinimumLength = 2)]
    public string CarModel { get; set; } = default!;

    [JsonPropertyName("license_file"), Required, StringLength(512)]
    public string LicenseFile { get; set; } = default!;

    [JsonPropertyName("car_photo_file"), Required, StringLength(512)]
    public string CarPhotoFile { get; set; } = default!;
}

public class CarDetailsDto
{
    [JsonPropertyName("car_model")]
    public string? CarModel { get; set; }

    [JsonPropertyName("license_file")]
    public string? LicenseFile { get; set; }

    [JsonPropertyName("car_photo_file")]
    public string? CarPhotoFile { get; set; }

    /// <summary>none, pending, approved or rejected.</summary>
    [JsonPropertyName("status")]
    public string Status { get; set; } = "none";

    [JsonPropertyName("reject_reason")]
    public string? RejectReason { get; set; }

    /// <summary>True once the car was submitted (pending or approved), like CarDetailsModel.isComplete.</summary>
    [JsonPropertyName("is_complete")]
    public bool IsComplete { get; set; }
}

// ---------- Files ----------

public class UploadedFileDto
{
    /// <summary>Reference to store in license_file / car_photo_file.</summary>
    public string Id { get; set; } = default!;
    public string Url { get; set; } = default!;
}
