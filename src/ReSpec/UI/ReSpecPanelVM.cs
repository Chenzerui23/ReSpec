using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace ReSpec
{
    /// <summary>
    /// Data source of the small panel shown on the character developer screen:
    /// a re-spec button and a rename button.
    /// </summary>
    public class ReSpecPanelVM : ViewModel
    {
        private readonly ScreenBase _screen;
        private string _buttonText;
        private string _renameText;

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

        [DataSourceProperty]
        public string RenameText
        {
            get => _renameText;
            set
            {
                if (value == _renameText)
                {
                    return;
                }

                _renameText = value;
                OnPropertyChangedWithValue(value, "RenameText");
            }
        }

        public override void RefreshValues()
        {
            base.RefreshValues();
            ButtonText = Localization.ButtonText;
            RenameText = Localization.RenameButtonText;
        }

        /// <summary>Bound from the prefab (Command.Click="ExecuteOpenRespec").</summary>
        public void ExecuteOpenRespec()
        {
            RespecPanel.OpenInquiry(_screen);
        }

        /// <summary>Bound from the prefab (Command.Click="ExecuteRenameCharacter").</summary>
        public void ExecuteRenameCharacter()
        {
            RespecPanel.OpenRenameDialog(_screen);
        }
    }
}
