using YARG.Career.Progression;

namespace YARG.Career.Menus
{
    /// <summary>The Settings tab: the career's own gig look (filled in later).</summary>
    public class SettingsMenu : CareerMenuBase
    {
        protected override CareerTab? Tab => CareerTab.Settings;

        protected override void BuildContent(string title)
        {
            GarageBackdrop.Create(transform, CareerTabs.Chapter(CareerTab.Settings));
        }

        protected override void OnShown()
        {
        }
    }
}
