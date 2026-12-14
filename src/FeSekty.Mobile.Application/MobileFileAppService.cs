using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Content;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Users;

namespace FeSekty.Mobile;

/// <summary>
/// Stores driver documents (license, car photo) on disk. A file id is "{ownerId}_{random}.{ext}", so the
/// owner can be checked without a table. Admins who review driver applications may read every file.
/// </summary>
[Authorize]
public class MobileFileAppService : MobileAppService, IMobileFileAppService
{
    private const string ReviewPermission = "FeSekty.DriverApplications";

    private static readonly Dictionary<string, string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
        ["image/heic"] = ".heic",
        ["application/pdf"] = ".pdf"
    };

    private static readonly Dictionary<string, string> ExtensionTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".heic"] = "image/heic",
        [".pdf"] = "application/pdf"
    };

    private static readonly Regex IdPattern = new(@"^(?<owner>[0-9a-f]{32})_[0-9a-f]{32}\.(jpg|png|webp|heic|pdf)$", RegexOptions.Compiled);

    private readonly IHostEnvironment _environment;
    private readonly IConfiguration _configuration;

    public MobileFileAppService(IHostEnvironment environment, IConfiguration configuration)
    {
        _environment = environment;
        _configuration = configuration;
    }

    private string Folder
    {
        get
        {
            var path = _configuration["Mobile:Uploads:Path"] ?? Path.Combine("App_Data", "mobile-uploads");
            return Path.IsPathRooted(path) ? path : Path.Combine(_environment.ContentRootPath, path);
        }
    }

    public async Task<UploadedFileDto> UploadAsync(IRemoteStreamContent file)
    {
        if (file == null)
        {
            throw new UserFriendlyException("Choose a file to upload.");
        }

        // The app may send a generic content type, so fall back to the file extension.
        var extension = AllowedTypes.GetValueOrDefault(file.ContentType ?? string.Empty);
        if (extension == null)
        {
            var fromName = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
            extension = ExtensionTypes.ContainsKey(fromName) ? (fromName == ".jpeg" ? ".jpg" : fromName) : null;
        }
        if (extension == null)
        {
            throw new UserFriendlyException("Only JPG, PNG, WEBP, HEIC images or PDF files are allowed.");
        }

        Directory.CreateDirectory(Folder);
        var id = $"{CurrentUser.GetId():N}_{GuidGenerator.Create():N}{extension}";
        var target = Path.Combine(Folder, id);

        await using (var source = file.GetStream())
        await using (var output = File.Create(target))
        {
            var buffer = new byte[81920];
            long total = 0;
            int read;
            while ((read = await source.ReadAsync(buffer)) > 0)
            {
                total += read;
                if (total > MobileConsts.MaxUploadBytes)
                {
                    output.Close();
                    File.Delete(target);
                    throw new UserFriendlyException($"The file is larger than {MobileConsts.MaxUploadBytes / 1024 / 1024} MB.");
                }
                await output.WriteAsync(buffer.AsMemory(0, read));
            }
        }

        return new UploadedFileDto { Id = id, Url = $"/{MobileConsts.RoutePrefix}/files/{id}" };
    }

    public async Task<IRemoteStreamContent> GetAsync(string id)
    {
        var match = IdPattern.Match(id ?? string.Empty);
        var path = match.Success ? Path.Combine(Folder, id!) : null;
        if (path == null || !File.Exists(path))
        {
            throw new EntityNotFoundException("File not found.");
        }

        var isOwner = match.Groups["owner"].Value == CurrentUser.GetId().ToString("N");
        if (!isOwner && !await AuthorizationService.IsGrantedAsync(ReviewPermission))
        {
            throw new AbpAuthorizationException("You cannot open this file.");
        }

        return new RemoteStreamContent(File.OpenRead(path), id, ExtensionTypes[Path.GetExtension(path)]);
    }

    /// <summary>True when <paramref name="id"/> is a file the current user uploaded and it still exists.</summary>
    public bool IsOwnFile(string id)
    {
        var match = IdPattern.Match(id ?? string.Empty);
        return match.Success
               && match.Groups["owner"].Value == CurrentUser.GetId().ToString("N")
               && File.Exists(Path.Combine(Folder, id!));
    }
}
