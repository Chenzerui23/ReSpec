using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace AutoEquip
{
    /// <summary>Data source of the "Auto-Equip" button on the inventory screen.</summary>
    public class AutoEquipPanelVM : ViewModel
    {
        private readonly ScreenBase _screen;
        private string _buttonText;

        public AutoEquipPanelVM(ScreenBase screen)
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

        public void ExecuteUpgrade()
        {
            InventoryPanel.Run(_screen);
        }
    }
}
