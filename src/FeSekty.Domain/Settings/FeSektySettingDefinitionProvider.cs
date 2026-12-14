using Volo.Abp.Settings;

namespace FeSekty.Settings;

public class FeSektySettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        context.Add(
            new SettingDefinition(FeSektySettings.Admin.IsActive, "false", isVisibleToClients: true),
            new SettingDefinition(FeSektySettings.Admin.EmailNotifications, "true", isVisibleToClients: true),
            new SettingDefinition(FeSektySettings.Admin.NewDriverAlerts, "true", isVisibleToClients: true),
            new SettingDefinition(FeSektySettings.Admin.ComplaintAlerts, "true", isVisibleToClients: true),
            new SettingDefinition(FeSektySettings.Admin.WeeklyReport, "false", isVisibleToClients: true));
    }
}
