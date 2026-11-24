using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace ReSpec
{
    /// <summary>
    /// Data source of the small floating "ReSpec" button that is layered on top of the
    /// character developer screen.
    /// </summary>
    public class ReSpecPanelVM : ViewModel
    {
        private readonly ScreenBase _screen;
        private string _buttonText;

        public ReSpecPanelVM(ScreenBase screen)
        {
            _screen = screen;
            RefreshValues();
        }

        [DataSourceProperty]
        public string ButtonText
        {
            get => _buttonText;
            set
            {
                if (value == _buttonText)
                {
                    return;
                }

                _buttonText = value;
                OnPropertyChangedWithValue(value, "ButtonText");
            }
        }

        public override void RefreshValues()
        {
            base.RefreshValues();
            ButtonText = Localization.ButtonText;
        }

        /// <summary>Bound from the prefab (Command.Click="ExecuteOpenRespec").</summary>
        public void ExecuteOpenRespec()
        {
            RespecPanel.OpenInquiry(_screen);
        }
    }
}
