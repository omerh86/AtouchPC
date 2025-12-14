using LinphoneXamarin.components.userControllers;
using LinphoneXamarin.Entities;
using LinphoneXamarin.EsfUtil;
using LinphoneXamarin.Services;
using LinphoneXamarin.Util;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xamarin.Forms;
using Xamarin.Forms.Xaml;
#if __IOS__
using UIKit;
#endif

namespace LinphoneXamarin.components
{
    [XamlCompilation(XamlCompilationOptions.Compile)]
    public partial class speedDialPage : ContentPage, SpeedDialListener
    {

        double[] rows;
        double[] cols;
        int cellWidth;
        int cellHeight;
        int overlaycellPos = 0;
        private DialSpeedService dialSpeedService;
        public List<SpeedDial> SpeedDials { set; get; }
        UrlActionsComponent urlActionsComponent;
        public speedDialPage()
        {
            InitializeComponent();
            this.BindingContext = this;
            dialSpeedService = DialSpeedService.Instance;
            rows = new double[dialSpeedService.SPEED_DIALS_ROWS];
            cols = new double[dialSpeedService.SPEED_DIALS_ROWS];
            SpeedDials = dialSpeedService.SpeedDials;
            urlActionsComponent = new UrlActionsComponent();
            urlActionsComponent.ActionsComponentTappedCommand = new Command<UrlAction>(onUrlActionSelected);

#if ANDROID
            cellWidth = Plugin.CurrentActivity.CrossCurrentActivity.Current.Activity.WindowManager.DefaultDisplay.Width / cols.Length;
            cellHeight = (Plugin.CurrentActivity.CrossCurrentActivity.Current.Activity.WindowManager.DefaultDisplay.Height) / rows.Length;
#else
            cellHeight = (int)speedDialGrid.Height / cols.Length;
            cellWidth = (int)speedDialGrid.Width / rows.Length;
#endif

            for (var i = 0; i < cols.Length; i++)
            {
                cols[i] = (i + 1) * cellWidth * 0.9;
                rows[i] = (i + 1) * cellHeight * 0.75;
                addLog("col: " + rows[i] + ",row: " + rows[i]);
            }

#if __IOS__
            abslayout.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() =>
                {
                    foreach (var i in speedDialGrid.Children)
                    {
                        try
                        {
                            var sdv = i as speedDialView;
                            sdv.Edit = false;
                        }
                        catch (Exception e)
                        {

                        }

                    }
                }),
                NumberOfTapsRequired = 2
            });
#else
            abslayout.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() =>
                {
                    foreach (var i in speedDialGrid.Children)
                    {
                        try
                        {
                            var sdv = i as speedDialView;
                            sdv.Edit = false;
                        }
                        catch (Exception e)
                        {

                        }

                    }
                })
            });
