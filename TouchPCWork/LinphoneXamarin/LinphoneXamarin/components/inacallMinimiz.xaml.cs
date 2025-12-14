using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Xamarin.Forms;
using Xamarin.Forms.Xaml;

namespace LinphoneXamarin.components
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class inacallMinimiz : ContentPage
    {
        public inacallMinimiz()
        {
            InitializeComponent();
        }
        private void minimize_Clicked(object sender, EventArgs e)
        {
            ((App)App.Current).goToRootPage();
        }

       
    }
}