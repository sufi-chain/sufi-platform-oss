using System.IO.Compression;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.Settings;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.SufiOSS.Import;

[Authorize]
public class SufiOSSWorkspaceImportAppService : SufiApplicationService, ISufiOSSWorkspaceImportAppService
{
    private readonly IIdentityUserRepository _users;
    private readonly IdentityUserManager _userManager;
    private readonly ISettingRepository _settings;
    private readonly IGuidGenerator _guids;

    public SufiOSSWorkspaceImportAppService(
        IIdentityUserRepository users,
        IdentityUserManager userManager,
        ISettingRepository settings,
        IGuidGenerator guids)
    {
        _users = users;
        _userManager = userManager;
        _settings = settings;
        _guids = guids;
    }

    public virtual async Task ImportAsync(byte[] zipContent)
    {
        using var stream = new MemoryStream(zipContent);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var manifestEntry = zip.GetEntry("manifest.json")
            ?? throw new BusinessException("SufiOSS:InvalidExport");
        using (var reader = new StreamReader(manifestEntry.Open()))
        {
            using var doc = JsonDocument.Parse(await reader.ReadToEndAsync());
            if (doc.RootElement.GetProperty("format").GetString() != "sufi.oss.workspace.v1")
            {
                throw new BusinessException("SufiOSS:InvalidExport");
            }
        }

        await ImportUsersAsync(zip);
        await ImportSettingsAsync(zip);
    }

    private async Task ImportUsersAsync(ZipArchive zip)
    {
        var entry = zip.GetEntry("identity/users.json");
        if (entry is null)
        {
            return;
        }

        using var reader = new StreamReader(entry.Open());
        var rows = JsonSerializer.Deserialize<List<ImportedUser>>(await reader.ReadToEndAsync()) ?? [];
        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.UserName))
            {
                continue;
            }

            var existing = await _users.FindByNormalizedUserNameAsync(row.UserName.ToUpperInvariant());
            if (existing is not null)
            {
                continue;
            }

            var user = new IdentityUser(_guids.Create(), row.UserName, row.Email ?? $"{row.UserName}@import.local");
            user.Name = row.Name;
            user.Surname = row.Surname;
            var create = await _userManager.CreateAsync(user, "ChangeMe!1");
            if (!create.Succeeded)
            {
                throw new BusinessException("SufiOSS:UserImportFailed")
                    .WithData("UserName", row.UserName);
            }
        }
    }

    private async Task ImportSettingsAsync(ZipArchive zip)
    {
        var entry = zip.GetEntry("settings/settings.json");
        if (entry is null)
        {
            return;
        }

        using var reader = new StreamReader(entry.Open());
        var rows = JsonSerializer.Deserialize<List<ImportedSetting>>(await reader.ReadToEndAsync()) ?? [];
        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.Name))
            {
                continue;
            }

            await _settings.InsertAsync(new Setting(_guids.Create(), row.Name, row.Value ?? string.Empty, "G", null), autoSave: true);
        }
    }

    private sealed class ImportedUser
    {
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? Name { get; set; }
        public string? Surname { get; set; }
    }

    private sealed class ImportedSetting
    {
        public string? Name { get; set; }
        public string? Value { get; set; }
    }
}