#endif
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            SpeedDials = dialSpeedService.SpeedDials;
            populateGrid();
            dialSpeedService.speedDialListeners2 = this;
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            dialSpeedService.speedDialListeners2 = null;
        }

        public void onlayoutTapped(object sender, EventArgs e)
        {
            abslayout.Children.Remove(urlActionsComponent);
        }

        private void populateGrid()
        {
            addLog("populateGrid()");
            abslayout.Children.Remove(urlActionsComponent);
            speedDialGrid.Children.Clear();
            if (SpeedDials.Count == 0)
            {
                addActionsContainer.IsVisible = true;
            }
            else
            {
                addActionsContainer.IsVisible = false;
                var row = 0;
                var numberOfCells = rows.Length * cols.Length;
                for (var i = 0; i < numberOfCells; i++)
                {
                    if (i != 0 && i % cols.Length == 0)
                    {
                        row++;
                    }
#if WINDOWS_UWP
                    var cell = new speedDialView(i, SpeedDialType.None, FeatureButtonStatus.None, "", false, null, null, null, null);
                    cell.DragMode = DragMode.None;
#else
                    var cell = new BoxView();

#endif
                    if (Application.Current.RequestedTheme == OSAppTheme.Dark)
                        cell.BackgroundColor = Color.FromHex("#27262c");
                    else
                        cell.BackgroundColor = Color.White;

                    if (row == 0)
                    {
                        cell.Margin = new Thickness(0, 0, 0, 15);

                    }

                    speedDialGrid.Children.Add(cell, i % cols.Length, row);
                }

                foreach (var i in SpeedDials)
                {
                    var speeDialView = new speedDialView(i.position, i.Type, i.Status, i.Label, false, new Command<DragObj>(onDragEnd), new Command<int>(onShortPressed), new Command<int>(onEditPressed), new Command<DragObj>(onDragInProgress));
                    speeDialView.VerticalOptions = LayoutOptions.FillAndExpand;
                    speedDialGrid.Children.Add(speeDialView, i.position % cols.Length, (int)Math.Floor((double)i.position / rows.Length));
                }
            }
        }

        private int getColNumber(double x)
        {
            for (var i = 0; i < cols.Length; i++)
            {
                if (cols[i] > x)
                {
                    return i;
                }
            }
            return -2;
        }

        private int getRowNumber(double y)
        {
            for (var i = 0; i < rows.Length; i++)
            {
                if (rows[i] > y)
                {
                    return i;
                }
            }
            return -2;
        }

        void onDragEnd(DragObj dragObj)
        {
            addLog("onLongPressed");
#if WINDOWS_UWP
            var newSpeedDial = SpeedDials.Find(i => i.position == dragObj.coords[0]);
            var existSpeedDial = SpeedDials.Find(i => i.position == dragObj.coords[1]);
            if (newSpeedDial != null)
                newSpeedDial.position = (int)dragObj.coords[1];
            if (existSpeedDial != null)
                existSpeedDial.position = (int)dragObj.coords[0];
            dialSpeedService.uploadGrid();
#else

            //addLog("x: " + dragObj.coords[0]);
            //addLog("y: " + dragObj.coords[1]);
            var col = getColNumber(dragObj.coords[0]);
            var row = getRowNumber(dragObj.coords[1]);
            //addLog("col: " + col);
            //addLog("row: " + row);
            var pos = col + row * rows.Length;
            //addLog("pos: " + pos);
            if (pos > -1)
            {
                SpeedDial existSpeedDial = null;
                SpeedDial newSpeedDial = null;
                foreach (var i in SpeedDials)
                {
                    if (i.position == dragObj.position)
                    {
                        newSpeedDial = i;
                    }
                    if (i.position.Equals(pos))
                    {
                        existSpeedDial = i;
                    }
                }

                if (newSpeedDial != null)
                {
                    if (existSpeedDial != null)
                    {
                        if (newSpeedDial.Equals(existSpeedDial))
                        {
                            speedDialGrid.Children[overlaycellPos].BackgroundColor = Color.White;
                        }
                        else
                        {
                            existSpeedDial.position = newSpeedDial.position;
                            newSpeedDial.position = pos;
                            dialSpeedService.uploadGrid();
                        }
                    }
                    else
                    {
                        newSpeedDial.position = pos;
                        dialSpeedService.uploadGrid();

                    }
                }
            }
#endif
        }

        void onShortPressed(int pos)
        {
            addLog("onShortPressed: " + pos);
            var speedDial = SpeedDials.Find(i => i.position == pos);
            if (speedDial != null)
            {
                if (speedDial.Type == SpeedDialType.Url)
                {
                    var b = AeonixInfoService.Instance.getPersonalCollabLink(new CollaborationHandler(new Command<SpeedDial>(urlActionTapped), speedDial));
                }
                else
                    speedDial.onSpeedActionPressed();
            }
        }

        void onEditPressed(int pos)
        {
            addLog("onEditSpeedDialClicked: " + pos);
            onEditSpeedDialClicked(pos);
        }

        void onDragInProgress(DragObj dragObj)
        {
            try
            {
                var col = getColNumber(dragObj.coords[0]);
                var row = getRowNumber(dragObj.coords[1]);
                var pos = col + row * rows.Length;
                if (pos > -1)
                {
                    if (Application.Current.RequestedTheme == OSAppTheme.Dark)
                        speedDialGrid.Children[overlaycellPos].BackgroundColor = Color.FromHex("#27262c");
                    else
                        speedDialGrid.Children[overlaycellPos].BackgroundColor = Color.White;

                    speedDialGrid.Children[pos].BackgroundColor = Color.FromHex("#F3E5AB");
                    overlaycellPos = pos;
                }
            }
            catch (Exception e)
            {
                addLog(e.ToString());
            }
        }

        public void onAddSpeedDialClicked(object sender, EventArgs e)
        {
            var page = (Page)new speedDialEditorPage();
            Navigation.PushAsync(page, false);
        }

        public void onEditSpeedDialClicked(int pos)
        {
            foreach (var i in SpeedDials)
            {
                if (i.position == pos)
                {
                    var page = (Page)new speedDialEditorPage(i);
                    Navigation.PushAsync(page, false);
                    return;
                }
            }

        }

        void urlActionTapped(SpeedDial speedDial)
        {
            addLog("urlActionTapped");
            if (abslayout.Children.Contains(urlActionsComponent))
            {
                abslayout.Children.Remove(urlActionsComponent);
            }
            else
            {
                DialSpeedService dialSpeedService = DialSpeedService.Instance;
                int colNumber = (speedDial.position % dialSpeedService.SPEED_DIALS_COLUMS) + 1;
                double xx = Convert.ToDouble(colNumber) / dialSpeedService.SPEED_DIALS_COLUMS;
                int rowNumber = (int)Math.Floor(Convert.ToDouble(speedDial.position / dialSpeedService.SPEED_DIALS_ROWS)) + 1;
                double yy = Convert.ToDouble(rowNumber) / dialSpeedService.SPEED_DIALS_ROWS;
                addLog($"position: {speedDial.position}");
                addLog($"urlActionTapped col: {colNumber}, row: {rowNumber}");
                addLog($"urlActionTapped x: {xx}, y: {yy}");
                urlActionsComponent.urlSpeedDial = speedDial;
                AbsoluteLayout.SetLayoutBounds(urlActionsComponent, new Rectangle(xx - 0.1, yy - 0.1, AbsoluteLayout.AutoSize, AbsoluteLayout.AutoSize));
                AbsoluteLayout.SetLayoutFlags(urlActionsComponent, AbsoluteLayoutFlags.PositionProportional);
                abslayout.Children.Add(urlActionsComponent);
            }
        }

        void onUrlActionSelected(UrlAction urlAction)
        {
            addLog("onUrlActionSelected");
            abslayout.Children.Remove(urlActionsComponent);
        }

        private void addLog(string s)
        {
            Console.WriteLine($"omer56: {s}");
            MyFileSystem.Instance.writeDebug(s, "speedDialPage");
        }

        public void onSpeedDialChanged(List<SpeedDial> speedDials)
        {
            addLog("onSpeedDialChanged");
            SpeedDials = speedDials;
            populateGrid();

        }

        public void onSpeedDialStatusChanged(List<SpeedDial> speedDials)
        {
            addLog("onSpeedDialStatusChanged");
            try
            {
                foreach (var i in speedDials)
                {
                    foreach (var k in speedDialGrid.Children)
                    {
                        if (k is speedDialView && ((speedDialView)k).position == i.position)
                        {
                            ((speedDialView)k).Status = i.Status;
                        }
                    }
                }
            }
            catch (Exception err)
            {
                addLog(err.ToString());
            }
        }

        public void onActionComponentVisibilityChanged(bool isVisible)
        {

        }

        public struct DragObj
        {
            public float[] coords;
            public int position;

            public DragObj(float[] p, int position)
            {
                this.position = position;
                this.coords = p;

            }
        }

    }
}