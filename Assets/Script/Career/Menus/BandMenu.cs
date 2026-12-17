using YARG.Career.Progression;

namespace YARG.Career.Menus
{
    /// <summary>The Band tab: the band and the manager's messages (filled in later).</summary>
    public class BandMenu : CareerMenuBase
    {
        protected override CareerTab? Tab => CareerTab.Band;

        protected override void BuildContent(string title)
        {
            GarageBackdrop.Create(transform, CareerTabs.Chapter(CareerTab.Band));
        }

        protected override void OnShown()
        {
        }
    }
}
