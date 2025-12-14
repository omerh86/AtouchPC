using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xamarin.CommunityToolkit.UI.Views;
using Xamarin.Forms;
using Xamarin.Forms.Internals;
using Xamarin.Forms.Xaml;
using static LinphoneXamarin.Util.MySendRequestHelper;

namespace LinphoneXamarin.components.userControllers
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class PickerModal : Popup
    {
        public PickerModal(IEnumerable<UserWhatsAppTemplate> options, Action<UserWhatsAppTemplate> onItemSelected, Size size)
        {
            InitializeComponent();
            OptionsCollectionView.ItemsSource = options;
            this.Size = size;
            foreach (var i in options)
                addLog("item" + i.description);

            OptionsCollectionView.SelectionChanged += (s, e) =>
            {
                if (e.CurrentSelection.Count > 0)
                {
                    UserWhatsAppTemplate selectedOption = e.CurrentSelection[0] as UserWhatsAppTemplate;
                    onItemSelected(selectedOption);
                    this.Dismiss(null);
                }
            };
        }

        private void addLog(string message)
        {
            MyFileSystem.Instance.writeDebug(message, "PickerModal");
        }

    }
}