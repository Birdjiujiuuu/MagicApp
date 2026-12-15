using MagicApp.Pages;
using MagicApp.Services;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Xml.Linq;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Resources;
using Windows.Media.Core;

namespace MagicApp
{
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // 订阅Loaded事件
            this.Activated += MainWindow_Activated;

            this.ExtendsContentIntoTitleBar = true;
            AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
            this.SetTitleBar(TitleBar);

            //设置标题栏标题和图标
            string appName = Windows.ApplicationModel.AppInfo.Current.DisplayInfo.DisplayName;
            TitleBar.Title = appName;
            AppWindow.Title = appName;
            AppWindow.SetTitleBarIcon("Assets/MagicAppIcon.ico");
            AppWindow.SetTaskbarIcon("Assets/MagicAppIcon.ico");

            // 获取当前窗口的 AppWindow 实例
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
            var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);
            MagicApp.Helpers.TaskbarProgressHelper.Attach(hwnd);

            // 设置窗口最小尺寸
            appWindow.SetPresenter(Microsoft.UI.Windowing.AppWindowPresenterKind.Overlapped);
            var presenter = appWindow.Presenter as Microsoft.UI.Windowing.OverlappedPresenter;
            if (presenter != null)
            {
                presenter.SetBorderAndTitleBar(true, true);
                presenter.PreferredMinimumWidth = 1280;
                presenter.PreferredMinimumHeight = 720;
            }

            // 获取屏幕中心点并移动窗口
            var displayArea = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(windowId, Microsoft.UI.Windowing.DisplayAreaFallback.Primary);
            var centerX = displayArea.WorkArea.X + (displayArea.WorkArea.Width - appWindow.Size.Width) / 2;
            var centerY = displayArea.WorkArea.Y + (displayArea.WorkArea.Height - appWindow.Size.Height) / 2;
            appWindow.Move(new Windows.Graphics.PointInt32(centerX, centerY));

            NavView.SelectedItem = Home;
            ContentFrame.Navigate(typeof(HomePage), null, new DrillInNavigationTransitionInfo());

            this.MusicRefresh_Click(this, new RoutedEventArgs());
        }

        private static readonly ResourceLoader _resourceLoader = ResourceLoader.GetForViewIndependentUse();

        private async void MainWindow_Activated(object sender, WindowActivatedEventArgs args)
        {
            // 判断是否为 Microsoft Store 版本，如果不是则显示预览
            bool isStore = (Package.Current.SignatureKind == PackageSignatureKind.Store);
            TitleBar.Subtitle = isStore ? null : _resourceLoader.GetString("Main_Titlebar");

            // 确保只在第一次激活时检查
            if (args.WindowActivationState != WindowActivationState.CodeActivated &&
                args.WindowActivationState != WindowActivationState.PointerActivated)
            {
                return;
            }

            // 取消订阅，避免重复检查
            this.Activated -= MainWindow_Activated;

            await Task.Delay(2000);

            // 调用UpdateService静默检查更新
            await UpdateService.CheckForUpdateSilentlyAndNotifyAsync(this.Content.XamlRoot);
        }

        // 音乐 AppBarButton 点击事件，显示附加的 Flyout
        private void AppBarButton_Tapped(object sender, TappedRoutedEventArgs e)
        {
            var Info = sender as FrameworkElement;
            FlyoutBase.ShowAttachedFlyout(Info);
        }

        // 音乐刷新按钮点击事件
        private async void MusicRefresh_Click(object sender, RoutedEventArgs e)
        {
            var loader = ResourceLoader.GetForViewIndependentUse();

            MusicRefreshFailTip.Text = "";
            MusicRefreshProgressRing.IsActive = true;
            MusicRefresh.IsEnabled = false;
            MediaPlayer.IsEnabled = false;

            using (var httpClient = new HttpClient())
            {
                try
                {
                    string url = "https://birdjiujiuuu.github.io/MagicApp/app-sources/bgm.xml";
                    var response = await httpClient.GetAsync(url);

                    if (response.IsSuccessStatusCode)
                    {
                        string retString = await response.Content.ReadAsStringAsync();

                        var doc = XDocument.Parse(retString);
                        var musicElement = doc.Descendants("music").FirstOrDefault();

                        if (musicElement != null)
                        {

                            string BgmMedia = "https://music.163.com/song/media/outer/url?id=" + musicElement.Element("id")?.Value + ".mp3";
                            string? BgmName = musicElement.Element("name")?.Value;
                            string? BgmAuthor = musicElement.Element("artist")?.Value;
                            string? Cover = musicElement.Element("cover")?.Value;

                            // 设置 MediaPlayer 播放音乐
                            Uri BgmUri = new Uri(BgmMedia);
                            MediaPlayer.Source = MediaSource.CreateFromUri(BgmUri);
                            MusicName.Text = BgmName;
                            MusicAuthor.Text = BgmAuthor;
                            
                            // 设置封面图片
                            if (string.IsNullOrEmpty(Cover))
                            {
                                CoverImage.Source = new BitmapImage(new Uri("ms-appx:///Assets/None.png"));
                            }
                            else
                            {
                                BitmapImage CoverUri = new BitmapImage();
                                CoverUri.UriSource = new Uri(Cover);
                                CoverImage.Source = CoverUri;
                            }

                            MediaPlayer.IsEnabled = true;
                        }
                    }
                    else
                    {
                        CoverImage.Source = new BitmapImage(new Uri("ms-appx:///Assets/None.png"));
                        MusicName.Text = loader.GetString("Main_MusicName");
                        MusicAuthor.Text = "-";
                        MusicRefreshFailTip.Text = loader.GetString("Main_Music_Load_Get_Error");
                    }
                }
                catch
                {
                    CoverImage.Source = new BitmapImage(new Uri("ms-appx:///Assets/None.png"));
                    MusicName.Text = loader.GetString("Main_MusicName");
                    MusicAuthor.Text = "-";
                    MusicRefreshFailTip.Text = loader.GetString("Main_Music_Load_Connect_Error");
                }
                finally
                {
                    MusicRefreshProgressRing.IsActive = false;
                    MusicRefresh.IsEnabled = true;
                }
            }
        }

        // 标题栏面板切换请求事件
        private void TitleBar_PaneToggleRequested(TitleBar sender, object args)
        {
            NavView.IsPaneOpen = !NavView.IsPaneOpen;
        }

        // 导航视图项目调用事件
        private void NavView_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
        {
            var loader = ResourceLoader.GetForViewIndependentUse();

            FrameNavigationOptions navOptions = new FrameNavigationOptions();
            navOptions.TransitionInfoOverride = args.RecommendedNavigationTransitionInfo;
            if (args.InvokedItemContainer == Home)
            {
                ContentFrame.Navigate(typeof(HomePage), null, new DrillInNavigationTransitionInfo());
                NavView.Header = null;
            }
            else if (args.InvokedItemContainer == Pictures)
            {
                ContentFrame.Navigate(typeof(PicturesPage), null, new DrillInNavigationTransitionInfo());
                NavView.Header = Pictures.Content;
            }
            else if (args.InvokedItemContainer == Search)
            {
                ContentFrame.Navigate(typeof(SearchPage), null, new DrillInNavigationTransitionInfo());
                NavView.Header = Search.Content;
            }
            else if (args.InvokedItemContainer == BilibiliVideoData)
            {
                ContentFrame.Navigate(typeof(BilibiliVideoDataPage), null);
                NavView.Header = BilibiliVideoData.Content;
            }
            else if (args.InvokedItemContainer == SystemInfo)
            {
                ContentFrame.Navigate(typeof(SystemInfoPage), null);
                NavView.Header = SystemInfo.Content;
            }            
            else if (args.InvokedItemContainer == Notice)
            {
                ContentFrame.Navigate(typeof(NoticePage), null);
                NavView.Header = Notice.Content;
            }
            else if (args.InvokedItemContainer == QRCode)
            {
                ContentFrame.Navigate(typeof(QRCodePage), null);
                NavView.Header = QRCode.Content;
            }
            else if (args.InvokedItemContainer == Timestamp)
            {
                ContentFrame.Navigate(typeof(TimestampPage), null);
                NavView.Header = Timestamp.Content;
            }
            else if (args.InvokedItemContainer == HexConvert)
            {
                ContentFrame.Navigate(typeof(HexConvertPage), null);
                NavView.Header = HexConvert.Content;
            }
            else if (args.IsSettingsInvoked)
            {
                ContentFrame.Navigate(typeof(SettingsPage), null);
                NavView.Header = loader.GetString("Main_NavView_Settings");
            }
        }
    }
}
