using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Numerics;
using System.Text;
using Windows.ApplicationModel.Resources;

namespace MagicApp.Pages
{
    public sealed partial class HexConvertPage : Page
    {
        private bool _isSyncing = false;
        private const string Base36Chars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private static readonly ResourceLoader _resourceLoader = ResourceLoader.GetForViewIndependentUse();

        public HexConvertPage()
        {
            InitializeComponent();
            InitBaseComboBoxes();
            HookBaseEvents();
        }

        // 初始化 2-36 进制下拉框，并设置默认显示值
        private void InitBaseComboBoxes()
        {
            _isSyncing = true;
            try
            {
                CbInputBase.Items.Clear();
                CbOutputBase.Items.Clear();

                for (int i = 2; i <= 36; i++)
                {
                    CbInputBase.Items.Add(new ComboBoxItem { Content = i, Tag = i });
                    CbOutputBase.Items.Add(new ComboBoxItem { Content = i, Tag = i });
                }

                // 打开下拉即视为选择自定义进制
                CbInputBase.DropDownOpened += (s, e) => RbInputCustom.IsChecked = true;
                CbOutputBase.DropDownOpened += (s, e) => RbOutputCustom.IsChecked = true;

                // 默认下拉框显示：输入 10 进制、输出 16 进制
                CbInputBase.SelectedIndex = 10 - 2;
                CbOutputBase.SelectedIndex = 16 - 2;
            }
            finally
            {
                _isSyncing = false;
            }
        }

        // 订阅所有进制单选框的 Checked 事件，切换时重新转换
        private void HookBaseEvents()
        {
            RbInput2.Checked += BaseRadio_Checked;
            RbInput8.Checked += BaseRadio_Checked;
            RbInput10.Checked += BaseRadio_Checked;
            RbInput16.Checked += BaseRadio_Checked;
            RbInputCustom.Checked += BaseRadio_Checked;

            RbOutput2.Checked += BaseRadio_Checked;
            RbOutput8.Checked += BaseRadio_Checked;
            RbOutput10.Checked += BaseRadio_Checked;
            RbOutput16.Checked += BaseRadio_Checked;
            RbOutputCustom.Checked += BaseRadio_Checked;
        }

        private void BaseRadio_Checked(object sender, RoutedEventArgs e)
        {
            if (_isSyncing || TxtInput == null) return;
            PerformConvert();
        }

        private void InputCustomRadio_Checked(object sender, RoutedEventArgs e)
            => EnsureDefaultSelection(CbInputBase, 10);

        private void OutputCustomRadio_Checked(object sender, RoutedEventArgs e)
            => EnsureDefaultSelection(CbOutputBase, 16);

        // 确保自定义进制下拉框有默认选择值，避免 SelectedIndex 为 -1 导致转换失败
        private void EnsureDefaultSelection(ComboBox cb, int defaultBase)
        {
            if (_isSyncing || cb == null || cb.SelectedIndex >= 0) return;

            _isSyncing = true;
            try
            {
                cb.SelectedIndex = defaultBase - 2;
            }
            finally
            {
                _isSyncing = false;
            }
        }

        // 输入下拉框选择改变时的处理
        private void CbInputBase_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncing || RbInputCustom == null) return;
            if (CbInputBase.SelectedIndex < 0) return;

            if (RbInputCustom.IsChecked == true)
                PerformConvert();                // 单选已是自定义，手动转换
            else
                RbInputCustom.IsChecked = true;  // 触发 BaseRadio_Checked → PerformConvert
        }

        // 输出下拉框选择改变时的处理
        private void CbOutputBase_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncing || RbOutputCustom == null) return;
            if (CbOutputBase.SelectedIndex < 0) return;

            if (RbOutputCustom.IsChecked == true)
                PerformConvert();
            else
                RbOutputCustom.IsChecked = true;
        }

        private int GetSelectedInputBase()
        {
            if (RbInputCustom?.IsChecked == true)
                return GetBaseFromComboBox(CbInputBase, 10);

            return GetBaseFromRadios(10, RbInput2, RbInput8, RbInput10, RbInput16);
        }

        private int GetSelectedOutputBase()
        {
            if (RbOutputCustom?.IsChecked == true)
                return GetBaseFromComboBox(CbOutputBase, 16);

            return GetBaseFromRadios(16, RbOutput2, RbOutput8, RbOutput10, RbOutput16);
        }

        private static int GetBaseFromComboBox(ComboBox cb, int fallback)
        {
            if (cb?.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int val))
                return val;
            return fallback;
        }

        private static int GetBaseFromRadios(int fallback, params RadioButton[] radios)
        {
            foreach (var rb in radios)
            {
                if (rb?.IsChecked == true && int.TryParse(rb.Tag?.ToString(), out int val))
                    return val;
            }
            return fallback;
        }

        private void TxtInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            PerformConvert();
        }

        // 执行进制转换核心逻辑
        private void PerformConvert()
        {
            StatusInfoBar.IsOpen = false;
            string input = TxtInput.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(input))
            {
                TxtResult.Text = string.Empty;
                return;
            }

            int fromBase = GetSelectedInputBase();
            int toBase = GetSelectedOutputBase();

            if (!TryParseToBigInteger(input, fromBase, out BigInteger number))
            {
                TxtResult.Text = string.Empty;

                string validChars = fromBase <= 10
                    ? $"0-{fromBase - 1}"
                    : $"0-9, A-{(char)('A' + fromBase - 11)}";

                ShowError(_resourceLoader.GetString("Pages_HexConvert_Error_InvalidInput") + $" {validChars}");
                return;
            }

            TxtResult.Text = ConvertFromBigInteger(number, toBase);
        }

        // 将任意进制字符串解析为 BigInteger，支持负数和正数
        private bool TryParseToBigInteger(string input, int fromBase, out BigInteger result)
        {
            result = BigInteger.Zero;
            bool isNegative = false;
            int startIndex = 0;

            if (input[0] == '-')
            {
                isNegative = true;
                startIndex = 1;
            }
            else if (input[0] == '+')
            {
                startIndex = 1;
            }

            if (startIndex >= input.Length) return false;

            BigInteger value = BigInteger.Zero;
            for (int i = startIndex; i < input.Length; i++)
            {
                char c = char.ToUpperInvariant(input[i]);
                int digit;

                if (c >= '0' && c <= '9') digit = c - '0';
                else if (c >= 'A' && c <= 'Z') digit = c - 'A' + 10;
                else return false;

                if (digit >= fromBase) return false;

                value = value * fromBase + digit;
            }

            result = isNegative ? -value : value;
            return true;
        }

        // 将 BigInteger 转换为任意进制字符串，支持负数和正数
        private string ConvertFromBigInteger(BigInteger value, int toBase)
        {
            if (value == 0) return "0";

            bool isNegative = value < 0;
            if (isNegative) value = -value;

            StringBuilder sb = new StringBuilder();

            while (value > 0)
            {
                BigInteger remainder = value % toBase;
                sb.Insert(0, Base36Chars[(int)remainder]);
                value /= toBase;
            }

            if (isNegative) sb.Insert(0, '-');
            return sb.ToString();
        }

        private void ShowError(string message)
        {
            StatusInfoBar.Message = message;
            StatusInfoBar.Severity = InfoBarSeverity.Error;
            StatusInfoBar.IsOpen = true;
        }
    }
}