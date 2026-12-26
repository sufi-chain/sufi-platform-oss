using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.FileManager.Storage;
using SufiChain.SufiPlatform.Localization.Settings;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiOSS.Setup;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiOSS;

public class SufiOSSShopDefaultsSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly ISettingManager _settingManager;
    private readonly ISettingProvider _settingProvider;
    private readonly IFileStructureRepository _fileStructureRepository;

    public SufiOSSShopDefaultsSeedContributor(
        ISettingManager settingManager,
        ISettingProvider settingProvider,
        IFileStructureRepository fileStructureRepository)
    {
        _settingManager = settingManager;
        _settingProvider = settingProvider;
        _fileStructureRepository = fileStructureRepository;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        var setup = SufiOSSSetupStore.Load();
        var culture = SufiOSSCulture.Normalize(setup?.Culture);
        await _settingManager.SetGlobalAsync(LocalizationSettingNames.DefaultCulture, culture);
        await _settingManager.SetGlobalAsync(SufiLocalizationSettingNames.DefaultLanguage, culture);

        var filesPath = ResolveFilesPath(setup);
        Directory.CreateDirectory(filesPath);
        var currentProvider = await _settingProvider.GetOrNullAsync(FileManagerStorageSettingNames.DefaultProvider);
        if (string.IsNullOrWhiteSpace(currentProvider)
            || string.Equals(currentProvider, "Database", StringComparison.OrdinalIgnoreCase))
        {
            await _settingManager.SetGlobalAsync(FileManagerStorageSettingNames.DefaultProvider, "FileSystem");
            await _settingManager.SetGlobalAsync(FileManagerStorageSettingNames.FileSystem.BasePath, filesPath);
        }

        var structures = await _fileStructureRepository.GetListAsync();
        foreach (var structure in structures)
        {
            if (!string.IsNullOrWhiteSpace(structure.StorageProvider)
                && !string.Equals(structure.StorageProvider, "Database", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            structure.SetStorage("FileSystem", structure.IsPublicAccess, structure.BaseUrl);
            await _fileStructureRepository.UpdateAsync(structure, autoSave: true);
        }
    }

    public static string ResolveFilesPath(SufiOSSSetupDocument? setup)
    {
        if (!string.IsNullOrWhiteSpace(setup?.FilesPath) && Path.IsPathRooted(setup.FilesPath.Trim()))
        {
            return Path.GetFullPath(setup.FilesPath.Trim());
        }

        var dataDirectory = Environment.GetEnvironmentVariable("SUFIOSS_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(dataDirectory))
        {
            return Path.GetFullPath(Path.Combine(dataDirectory, "files"));
        }

        return Path.GetFullPath("files");
    }
}
